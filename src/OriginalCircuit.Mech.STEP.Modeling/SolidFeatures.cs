using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling.Boolean;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>Feature operations on an existing solid: cuts, bosses, plane cuts, imprints and painting.</summary>
public sealed partial class Solid
{
    /// <summary>
    /// Cuts a pocket (or a through cut) into the solid: the profile, drawn on the workplane, is
    /// swept <paramref name="depth"/> against the workplane's normal and removed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The profile is exact at the workplane (usually a face of the solid). In
    /// <paramref name="options"/>, a positive <see cref="ExtrudeOptions.Draft"/> narrows the
    /// pocket towards its floor (a moulded cavity), <see cref="ExtrudeOptions.NeutralOffset"/> is
    /// measured from the workplane into the material, and <see cref="ExtrudeOptions.EndEdges"/>
    /// rounds or bevels the floor's edges. The opening's edges cannot be treated by the cut.
    /// </para>
    /// <para>
    /// The walls take role <see cref="FaceRole.Wall"/>, the floor <see cref="FaceRole.Floor"/>,
    /// with the feature name from <see cref="ExtrudeOptions.Name"/> (default "cut").
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentException">Start-edge treatment was asked for.</exception>
    /// <exception cref="ModelingException">The cut leaves nothing, or several pieces.</exception>
    public Solid Cut(Profile profile, Workplane workplane, double depth, ExtrudeOptions? options = null, ToolFaces toolFaces = ToolFaces.InheritTarget)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ExtrudeOptions o = options ?? ExtrudeOptions.Default;
        if (o.StartEdges is not null)
        {
            throw new ArgumentException("A cut cannot round or bevel its own opening; treat those edges afterwards.", nameof(options));
        }

        string name = o.Name ?? "cut";
        Solid tool = Feature.Extrude(profile, workplane.Offset(-depth), depth,
            o with { NeutralOffset = depth - o.NeutralOffset, StartEdges = o.EndEdges, EndEdges = null, Name = name }, Tolerance);
        static Lineage? Role(Lineage? l) => l is null ? null : l.Role switch
        {
            FaceRole.Side => l with { Role = FaceRole.Wall },
            FaceRole.StartCap => l with { Role = FaceRole.Floor },
            FaceRole.EndCap => l with { Role = FaceRole.CutFace },
            _ => l,
        };

        return Booleans.Single(BooleanOperation.Run(this, tool, BooleanKind.Subtract, toolFaces, Role), nameof(Cut));
    }

    /// <summary>
    /// Adds a boss: the profile, drawn on the workplane, extruded <paramref name="height"/> along
    /// the workplane's normal and united with the solid.
    /// </summary>
    /// <param name="profile">The boss's outline.</param>
    /// <param name="workplane">Where the outline is drawn (usually on a face of the solid).</param>
    /// <param name="height">How far the boss stands out.</param>
    /// <param name="options">Draft and edge treatments, as for <see cref="Feature.Extrude"/>; the feature name defaults to "boss".</param>
    /// <param name="appearance">The boss's own colour; by default it takes the solid's.</param>
    /// <exception cref="ModelingException">The boss does not touch the solid (the union has two pieces).</exception>
    public Solid Boss(Profile profile, Workplane workplane, double height, ExtrudeOptions? options = null, Appearance? appearance = null)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ExtrudeOptions o = options ?? ExtrudeOptions.Default;
        Solid tool = Feature.Extrude(profile, workplane, height, o with { Name = o.Name ?? "boss" }, Tolerance);
        return Booleans.Single(BooleanOperation.Run(this, tool.WithAppearance(appearance), BooleanKind.Union), nameof(Boss));
    }

    /// <summary>
    /// Cuts the solid with a plane, removing everything on the side <paramref name="normal"/>
    /// points to. The new face takes role <see cref="FaceRole.CutFace"/> and feature name
    /// <paramref name="name"/>.
    /// </summary>
    /// <exception cref="ModelingException">Nothing is left, or several pieces are.</exception>
    public Solid CutPlane(Vec3 point, Vec3 normal, string? name = null)
    {
        Box3 box = Bounds;
        double size = (box.Size.Length * 2) + 1;
        Vec3 n = normal.Normalized();
        Vec3 centre = box.Center - (n * (box.Center - point).Dot(n));
        var plane = new Workplane(Placements.BuildFrame(centre, n, Perpendicular(n)));
        Solid tool = Feature.Extrude(Profile.Rect(size, size), plane, size, new ExtrudeOptions(Name: name ?? "cutPlane"), Tolerance);
        Lineage? Role(Lineage? l) => l is null ? null : new Lineage(l.Feature, FaceRole.CutFace);
        return Booleans.Single(BooleanOperation.Run(this, tool, BooleanKind.Subtract, ToolFaces.InheritTarget, Role), nameof(CutPlane));
    }

    /// <summary>
    /// Splits the faces lying in the workplane along the profile's outline without changing the
    /// shape: the parts inside take role <see cref="FaceRole.Imprint"/> and feature
    /// <paramref name="name"/>, ready to be painted (a phosphor window, a marking area).
    /// </summary>
    /// <exception cref="ModelingException">No planar face of the solid lies in the workplane.</exception>
    public Solid Imprint(Profile profile, Workplane workplane, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var b = new BrepBuilder(Tolerance);
        var loops = new List<List<(Edge, bool)>>();
        foreach (Contour contour in profile.Contours)
        {
            IReadOnlyList<ProfileSegment> segs = contour.Segments;
            Vertex[] v = [.. segs.Select(s => b.AddVertex(workplane.PointAt(s.Start)))];
            var loop = new List<(Edge, bool)>(segs.Count);
            for (int i = 0; i < segs.Count; i++)
            {
                Vertex v0 = v[i], v1 = v[(i + 1) % segs.Count];
                Edge e = segs[i] is ArcSegment arc
                    ? b.AddArc(v0, v1, workplane.PointAt(arc.Center), arc.Clockwise ? -workplane.Normal : workplane.Normal)
                    : b.AddLine(v0, v1);
                loop.Add((e, true));
            }

            loops.Add(loop);
        }

        Face sheet = b.AddFace(new PlaneGeom(workplane.Frame), true, loops[0], loops.Skip(1));
        return BooleanOperation.Imprint(this, [sheet], new Lineage(name ?? "imprint", FaceRole.Imprint));
    }

    /// <summary>Paints the selected faces.</summary>
    /// <exception cref="SelectorException">The query's cardinality assertion failed.</exception>
    public Solid Paint(FaceQuery faces, Appearance? appearance)
    {
        ArgumentNullException.ThrowIfNull(faces);
        var chosen = new HashSet<Face>(faces.Select(this), ReferenceEqualityComparer.Instance);
        return Paint(chosen.Contains, appearance);
    }

    private static Vec3 Perpendicular(Vec3 n)
    {
        Vec3 a = System.Math.Abs(n.X) < 0.9 ? Vec3.UnitX : Vec3.UnitY;
        return n.Cross(a).Normalized();
    }
}
