using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// Low-level construction of a solid from explicit topology: create vertices once, connect them
/// with edges, then bound faces with loops of (edge, sense) pairs. <see cref="Build"/> validates
/// the result. Higher-level features are built on this; it is public for custom shapes and tests.
/// </summary>
/// <example>
/// <code>
/// var b = new BrepBuilder();
/// Vertex a = b.AddVertex(p0), c = b.AddVertex(p1);
/// Edge e = b.AddLine(a, c);
/// b.AddFace(new PlaneGeom(frame), true, [(e, true), ...]);
/// Solid s = b.Build();
/// </code>
/// </example>
public sealed class BrepBuilder
{
    private readonly List<Face> _faces = [];

    /// <summary>Creates a builder using the given (or default) tolerance.</summary>
    public BrepBuilder(ModelingTolerance? tolerance = null) => Tolerance = tolerance ?? ModelingTolerance.Default;

    /// <summary>The tolerance the solid is built and validated with.</summary>
    public ModelingTolerance Tolerance { get; }

    /// <summary>Creates a vertex. Share the returned instance between all edges meeting there.</summary>
    public Vertex AddVertex(Vec3 point) => new(point);

    /// <summary>Creates a straight edge from <paramref name="start"/> to <paramref name="end"/>.</summary>
    /// <exception cref="ModelingException">The vertices coincide.</exception>
    public Edge AddLine(Vertex start, Vertex end, Lineage? lineage = null)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(end);
        Vec3 d = end.Point - start.Point;
        if (d.Length <= Tolerance.Linear)
        {
            throw new ModelingException($"Cannot make a line between coincident points {start.Point} and {end.Point}.");
        }

        return new Edge(new LineGeom(start.Point, d), start, end, lineage);
    }

    /// <summary>
    /// Creates a circular arc from <paramref name="start"/> to <paramref name="end"/> about
    /// <paramref name="center"/>, running counter-clockwise about <paramref name="axis"/>.
    /// </summary>
    /// <exception cref="ModelingException">The points are not on one circle in the plane normal to the axis.</exception>
    public Edge AddArc(Vertex start, Vertex end, Vec3 center, Vec3 axis, Lineage? lineage = null)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(end);
        Vec3 toStart = start.Point - center;
        double radius = toStart.Length;
        if (radius <= Tolerance.Linear)
        {
            throw new ModelingException("An arc needs a radius larger than the tolerance.");
        }

        Frame frame = Placements.BuildFrame(center, axis, toStart);
        if (SMath.Abs(toStart.Dot(frame.Z)) > Tolerance.Linear ||
            SMath.Abs((end.Point - center).Dot(frame.Z)) > Tolerance.Linear ||
            SMath.Abs((end.Point - center).Length - radius) > Tolerance.Linear)
        {
            throw new ModelingException($"Arc end points {start.Point} and {end.Point} are not on one circle about {center}.");
        }

        return new Edge(new CircleGeom(frame, radius), start, end, lineage);
    }

    /// <summary>Creates an edge on an arbitrary curve, running in the curve's direction.</summary>
    public Edge AddEdge(CurveGeom curve, Vertex start, Vertex end, Lineage? lineage = null)
    {
        ArgumentNullException.ThrowIfNull(curve);
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(end);
        return new Edge(curve, start, end, lineage);
    }

    /// <summary>
    /// Adds a face. The outer loop must run counter-clockwise viewed against the outward normal
    /// (the surface normal if <paramref name="sameSense"/>, else its reverse); holes clockwise.
    /// Each loop entry is an edge and whether the loop traverses it start → end.
    /// </summary>
    public Face AddFace(
        SurfaceGeom surface,
        bool sameSense,
        IEnumerable<(Edge Edge, bool SameSense)> outer,
        IEnumerable<IEnumerable<(Edge Edge, bool SameSense)>>? holes = null,
        Appearance? appearance = null,
        Lineage? lineage = null)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(outer);
        var loops = new List<Loop> { MakeLoop(outer, isOuter: true) };
        if (holes is not null)
        {
            loops.AddRange(holes.Select(h => MakeLoop(h, isOuter: false)));
        }

        var face = new Face(surface, sameSense, loops, appearance, lineage);
        _faces.Add(face);
        return face;
    }

    /// <summary>
    /// Creates the solid. With <paramref name="validate"/> (the default) the full validation
    /// suite runs and a <see cref="ValidationException"/> is thrown if any check fails.
    /// </summary>
    public Solid Build(Appearance? appearance = null, bool validate = true)
    {
        var solid = new Solid([.. _faces], appearance, Tolerance);
        if (validate)
        {
            ValidationReport report = solid.Validate();
            if (!report.IsValid)
            {
                throw new ValidationException(report);
            }
        }

        return solid;
    }

    private static Loop MakeLoop(IEnumerable<(Edge Edge, bool SameSense)> entries, bool isOuter)
    {
        Coedge[] coedges = [.. entries.Select(e => new Coedge(e.Edge ?? throw new ArgumentException("Null edge in loop."), e.SameSense))];
        return new Loop(coedges, isOuter);
    }
}
