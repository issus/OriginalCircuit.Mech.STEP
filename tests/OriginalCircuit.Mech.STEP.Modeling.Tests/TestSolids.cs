using OriginalCircuit.Mech.STEP.Geometry;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

/// <summary>
/// Hand-built solids exercising sphere and torus faces (which the M7 primitives do not create),
/// constructed in an arbitrary frame so bounds and integrals are tested off-axis.
/// </summary>
internal static class TestSolids
{
    public static readonly Frame World = new(Vec3.Zero, Vec3.UnitX, Vec3.UnitY, Vec3.UnitZ);

    /// <summary>A frame rotated by <paramref name="angle"/> about +Z.</summary>
    public static Frame RotatedZ(double angle) => new(
        Vec3.Zero,
        new Vec3(System.Math.Cos(angle), System.Math.Sin(angle), 0),
        new Vec3(-System.Math.Sin(angle), System.Math.Cos(angle), 0),
        Vec3.UnitZ);

    /// <summary>
    /// The octant x, y, z ≥ 0 (in frame coordinates) of a ball of radius R: three quarter-disc
    /// planes and one spherical triangle. The sphere's own axis is chosen so its poles lie outside
    /// the triangle. Volume πR³/6, area 5πR²/4, centroid 3R/8·(1, 1, 1).
    /// </summary>
    public static Solid BallOctant(double r, Frame f)
    {
        var b = new BrepBuilder();
        Vec3 o = f.Origin;
        Vertex vo = b.AddVertex(o);
        Vertex va = b.AddVertex(f.PointAt(r, 0, 0));
        Vertex vb = b.AddVertex(f.PointAt(0, r, 0));
        Vertex vc = b.AddVertex(f.PointAt(0, 0, r));

        Edge oa = b.AddLine(vo, va);
        Edge ob = b.AddLine(vo, vb);
        Edge oc = b.AddLine(vo, vc);
        Edge ab = b.AddArc(va, vb, o, f.Z);
        Edge bc = b.AddArc(vb, vc, o, f.X);
        Edge ca = b.AddArc(vc, va, o, f.Y);

        b.AddFace(new PlaneGeom(new Frame(o, f.X, -f.Y, -f.Z)), true, [(ob, true), (ab, false), (oa, false)]);
        b.AddFace(new PlaneGeom(new Frame(o, -f.Y, f.Z, -f.X)), true, [(oc, true), (bc, false), (ob, false)]);
        b.AddFace(new PlaneGeom(new Frame(o, f.Z, -f.X, -f.Y)), true, [(oa, true), (ca, false), (oc, false)]);

        Frame sphereFrame = Placements.BuildFrame(o, f.DirectionAt(1, -1, 0), f.DirectionAt(0, 0, 1));
        b.AddFace(new SphereGeom(sphereFrame, r), true, [(ab, true), (bc, true), (ca, true)]);
        return b.Build();
    }

    /// <summary>
    /// A quarter of a torus tube (u ∈ [0, π/2] in frame coordinates) closed by two planar discs.
    /// The tube is split into outer and inner faces at its top and bottom. Volume π²r²R/2,
    /// area π²rR + 2πr².
    /// </summary>
    public static Solid TorusQuarter(double major, double minor, Frame f)
    {
        var b = new BrepBuilder();
        Vertex bot0 = b.AddVertex(f.PointAt(major, 0, -minor));
        Vertex top0 = b.AddVertex(f.PointAt(major, 0, minor));
        Vertex bot1 = b.AddVertex(f.PointAt(0, major, -minor));
        Vertex top1 = b.AddVertex(f.PointAt(0, major, minor));
        Vec3 c0 = f.PointAt(major, 0, 0);
        Vec3 c1 = f.PointAt(0, major, 0);

        Edge outer0 = b.AddArc(bot0, top0, c0, -f.Y);
        Edge inner0 = b.AddArc(top0, bot0, c0, -f.Y);
        Edge outer1 = b.AddArc(bot1, top1, c1, f.X);
        Edge inner1 = b.AddArc(top1, bot1, c1, f.X);
        Edge topArc = b.AddArc(top0, top1, f.PointAt(0, 0, minor), f.Z);
        Edge botArc = b.AddArc(bot0, bot1, f.PointAt(0, 0, -minor), f.Z);

        var torus = new TorusGeom(f, major, minor);
        b.AddFace(torus, true, [(botArc, true), (outer1, true), (topArc, false), (outer0, false)]);
        b.AddFace(torus, true, [(topArc, true), (inner1, true), (botArc, false), (inner0, false)]);
        b.AddFace(new PlaneGeom(new Frame(c0, f.X, f.Z, -f.Y)), true, [(outer0, true), (inner0, true)]);
        b.AddFace(new PlaneGeom(new Frame(c1, f.Y, -f.Z, -f.X)), true, [(outer1, false), (inner1, false)]);
        return b.Build();
    }
}
