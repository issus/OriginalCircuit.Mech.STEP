using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling.Analysis;

namespace OriginalCircuit.Mech.STEP.Modeling.Boolean;

/// <summary>The boolean operations of the kernel.</summary>
internal enum BooleanKind
{
    Union,
    Subtract,
    Intersect,
}

/// <summary>
/// Runs a boolean: split both bodies (<see cref="BooleanEngine"/>), classify every fragment
/// against the other body, keep the fragments the operation needs and assemble them
/// (<see cref="ShellBuilder"/>).
/// </summary>
/// <remarks>
/// <para>Which fragments are kept:</para>
/// <list type="table">
/// <listheader><term>Operation</term><description>From A / from B</description></listheader>
/// <item><term>Union</term><description>outside or on with the same sense / outside</description></item>
/// <item><term>Intersect</term><description>inside or on with the same sense / inside</description></item>
/// <item><term>Subtract</term><description>outside or on with the opposite sense / inside, reversed</description></item>
/// </list>
/// <para>
/// Coincident faces appear in both bodies as fragments with identical boundaries; exactly one
/// copy is kept when the material is on one side only, none when it is on both (flush faces
/// fused by a union) or neither.
/// </para>
/// </remarks>
internal static class BooleanOperation
{
    public static List<Solid> Run(Solid a, Solid b, BooleanKind kind, ToolFaces toolFaces = ToolFaces.InheritTarget, Func<Lineage?, Lineage?>? toolLineage = null)
    {
        ModelingTolerance tolerance = a.Tolerance.Linear >= b.Tolerance.Linear ? a.Tolerance : b.Tolerance;
        double tol = tolerance.Linear;
        (BooleanEngine engine, List<BFace> fa, List<BFace> fb) = BooleanEngine.Split(a.Faces, b.Faces, tol, coplanarOnly: false);

        var classifierA = new Lazy<SolidClassifier>(() => new SolidClassifier(a.Faces, tol));
        var classifierB = new Lazy<SolidClassifier>(() => new SolidClassifier(b.Faces, tol));
        var kept = new List<BFace>();
        foreach (BFace f in fa)
        {
            Placement where = Classify(f, engine, classifierB, tol);
            bool keep = kind switch
            {
                BooleanKind.Union => where is Placement.Outside or Placement.OnSame,
                BooleanKind.Intersect => where is Placement.Inside or Placement.OnSame,
                _ => where is Placement.Outside or Placement.OnOpposite,
            };
            if (keep)
            {
                kept.Add(f);
            }
        }

        foreach (BFace f in fb)
        {
            Placement where = Classify(f, engine, classifierA, tol);
            bool keep = kind switch
            {
                BooleanKind.Union => where == Placement.Outside,
                _ => where == Placement.Inside,
            };
            if (!keep)
            {
                continue;
            }

            // Tool faces: their own colour when the body's colour carries over, otherwise the
            // target's (a cut's walls are the target's material).
            f.Appearance = kind == BooleanKind.Subtract && toolFaces == ToolFaces.InheritTarget
                ? null
                : f.Source.Appearance ?? b.Appearance;
            if (kind == BooleanKind.Subtract)
            {
                f.Reverse();
                f.Lineage = toolLineage is not null ? toolLineage(f.Lineage) : CutLineage(f.Lineage);
            }

            kept.Add(f);
        }

        if (kept.Count == 0)
        {
            return [];
        }

        int nextVertex = engine.Pool.All.Count;
        return ShellBuilder.Build(kept, a.Appearance, tolerance, engine.Registry, ref nextVertex);
    }

    /// <summary>
    /// Splits the faces of <paramref name="a"/> that lie in the plane of the sheet faces along
    /// the sheet's boundary, giving the parts inside it <paramref name="lineage"/>. The shape does
    /// not change.
    /// </summary>
    public static Solid Imprint(Solid a, IReadOnlyList<Face> sheet, Lineage lineage)
    {
        double tol = a.Tolerance.Linear;
        (BooleanEngine engine, List<BFace> fa, _) = BooleanEngine.Split(a.Faces, sheet, tol, coplanarOnly: true);
        if (!a.Faces.Any(f => engine.CoplanarWith(f).Count > 0))
        {
            throw new ModelingException("Imprint: no planar face of the solid lies in the profile's workplane.");
        }

        foreach (BFace f in fa)
        {
            if (engine.CoplanarWith(f.Source).Count > 0 && OnPlacement(f, engine, InteriorPoint(f)) is not null)
            {
                f.Lineage = lineage;
            }
        }

        int nextVertex = engine.Pool.All.Count;
        return Booleans.Single(ShellBuilder.Build(fa, a.Appearance, a.Tolerance, engine.Registry, ref nextVertex), nameof(Imprint));
    }

    /// <summary>Lineage for a face a subtraction's tool leaves behind: the tool's, with role <see cref="FaceRole.CutFace"/>.</summary>
    internal static Lineage? CutLineage(Lineage? l) => l is null ? null : l with { Role = FaceRole.CutFace };

    /// <summary>Where a fragment lies relative to the other body.</summary>
    internal static Placement Classify(BFace f, BooleanEngine engine, Lazy<SolidClassifier> other, double tol)
    {
        Vec3 p = InteriorPoint(f);
        return OnPlacement(f, engine, p) ?? (other.Value.Contains(p) ? Placement.Inside : Placement.Outside);
    }

    /// <summary>
    /// <see cref="Placement.OnSame"/> or <see cref="Placement.OnOpposite"/> when the fragment's
    /// interior point lies on a coplanar face of the other body, otherwise null. The arrangement
    /// split this face along that face's boundary, so the point is either well inside it or well
    /// outside.
    /// </summary>
    private static Placement? OnPlacement(BFace f, BooleanEngine engine, Vec3 p)
    {
        Vec3 normal = OutwardNormal(f, p);
        foreach (Face g in engine.CoplanarWith(f.Source))
        {
            (double u, double v) = g.Surface.Project(p);
            if (FaceUv.Contains(FaceUv.LoopPolygons(g, 512), new Vec2(u, v)))
            {
                Vec3 ng = g.OutwardNormal(u, v);
                return ng.Dot(normal) > 0 ? Placement.OnSame : Placement.OnOpposite;
            }
        }

        return null;
    }

    private static Vec3 OutwardNormal(BFace f, Vec3 p)
    {
        (double u, double v) = f.Surface.Project(p);
        Vec3 n = f.Surface.Normal(u, v);
        return f.SameSense ? n : -n;
    }

    /// <summary>A point well inside a fragment, on its surface.</summary>
    private static Vec3 InteriorPoint(BFace f)
    {
        if (f.Surface is PlaneGeom plane)
        {
            var frame = new Frame2D(plane, f.SameSense);
            List<List<Vec2>> polys = [.. f.Loops.Select(l => LoopTracer.Polygon(l, frame))];
            List<List<Vec2>> obstacles = [
                .. f.TouchingEdges.Select(e => LoopTracer.Polygon([new BCoedge(e, true)], frame).Append(frame.To2D(e.End.P)).ToList()),
                .. f.TouchingVertices.Select(v => new List<Vec2> { frame.To2D(v.P) })];
            Vec2 q = LoopTracer.InteriorPoint(polys, obstacles) ?? throw new ModelingException($"Boolean: {f} has no interior.");
            return frame.To3D(q);
        }

        // Curved faces are not split in this kernel, so the source face's own loops apply.
        List<List<Vec2>> uv = FaceUv.LoopPolygons(f.Source, 256);
        Vec2 r = LoopTracer.InteriorPoint(uv) ?? throw new ModelingException($"Boolean: {f} has no interior.");
        return f.Surface.Evaluate(r.X, r.Y);
    }
}
