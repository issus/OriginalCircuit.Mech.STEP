using OriginalCircuit.Mech.STEP.Geometry;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// A topological vertex. Vertices are shared by reference: every edge meeting at a corner
/// points at the same instance, so a corner's position is computed exactly once.
/// </summary>
public sealed class Vertex
{
    internal Vertex(Vec3 point) => Point = point;

    /// <summary>The vertex position.</summary>
    public Vec3 Point { get; }

    /// <inheritdoc/>
    public override string ToString() => $"Vertex{Point}";
}

/// <summary>
/// A topological edge: a bounded piece of a curve between two distinct vertices, running in the
/// direction of increasing curve parameter from <see cref="Start"/> (<see cref="T0"/>) to
/// <see cref="End"/> (<see cref="T1"/>). Each edge of a valid solid is used by exactly two faces.
/// </summary>
public sealed class Edge
{
    internal Edge(CurveGeom curve, Vertex start, Vertex end, Lineage? lineage)
    {
        Curve = curve;
        Start = start;
        End = end;
        Lineage = lineage;
        T0 = curve.ParameterOf(start.Point);
        T1 = curve.ParameterOf(end.Point);

        // A periodic curve runs forward from start to end: unwrap the end parameter so that
        // T1 > T0 (a closed edge, start == end, spans a full period).
        if (curve.Period > 0)
        {
            while (T1 <= T0 + 1e-12)
            {
                T1 += curve.Period;
            }

            while (T1 - T0 > curve.Period + 1e-12)
            {
                T1 -= curve.Period;
            }
        }
    }

    /// <summary>The underlying curve.</summary>
    public CurveGeom Curve { get; }

    /// <summary>The start vertex (at <see cref="T0"/>).</summary>
    public Vertex Start { get; }

    /// <summary>The end vertex (at <see cref="T1"/>).</summary>
    public Vertex End { get; }

    /// <summary>The curve parameter at <see cref="Start"/>.</summary>
    public double T0 { get; }

    /// <summary>The curve parameter at <see cref="End"/> (always greater than <see cref="T0"/>).</summary>
    public double T1 { get; }

    /// <summary>How the edge was made, if recorded.</summary>
    public Lineage? Lineage { get; }

    /// <summary>The point at curve parameter <c>t</c>.</summary>
    public Vec3 PointAt(double t) => Curve.Evaluate(t);

    /// <summary>The point at a fraction <c>f ∈ [0, 1]</c> of the parameter range.</summary>
    public Vec3 PointAtFraction(double f) => Curve.Evaluate(T0 + ((T1 - T0) * f));

    /// <inheritdoc/>
    public override string ToString() => $"Edge({Curve.GetType().Name} {Start.Point} -> {End.Point})";
}

/// <summary>
/// The use of an edge by a face loop. <see cref="SameSense"/> is true when the loop traverses
/// the edge from its start to its end.
/// </summary>
public sealed class Coedge
{
    internal Coedge(Edge edge, bool sameSense)
    {
        Edge = edge;
        SameSense = sameSense;
    }

    /// <summary>The edge used.</summary>
    public Edge Edge { get; }

    /// <summary>True if the loop runs along the edge's own direction.</summary>
    public bool SameSense { get; }

    /// <summary>The vertex the loop enters this coedge at.</summary>
    public Vertex StartVertex => SameSense ? Edge.Start : Edge.End;

    /// <summary>The vertex the loop leaves this coedge at.</summary>
    public Vertex EndVertex => SameSense ? Edge.End : Edge.Start;
}

/// <summary>
/// A closed cycle of coedges bounding a face. The outer loop runs counter-clockwise when viewed
/// against the face's outward normal; hole loops run clockwise.
/// </summary>
public sealed class Loop
{
    internal Loop(IReadOnlyList<Coedge> coedges, bool isOuter)
    {
        Coedges = coedges;
        IsOuter = isOuter;
    }

    /// <summary>The coedges, in traversal order.</summary>
    public IReadOnlyList<Coedge> Coedges { get; }

    /// <summary>True for the face's outer boundary; false for a hole.</summary>
    public bool IsOuter { get; }
}

/// <summary>
/// A bounded region of a surface. The face's outward normal is the surface's natural normal when
/// <see cref="SameSense"/> is true, and its reverse otherwise. Faces are immutable; appearance
/// changes produce a new face sharing the same loops.
/// </summary>
public sealed class Face
{
    internal Face(SurfaceGeom surface, bool sameSense, IReadOnlyList<Loop> loops, Appearance? appearance, Lineage? lineage)
    {
        Surface = surface;
        SameSense = sameSense;
        Loops = loops;
        Appearance = appearance;
        Lineage = lineage;
    }

    /// <summary>The surface the face lies on.</summary>
    public SurfaceGeom Surface { get; }

    /// <summary>True if the outward normal is the surface's natural normal.</summary>
    public bool SameSense { get; }

    /// <summary>The boundary loops; the first is the outer loop.</summary>
    public IReadOnlyList<Loop> Loops { get; }

    /// <summary>The outer boundary loop.</summary>
    public Loop OuterLoop => Loops[0];

    /// <summary>The face's own appearance, or null to use the body's.</summary>
    public Appearance? Appearance { get; }

    /// <summary>How the face was made, if recorded.</summary>
    public Lineage? Lineage { get; }

    /// <summary>The outward unit normal at surface parameters <c>(u, v)</c>.</summary>
    public Vec3 OutwardNormal(double u, double v)
    {
        Vec3 n = Surface.Normal(u, v);
        return SameSense ? n : -n;
    }

    /// <summary>A copy of this face with a different appearance (topology shared).</summary>
    public Face WithAppearance(Appearance? appearance) => new(Surface, SameSense, Loops, appearance, Lineage);

    /// <inheritdoc/>
    public override string ToString() =>
        $"Face({Surface.GetType().Name}{(Lineage is null ? string.Empty : $" {Lineage.Feature}/{Lineage.Role}#{Lineage.Index}")})";
}
