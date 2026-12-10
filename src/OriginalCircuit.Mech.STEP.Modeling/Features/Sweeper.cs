using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// Sweeps a section profile along a <see cref="PlanarPath"/> of straight runs and bends.
/// </summary>
/// <remarks>
/// <para>
/// The section is carried by a frame at each <em>station</em> (the ends of the pieces): origin on
/// the path, Z the direction of travel, Y the path plane's normal and X = Y × Z, which lies in the
/// path plane to the left of travel. Section coordinates (x, y) map to origin + x·X + y·Y, so the
/// profile (counter-clockwise in its own coordinates) is counter-clockwise about the direction of
/// travel, exactly as an extrusion's profile is about its direction.
/// </para>
/// <para>
/// A straight run translates the section: a line segment sweeps a plane and an arc a cylinder. A
/// bend turns the section about the bend axis, which passes through the bend centre along the
/// plane normal and therefore lies in the section plane, at x = ±R: a bend is a partial revolve
/// of the section about that axis, with the same planes, cylinders, cones, spheres and tori (see
/// <see cref="Revolver.RevolvedSurface"/>). The map from section to meridian coordinates
/// (h = ±y, ρ = R ∓ x) preserves orientation, and the meridian frame turns towards the travel
/// direction, so the faces orient as in an unmirrored revolve. Bends over π are split.
/// </para>
/// </remarks>
internal sealed class Sweeper
{
    private readonly Profile _section;
    private readonly string _name;
    private readonly BrepBuilder _b;
    private readonly double _tol;
    private readonly List<Frame> _stations = [];
    private readonly List<(Vec3 Centre, Vec3 Axis)?> _steps = []; // null: straight run
    private readonly bool _closed;

    public Sweeper(Profile section, PlanarPath path, string? name, ModelingTolerance? tolerance)
    {
        _section = section;
        _name = name ?? "sweep";
        _b = new BrepBuilder(tolerance);
        _tol = _b.Tolerance.Linear;
        if (path.Pieces.Count == 0)
        {
            throw new ArgumentException("The sweep path has no pieces.", nameof(path));
        }

        Workplane plane = path.Plane;
        Vec3 n = plane.Normal;
        Vec3 t = plane.DirectionOf(path.StartDirection).Normalized();
        var frame = new Frame(plane.PointAt(path.Start), n.Cross(t), n, t);
        _stations.Add(frame);
        (Vec2 lo, Vec2 hi) = section.Bounds;

        foreach (PathPiece piece in path.Pieces)
        {
            switch (piece)
            {
                case LinePiece line:
                {
                    Vec3 shift = frame.Z * line.Length;
                    frame = new Frame(frame.Origin + shift, frame.X, frame.Y, frame.Z);
                    _steps.Add(null);
                    _stations.Add(frame);
                    break;
                }

                case BendPiece bend:
                {
                    // The bend axis sits at x = +R (left turn) or −R (right turn) in the section;
                    // the section must stay clear of it.
                    if ((bend.Turn > 0 && hi.X >= bend.Radius - _tol) || (bend.Turn < 0 && lo.X <= -bend.Radius + _tol))
                    {
                        throw new ModelingException(
                            $"The section reaches the axis of a bend of radius {bend.Radius}; the bend radius must exceed the section's extent towards the bend centre.");
                    }

                    Vec3 centre = plane.PointAt(bend.Center);
                    Vec3 axis = bend.Turn > 0 ? n : -n;
                    int parts = SMath.Max(1, (int)SMath.Ceiling((SMath.Abs(bend.Turn) / SMath.PI) - 1e-9));
                    Matrix4 rotation = Matrix4.Rotation(axis, Angle.Rad(SMath.Abs(bend.Turn) / parts), centre);
                    for (int k = 0; k < parts; k++)
                    {
                        frame = new Frame(
                            rotation.TransformPoint(frame.Origin),
                            rotation.TransformDirection(frame.X).Normalized(),
                            rotation.TransformDirection(frame.Y).Normalized(),
                            rotation.TransformDirection(frame.Z).Normalized());
                        _steps.Add((centre, axis));
                        _stations.Add(frame);
                    }

                    break;
                }

                default:
                    throw new NotSupportedException($"Unknown path piece {piece.GetType().Name}.");
            }
        }

        // A path that comes back to its start heading the way it set out closes on itself: the
        // last station is the first, and the sweep is a ring with no caps.
        _closed = path.Pieces.Count > 1 && path.End.DistanceTo(path.Start) <= _tol
            && path.EndDirection.Dot(path.StartDirection) >= 1 - 1e-12;
    }

    public Solid Build()
    {
        int stations = _stations.Count;
        var capLoops = new List<List<(Edge Edge, bool SameSense)>>[2] { [], [] };
        int index0 = 0;
        foreach (Contour contour in _section.Contours)
        {
            IReadOnlyList<ProfileSegment> segs = contour.Segments;
            int n = segs.Count;

            var vertices = new Vertex[n][];
            for (int i = 0; i < n; i++)
            {
                vertices[i] = new Vertex[stations];
                for (int k = 0; k < stations; k++)
                {
                    vertices[i][k] = _closed && k == stations - 1 ? vertices[i][0] : _b.AddVertex(Place(_stations[k], segs[i].Start));
                }
            }

            // Longitudinal edges: the path of each section corner along each step.
            var rails = new Edge[n][];
            for (int i = 0; i < n; i++)
            {
                rails[i] = new Edge[stations - 1];
                for (int k = 0; k < stations - 1; k++)
                {
                    rails[i][k] = _steps[k] is (Vec3 c, Vec3 a)
                        ? _b.AddArc(vertices[i][k], vertices[i][k + 1], c + (a * (vertices[i][k].Point - c).Dot(a)), a)
                        : _b.AddLine(vertices[i][k], vertices[i][k + 1]);
                }
            }

            // The section's own edges at every station.
            var sections = new Edge[n][];
            for (int j = 0; j < n; j++)
            {
                int i1 = (j + 1) % n;
                sections[j] = new Edge[stations];
                for (int k = 0; k < stations; k++)
                {
                    sections[j][k] = _closed && k == stations - 1 ? sections[j][0] : segs[j] is ArcSegment arc
                        ? _b.AddArc(vertices[j][k], vertices[i1][k], Place(_stations[k], arc.Center), arc.Clockwise ? -_stations[k].Z : _stations[k].Z)
                        : _b.AddLine(vertices[j][k], vertices[i1][k]);
                }
            }

            for (int j = 0; j < n; j++)
            {
                int i0 = j, i1 = (j + 1) % n;
                var lineage = new Lineage(_name, FaceRole.Swept, segs[j].Name, index0 + j);
                for (int k = 0; k < stations - 1; k++)
                {
                    (SurfaceGeom surface, bool sameSense) = Surface(segs[j], k);
                    _b.AddFace(surface, sameSense,
                        [(sections[j][k], true), (rails[i1][k], true), (sections[j][k + 1], false), (rails[i0][k], false)],
                        lineage: lineage);
                }
            }

            capLoops[0].Add(Revolver.Reverse([.. Enumerable.Range(0, n).Select(j => (sections[j][0], true))]));
            capLoops[1].Add([.. Enumerable.Range(0, n).Select(j => (sections[j][stations - 1], true))]);
            index0 += n;
        }

        if (_closed)
        {
            return _b.Build();
        }

        // Start cap faces back along the path (contours reversed), end cap forward.
        Frame first = _stations[0], last = _stations[^1];
        _b.AddFace(new PlaneGeom(Placements.BuildFrame(first.Origin, -first.Z, first.X)), true, capLoops[0][0], capLoops[0].Skip(1),
            lineage: new Lineage(_name, FaceRole.StartCap));
        _b.AddFace(new PlaneGeom(Placements.BuildFrame(last.Origin, last.Z, last.X)), true, capLoops[1][0], capLoops[1].Skip(1),
            lineage: new Lineage(_name, FaceRole.EndCap));
        return _b.Build();
    }

    /// <summary>The surface a section segment sweeps over step <paramref name="k"/>.</summary>
    private (SurfaceGeom Surface, bool SameSense) Surface(ProfileSegment seg, int k)
    {
        Frame f = _stations[k];
        if (_steps[k] is (Vec3 c, Vec3 a))
        {
            Vec3 toSection = f.Origin - c;
            Vec3 x = (toSection - (a * toSection.Dot(a))).Normalized();
            (double H, double R) Meridian(Vec2 p)
            {
                Vec3 q = Place(f, p) - c;
                return (q.Dot(a), q.Dot(x));
            }

            (double H, double R) centre = seg is ArcSegment arc ? Meridian(arc.Center) : default;
            return Revolver.RevolvedSurface(seg, Meridian(seg.Start), Meridian(seg.End), centre, c, a, x, mirrored: false, _tol);
        }

        if (seg is ArcSegment circle)
        {
            // The region is inside a counter-clockwise arc: outward is away from the axis.
            return (new CylinderGeom(Placements.BuildFrame(Place(f, circle.Center), f.Z, f.X), circle.Radius), !circle.Clockwise);
        }

        // A line: the region is to its left (about Z), so outward is direction × Z.
        Vec3 start = Place(f, seg.Start);
        Vec3 along = (Place(f, seg.End) - start).Normalized();
        return (new PlaneGeom(Placements.BuildFrame(start, along.Cross(f.Z), along)), true);
    }

    private static Vec3 Place(Frame f, Vec2 p) => f.PointAt(p.X, p.Y, 0);
}
