using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling.Analysis;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// An immutable solid bounded by one closed, connected, outward-oriented shell of faces. Every
/// modelling operation returns a new solid; inputs are never changed, so solids (and their faces)
/// can be shared freely.
/// </summary>
public sealed partial class Solid
{
    private readonly Lazy<(IReadOnlyList<Edge> Edges, IReadOnlyList<Vertex> Vertices, IReadOnlyDictionary<Edge, IReadOnlyList<Face>> FacesByEdge)> _topology;
    private readonly Lazy<MassProperties> _mass;
    private readonly Lazy<Box3> _bounds;

    internal Solid(IReadOnlyList<Face> faces, Appearance? appearance, ModelingTolerance tolerance)
    {
        Faces = faces;
        Appearance = appearance;
        Tolerance = tolerance;
        _topology = new Lazy<(IReadOnlyList<Edge>, IReadOnlyList<Vertex>, IReadOnlyDictionary<Edge, IReadOnlyList<Face>>)>(CollectTopology);
        _mass = new Lazy<MassProperties>(() => BrepIntegrator.Compute(this));
        _bounds = new Lazy<Box3>(() => BoundsCalculator.Compute(this));
    }

    /// <summary>The faces of the shell.</summary>
    public IReadOnlyList<Face> Faces { get; }

    /// <summary>The distinct edges, in order of first use.</summary>
    public IReadOnlyList<Edge> Edges => _topology.Value.Edges;

    /// <summary>The distinct vertices, in order of first use.</summary>
    public IReadOnlyList<Vertex> Vertices => _topology.Value.Vertices;

    /// <summary>The body's default appearance (faces without their own appearance use it).</summary>
    public Appearance? Appearance { get; }

    /// <summary>The tolerance the solid was built with.</summary>
    public ModelingTolerance Tolerance { get; }

    /// <summary>Volume, surface area and centroid, integrated exactly from the B-rep geometry.</summary>
    public MassProperties MassProperties => _mass.Value;

    /// <summary>
    /// The tight axis-aligned bounds, computed from the exact geometry (analytic curve and surface
    /// extremes), not from a mesh.
    /// </summary>
    public Box3 Bounds => _bounds.Value;

    /// <summary>The faces using an edge (two, for a valid solid).</summary>
    public IReadOnlyList<Face> FacesOf(Edge edge) =>
        _topology.Value.FacesByEdge.TryGetValue(edge, out IReadOnlyList<Face>? faces) ? faces : [];

    /// <summary>Runs the full B-rep validation suite.</summary>
    public ValidationReport Validate() => BrepValidator.Validate(this);

    /// <summary>A copy of the solid with a different body appearance.</summary>
    public Solid WithAppearance(Appearance? appearance) => new(Faces, appearance, Tolerance);

    /// <summary>A copy of the solid in which the selected faces have the given appearance.</summary>
    public Solid Paint(Func<Face, bool> selector, Appearance? appearance)
    {
        ArgumentNullException.ThrowIfNull(selector);
        Face[] faces = [.. Faces.Select(f => selector(f) ? f.WithAppearance(appearance) : f)];
        return new Solid(faces, Appearance, Tolerance);
    }
    /// <summary>The union with another solid, which must leave one piece.</summary>
    /// <exception cref="ModelingException">The result is not exactly one piece (see <see cref="Booleans.Union"/>).</exception>
    /// <exception cref="UnsupportedGeometryException">A face pair the kernel cannot intersect.</exception>
    public Solid Union(Solid other) => Booleans.Single(Booleans.Union(this, other), nameof(Union));

    /// <summary>This solid minus another, which must leave one piece.</summary>
    /// <param name="tool">The solid to remove.</param>
    /// <param name="toolFaces">The colour of the faces the tool leaves behind.</param>
    /// <exception cref="ModelingException">The result is not exactly one piece (see <see cref="Booleans.Subtract"/>).</exception>
    /// <exception cref="UnsupportedGeometryException">A face pair the kernel cannot intersect, or an internal void.</exception>
    public Solid Subtract(Solid tool, ToolFaces toolFaces = ToolFaces.InheritTarget) =>
        Booleans.Single(Booleans.Subtract(this, tool, toolFaces), nameof(Subtract));

    /// <summary>The common part with another solid, which must be one piece.</summary>
    /// <exception cref="ModelingException">The result is not exactly one piece (see <see cref="Booleans.Intersect"/>).</exception>
    /// <exception cref="UnsupportedGeometryException">A face pair the kernel cannot intersect.</exception>
    public Solid Intersect(Solid other) => Booleans.Single(Booleans.Intersect(this, other), nameof(Intersect));


    /// <summary>
    /// The solid moved by a similarity transform: any combination of rotation, reflection,
    /// translation and uniform scale. Geometry stays exact; topology, lineage and appearance carry
    /// over.
    /// </summary>
    /// <exception cref="ArgumentException">The transform shears, scales unevenly or is projective.</exception>
    public Solid Transformed(Matrix4 transform) => SolidTransformer.Apply(this, transform);

    /// <summary>The solid moved by <paramref name="offset"/>.</summary>
    public Solid Translated(Vec3 offset) => Transformed(Matrix4.Translation(offset));

    /// <summary>The solid turned by <paramref name="angle"/> (right-handed) about the axis through <paramref name="axisPoint"/> along <paramref name="axisDirection"/>.</summary>
    public Solid Rotated(Vec3 axisPoint, Vec3 axisDirection, Angle angle) => Transformed(Matrix4.Rotation(axisDirection, angle, axisPoint));

    /// <summary>The mirror image of the solid in the plane through <paramref name="planePoint"/> with normal <paramref name="planeNormal"/>.</summary>
    public Solid Mirrored(Vec3 planePoint, Vec3 planeNormal) => Transformed(Matrix4.Reflection(planePoint, planeNormal));

    /// <summary>The solid scaled by <paramref name="factor"/> about <paramref name="centre"/> (default the origin).</summary>
    /// <exception cref="ArgumentException">A factor that is not positive.</exception>
    public Solid Scaled(double factor, Vec3? centre = null)
    {
        if (!(factor > 0) || !double.IsFinite(factor))
        {
            throw new ArgumentException("A scale factor must be positive.", nameof(factor));
        }

        Vec3 c = centre ?? Vec3.Zero;
        Matrix4 scale = new(factor, 0, 0, c.X * (1 - factor), 0, factor, 0, c.Y * (1 - factor), 0, 0, factor, c.Z * (1 - factor), 0, 0, 0, 1);
        return Transformed(scale);
    }

    /// <summary>The appearance a face is shown with: its own, else the body's.</summary>
    public Appearance? EffectiveAppearance(Face face)
    {
        ArgumentNullException.ThrowIfNull(face);
        return face.Appearance ?? Appearance;
    }

    private (IReadOnlyList<Edge>, IReadOnlyList<Vertex>, IReadOnlyDictionary<Edge, IReadOnlyList<Face>>) CollectTopology()
    {
        var edges = new List<Edge>();
        var vertices = new List<Vertex>();
        var seenVertices = new HashSet<Vertex>(ReferenceEqualityComparer.Instance);
        var byEdge = new Dictionary<Edge, List<Face>>(ReferenceEqualityComparer.Instance);

        foreach (Face face in Faces)
        {
            foreach (Loop loop in face.Loops)
            {
                foreach (Coedge ce in loop.Coedges)
                {
                    if (!byEdge.TryGetValue(ce.Edge, out List<Face>? list))
                    {
                        list = [];
                        byEdge[ce.Edge] = list;
                        edges.Add(ce.Edge);
                    }

                    list.Add(face);
                    foreach (Vertex v in (ReadOnlySpan<Vertex>)[ce.Edge.Start, ce.Edge.End])
                    {
                        if (seenVertices.Add(v))
                        {
                            vertices.Add(v);
                        }
                    }
                }
            }
        }

        var readOnly = new Dictionary<Edge, IReadOnlyList<Face>>(ReferenceEqualityComparer.Instance);
        foreach ((Edge e, List<Face> f) in byEdge)
        {
            readOnly[e] = f;
        }

        return (edges, vertices, readOnly);
    }
}

/// <summary>Integrated mass properties of a solid (unit density).</summary>
/// <param name="Volume">Enclosed volume (mm³); positive for an outward-oriented shell.</param>
/// <param name="SurfaceArea">Total face area (mm²).</param>
/// <param name="Centroid">Centre of volume.</param>
public sealed record MassProperties(double Volume, double SurfaceArea, Vec3 Centroid);
