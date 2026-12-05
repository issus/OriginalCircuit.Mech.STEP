using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling.Analysis;
using OriginalCircuit.Mech.STEP.Modeling.Boolean;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>A selection that did not match the number of items it asserted.</summary>
public sealed class SelectorException : ModelingException
{
    /// <summary>Creates the exception.</summary>
    public SelectorException(string message, IReadOnlyList<object> matched)
        : base(message)
    {
        Matched = matched;
    }

    /// <summary>What the selection did match.</summary>
    public IReadOnlyList<object> Matched { get; }
}

/// <summary>
/// A query for faces of a solid, built fluently and evaluated with <see cref="Select"/>.
/// Prefer lineage (<see cref="Faces.Of"/>, <see cref="Role"/>, <see cref="Segment"/>): it
/// survives draft and booleans where geometric tests do not.
/// </summary>
public sealed class FaceQuery
{
    private readonly Func<Solid, IEnumerable<Face>> _source;
    private readonly string _description;
    private readonly (int Min, int Max)? _count;

    internal FaceQuery(Func<Solid, IEnumerable<Face>> source, string description, (int, int)? count = null)
    {
        _source = source;
        _description = description;
        _count = count;
    }

    /// <summary>Only faces with this lineage role.</summary>
    public FaceQuery Role(FaceRole role) => Filter(f => f.Lineage?.Role == role, $"role {role}");

    /// <summary>Only faces made from the profile segment with this name.</summary>
    public FaceQuery Segment(string name) => Filter(f => f.Lineage?.Segment == name, $"segment '{name}'");

    /// <summary>Only faces made by the feature with this name.</summary>
    public FaceQuery Feature(string name) => Filter(f => f.Lineage?.Feature == name, $"feature '{name}'");

    /// <summary>Only planar faces.</summary>
    public FaceQuery Planar() => Filter(f => f.Surface is PlaneGeom, "planar");

    /// <summary>Only planar faces whose outward normal is within <paramref name="tolerance"/> (default 1°) of a direction.</summary>
    public FaceQuery Normal(Vec3 direction, Angle? tolerance = null)
    {
        Vec3 d = direction.Normalized();
        double cos = SMath.Cos((tolerance ?? Angle.Deg(1)).Radians);
        return Filter(f => f.Surface is PlaneGeom p && (f.SameSense ? p.Frame.Z : -p.Frame.Z).Dot(d) >= cos, $"normal {direction}");
    }

    /// <summary>Only faces satisfying a predicate.</summary>
    public FaceQuery Where(Func<Face, bool> predicate, string? description = null)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return Filter(predicate, description ?? "predicate");
    }

    /// <summary>Asserts exactly one match.</summary>
    public FaceQuery Single() => Exactly(1);

    /// <summary>Asserts exactly <paramref name="n"/> matches.</summary>
    public FaceQuery Exactly(int n) => new(_source, _description, (n, n));

    /// <summary>Asserts at least <paramref name="n"/> matches.</summary>
    public FaceQuery AtLeast(int n) => new(_source, _description, (n, int.MaxValue));

    /// <summary>The matching faces, in the solid's face order.</summary>
    /// <exception cref="SelectorException">A cardinality assertion failed.</exception>
    public IReadOnlyList<Face> Select(Solid solid)
    {
        ArgumentNullException.ThrowIfNull(solid);
        List<Face> faces = [.. _source(solid)];
        if (_count is (int min, int max) && (faces.Count < min || faces.Count > max))
        {
            string want = min == max ? $"exactly {min}" : $"at least {min}";
            throw new SelectorException($"Faces {_description}: expected {want}, matched {faces.Count}: {string.Join(", ", faces)}.", faces);
        }

        return faces;
    }

    /// <inheritdoc/>
    public override string ToString() => _description;

    private FaceQuery Filter(Func<Face, bool> keep, string what) =>
        new(s => _source(s).Where(keep), $"{_description}, {what}", _count);
}

/// <summary>Starting points for face queries.</summary>
public static class Faces
{
    /// <summary>Every face.</summary>
    public static FaceQuery All => new(s => s.Faces, "all");

    /// <summary>Faces made by the feature with this name.</summary>
    public static FaceQuery Of(string feature) => new(s => s.Faces.Where(f => f.Lineage?.Feature == feature), $"of '{feature}'");

    /// <summary>Planar faces.</summary>
    public static FaceQuery Planar() => All.Planar();

    /// <summary>The face nearest to a point.</summary>
    public static FaceQuery Nearest(Vec3 point) =>
        new(s => s.Faces.Count == 0 ? [] : [s.Faces.MinBy(f => DistanceTo(f, point))!], $"nearest {point}");

    /// <summary>The distance from a point to a face (its trimmed region).</summary>
    internal static double DistanceTo(Face face, Vec3 p)
    {
        (double u, double v) = face.Surface.Project(p);
        if (FaceUv.ContainsPeriodic(FaceUv.LoopPolygons(face), face.Surface, new Vec2(u, v)))
        {
            return face.Surface.DistanceTo(p);
        }

        return face.Loops.SelectMany(l => l.Coedges).Min(c => SolidClassifier.DistanceToEdge(c.Edge, p));
    }
}

/// <summary>A query for edges of a solid, built fluently and evaluated with <see cref="Select"/>.</summary>
public sealed class EdgeQuery
{
    private readonly Func<Solid, IEnumerable<Edge>> _source;
    private readonly string _description;
    private readonly (int Min, int Max)? _count;

    internal EdgeQuery(Func<Solid, IEnumerable<Edge>> source, string description, (int, int)? count = null)
    {
        _source = source;
        _description = description;
        _count = count;
    }

    /// <summary>Only edges where the solid is convex (an outside corner).</summary>
    public EdgeQuery Convex() => Filter((s, e) => Dihedral(s, e) > 0, "convex");

    /// <summary>Only edges where the solid is concave (an inside corner).</summary>
    public EdgeQuery Concave() => Filter((s, e) => Dihedral(s, e) < 0, "concave");

    /// <summary>Only straight edges.</summary>
    public EdgeQuery Straight() => Filter((_, e) => e.Curve is LineGeom, "straight");

    /// <summary>Only circular edges.</summary>
    public EdgeQuery Circular() => Filter((_, e) => e.Curve is CircleGeom, "circular");

    /// <summary>Only edges satisfying a predicate.</summary>
    public EdgeQuery Where(Func<Edge, bool> predicate, string? description = null)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return Filter((_, e) => predicate(e), description ?? "predicate");
    }

    /// <summary>Asserts exactly one match.</summary>
    public EdgeQuery Single() => Exactly(1);

    /// <summary>Asserts exactly <paramref name="n"/> matches.</summary>
    public EdgeQuery Exactly(int n) => new(_source, _description, (n, n));

    /// <summary>Asserts at least <paramref name="n"/> matches.</summary>
    public EdgeQuery AtLeast(int n) => new(_source, _description, (n, int.MaxValue));

    /// <summary>The matching edges, in the solid's edge order.</summary>
    /// <exception cref="SelectorException">A cardinality assertion failed.</exception>
    public IReadOnlyList<Edge> Select(Solid solid)
    {
        ArgumentNullException.ThrowIfNull(solid);
        List<Edge> edges = [.. _source(solid)];
        if (_count is (int min, int max) && (edges.Count < min || edges.Count > max))
        {
            string want = min == max ? $"exactly {min}" : $"at least {min}";
            throw new SelectorException($"Edges {_description}: expected {want}, matched {edges.Count}.", edges);
        }

        return edges;
    }

    /// <inheritdoc/>
    public override string ToString() => _description;

    /// <summary>
    /// Positive at a convex edge, negative at a concave one, near zero where the faces meet
    /// smoothly: (n₁ × n₂)·t, with t the edge direction as the first face traverses it.
    /// </summary>
    internal static double Dihedral(Solid s, Edge e)
    {
        IReadOnlyList<Face> faces = s.FacesOf(e);
        if (faces.Count != 2)
        {
            return 0;
        }

        Vec3 mid = e.PointAtFraction(0.5);
        Vec3 t = e.Curve.Derivative((e.T0 + e.T1) / 2).Normalized();
        Coedge ce = faces[0].Loops.SelectMany(l => l.Coedges).First(c => ReferenceEquals(c.Edge, e));
        if (!ce.SameSense)
        {
            t = -t;
        }

        (double u1, double v1) = faces[0].Surface.Project(mid);
        (double u2, double v2) = faces[1].Surface.Project(mid);
        double d = faces[0].OutwardNormal(u1, v1).Cross(faces[1].OutwardNormal(u2, v2)).Dot(t);
        return SMath.Abs(d) < 1e-9 ? 0 : d;
    }

    private EdgeQuery Filter(Func<Solid, Edge, bool> keep, string what) =>
        new(s => _source(s).Where(e => keep(s, e)), $"{_description}, {what}", _count);
}

/// <summary>Starting points for edge queries.</summary>
public static class Edges
{
    /// <summary>Every edge.</summary>
    public static EdgeQuery All => new(s => s.Edges, "all");

    /// <summary>The edges bounding the selected faces.</summary>
    public static EdgeQuery Of(FaceQuery faces)
    {
        ArgumentNullException.ThrowIfNull(faces);
        return new(s =>
        {
            var chosen = new HashSet<Face>(faces.Select(s), ReferenceEqualityComparer.Instance);
            return s.Edges.Where(e => s.FacesOf(e).Any(chosen.Contains));
        }, $"of ({faces})");
    }

    /// <summary>The edges where a face of one selection meets a face of the other.</summary>
    public static EdgeQuery Between(FaceQuery a, FaceQuery b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        return new(s =>
        {
            var fa = new HashSet<Face>(a.Select(s), ReferenceEqualityComparer.Instance);
            var fb = new HashSet<Face>(b.Select(s), ReferenceEqualityComparer.Instance);
            return s.Edges.Where(e =>
            {
                IReadOnlyList<Face> f = s.FacesOf(e);
                return f.Count == 2 && ((fa.Contains(f[0]) && fb.Contains(f[1])) || (fa.Contains(f[1]) && fb.Contains(f[0])));
            });
        }, $"between ({a}) and ({b})");
    }

    /// <summary>The edge nearest to a point.</summary>
    public static EdgeQuery Nearest(Vec3 point) =>
        new(s => s.Edges.Count == 0 ? [] : [s.Edges.MinBy(e => SolidClassifier.DistanceToEdge(e, point))!], $"nearest {point}");
}
