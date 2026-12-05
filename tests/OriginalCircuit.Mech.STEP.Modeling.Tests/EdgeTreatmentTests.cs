using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

/// <summary>Fillets and chamfers on the edges of existing solids, checked against closed forms.</summary>
public class EdgeTreatmentTests
{
    // The waste of a fillet of radius r on a right-angled edge: a square of side r less a quarter
    // disc, area (1 − π/4)r², with its centroid x̄ = r(5/6 − π/4)/(1 − π/4) from each face.
    private static double Waste(double r) => (1 - (Math.PI / 4)) * r * r;

    private static double WasteCentroid(double r) => r * ((5.0 / 6) - (Math.PI / 4)) / (1 - (Math.PI / 4));

    private static Solid Box(double x0, double y0, double z0, double x1, double y1, double z1) =>
        Primitives.Box(new Vec3(x0, y0, z0), new Vec3(x1, y1, z1));

    private static Solid Valid(Solid s)
    {
        ValidationReport r = s.Validate();
        Assert.True(r.IsValid, r.ToString());
        return s;
    }

    private static FaceQuery Top(string feature = "box") => Faces.Of(feature).Normal(Vec3.UnitZ);

    [Fact]
    public void A_filleted_box_edge_removes_the_corner_less_a_quarter_disc()
    {
        Solid box = Box(-2, -1.5, 0, 2, 1.5, 2);
        Solid round = Valid(box.Fillet(Edges.Nearest(new Vec3(0, -1.5, 2)).Single(), 0.3));
        Assert.Equal(box.MassProperties.Volume - (Waste(0.3) * 4), round.MassProperties.Volume, 1e-10);

        Face fillet = Assert.Single(Faces.Of("fillet").Role(FaceRole.Fillet).Select(round));
        CylinderGeom cyl = Assert.IsType<CylinderGeom>(fillet.Surface);
        Assert.Equal(0.3, cyl.Radius, 12);
        Assert.True(cyl.Frame.Origin.ApproximatelyEquals(new Vec3(cyl.Frame.Origin.X, -1.2, 1.7), 1e-12));

        // The fillet ends on the end faces in quarter circles; the area loses 2r and gains πr/2 along the edge.
        Assert.Equal(2, round.Edges.Count(e => e.Curve is CircleGeom));
        double area = box.MassProperties.SurfaceArea - (2 * 0.3 * 4) + (Math.PI * 0.3 / 2 * 4) - (2 * Waste(0.3));
        Assert.Equal(area, round.MassProperties.SurfaceArea, 1e-9);
    }

    [Fact]
    public void A_filleted_inside_corner_gains_the_same_section()
    {
        // An L: the concave edge along Y at x = 1, z = 1 gets material added.
        Solid l = Feature.Extrude(Profile.Polygon([new(0, 0), new(3, 0), new(3, 1), new(1, 1), new(1, 3), new(0, 3)]),
            Workplane.XZ, 2, new ExtrudeOptions(Name: "l"));
        Solid round = Valid(l.Fillet(Edges.All.Concave().Single(), 0.25));
        Assert.Equal(l.MassProperties.Volume + (Waste(0.25) * 2), round.MassProperties.Volume, 1e-10);
        Assert.False(Assert.Single(Faces.Of("fillet").Select(round)).SameSense);
    }

    [Fact]
    public void A_chamfered_edge_removes_a_triangular_prism()
    {
        Solid box = Box(0, 0, 0, 4, 3, 2);
        Edge edge = Edges.Nearest(new Vec3(2, 0, 2)).Single().Select(box)[0];
        Solid bevel = Valid(box.Chamfer(Edges.Nearest(new Vec3(2, 0, 2)), 0.4));
        Assert.Equal(24 - (0.4 * 0.4 / 2 * 4), bevel.MassProperties.Volume, 1e-10);
        Assert.IsType<PlaneGeom>(Assert.Single(Faces.Of("chamfer").Role(FaceRole.Chamfer).Select(bevel)).Surface);

        // Unequal: 0.2 down the front face, 0.6 across the top.
        Solid uneven = Valid(box.Chamfer(Edges.Nearest(new Vec3(2, 0, 2)), 0.6, 0.2, Top()));
        Assert.Equal(24 - (0.6 * 0.2 / 2 * 4), uneven.MassProperties.Volume, 1e-10);
        Assert.Equal(2 - 0.2, uneven.Vertices.Where(v => Math.Abs(v.Point.Y) < 1e-12 && v.Point.Z < 2).Max(v => v.Point.Z), 12);
        Assert.Equal(0.6, uneven.Vertices.Where(v => Math.Abs(v.Point.Z - 2) < 1e-12).Min(v => v.Point.Y), 12);
        Assert.NotNull(edge);
    }

    [Fact]
    public void Top_edges_of_a_box_meet_in_mitred_ellipses()
    {
        // The waste swept round the top, mitred at the corners: area × the length of the path of
        // its centroid, which runs x̄ inside the outline.
        const double a = 4, b = 3, r = 0.4;
        Solid box = Box(-a / 2, -b / 2, 0, a / 2, b / 2, 1);
        Solid round = Valid(box.Fillet(Edges.Of(Top()), r));
        double path = 2 * (a + b - (4 * WasteCentroid(r)));
        Assert.Equal(box.MassProperties.Volume - (Waste(r) * path), round.MassProperties.Volume, 1e-10);
        Assert.Equal(4, round.Edges.Count(e => e.Curve is EllipseGeom));

        // The same body as the extruder's own cap fillet.
        Solid capped = Feature.Extrude(Profile.Rect(a, b), Workplane.XY, 1, new ExtrudeOptions(EndEdges: EdgeTreatment.Fillet(r)));
        Assert.Equal(capped.MassProperties.Volume, round.MassProperties.Volume, 1e-10);
        Assert.Equal(capped.MassProperties.SurfaceArea, round.MassProperties.SurfaceArea, 1e-9);
    }

    [Fact]
    public void Every_edge_of_a_box_rounds_to_the_rounded_box()
    {
        // The Minkowski sum of a box (a', b', c') and a ball of radius r.
        const double r = 0.3;
        Solid box = Box(0, 0, 0, 3, 2, 1.5);
        Solid round = Valid(box.Fillet(Edges.All, r));
        double ai = 3 - (2 * r), bi = 2 - (2 * r), ci = 1.5 - (2 * r);
        double volume = (ai * bi * ci) + (2 * r * ((ai * bi) + (bi * ci) + (ai * ci))) + (Math.PI * r * r * (ai + bi + ci)) + (4.0 / 3 * Math.PI * r * r * r);
        double area = (2 * ((ai * bi) + (bi * ci) + (ai * ci))) + (2 * Math.PI * r * (ai + bi + ci)) + (4 * Math.PI * r * r);
        Assert.Equal(volume, round.MassProperties.Volume, 1e-10);
        Assert.Equal(area, round.MassProperties.SurfaceArea, 1e-9);
        Assert.Equal(8, Faces.Of("fillet").Role(FaceRole.Blend).Select(round).Count);
        Assert.Equal(12, Faces.Of("fillet").Role(FaceRole.Fillet).Select(round).Count);
        AssertTangentAcrossBlends(round);
    }

    [Fact]
    public void Every_edge_of_a_box_chamfers_to_a_point_at_each_corner()
    {
        // Inclusion–exclusion over the removed wedges: each edge takes (d²/2)·length, each of the
        // 24 pairs of wedges meeting at a corner overlaps in d³/3 (u + v < d, u + w < d), and each
        // corner's triple overlap is d³/4, so V = abc − 2d²(a + b + c) + 6d³.
        const double a = 3, b = 2, c = 1.5, d = 0.3;
        Solid box = Box(0, 0, 0, a, b, c);
        Solid bevel = Valid(box.Chamfer(Edges.All, d));
        Assert.Equal((a * b * c) - (2 * d * d * (a + b + c)) + (6 * d * d * d), bevel.MassProperties.Volume, 1e-10);
        Assert.Equal(12, Faces.Of("chamfer").Role(FaceRole.Chamfer).Select(bevel).Count);
        Assert.Equal(6 + 12, bevel.Faces.Count);

        // Each corner is the point where its three chamfer planes meet, d/2 in from every face.
        Assert.Contains(bevel.Vertices, v => v.Point.ApproximatelyEquals(new Vec3(a - (d / 2), b - (d / 2), c - (d / 2)), 1e-12));
        Assert.Equal(8 * 4, bevel.Vertices.Count);
    }

    [Fact]
    public void Unequal_chamfers_on_every_edge_match_the_box_cut_by_their_planes()
    {
        // d1 along the top, bottom and ±X faces (every edge has exactly one of those), d2 along
        // the other face; the result is the box less the half-space beyond each chamfer plane.
        const double d1 = 0.3, d2 = 0.15;
        Solid box = Box(0, 0, 0, 3, 2, 1.5);
        FaceQuery first = Faces.All.Where(f => f.Surface is PlaneGeom p && (Math.Abs(p.Frame.Z.Z) > 0.5 || Math.Abs(p.Frame.Z.X) > 0.5));
        Solid bevel = Valid(box.Chamfer(Edges.All, d1, d2, first));

        Solid cut = box;
        HashSet<Face> firstFaces = [.. first.Select(box)];
        foreach (Edge e in box.Edges)
        {
            IReadOnlyList<Face> f = box.FacesOf(e);
            (Face f1, Face f2) = firstFaces.Contains(f[0]) ? (f[0], f[1]) : (f[1], f[0]);
            Vec3 p = e.PointAtFraction(0.5), n1 = Outward(f1, p), n2 = Outward(f2, p);
            Vec3 s1 = p - (n2 * d1), s2 = p - (n1 * d2);
            Vec3 normal = (s2 - s1).Cross(e.End.Point - e.Start.Point).Normalized();
            cut = cut.CutPlane(s1, normal.Dot(n1 + n2) > 0 ? normal : -normal);
        }

        Assert.Equal(cut.MassProperties.Volume, bevel.MassProperties.Volume, 1e-10);
        Assert.Equal(cut.MassProperties.SurfaceArea, bevel.MassProperties.SurfaceArea, 1e-9);
        Assert.Equal(cut.Faces.Count, bevel.Faces.Count);
    }

    private static Vec3 Outward(Face f, Vec3 p)
    {
        (double u, double v) = f.Surface.Project(p);
        return f.OutwardNormal(u, v);
    }

    /// <summary>
    /// A prism along Y whose section is a trapezoid with a slanted right side, and the two top
    /// edges meeting at its far top right corner: along the slanted side and across the end face.
    /// The slant meets the top at a different angle from the end face, so the corner is asymmetric.
    /// </summary>
    private static (Solid Body, EdgeQuery Corner, Vertex At) Trapezoid()
    {
        Solid body = Feature.Extrude(Profile.Polygon([new(0, 0), new(4, 0), new(3.4, 2), new(0, 2)]), Workplane.XZ, 3, new ExtrudeOptions(Name: "box"));
        FaceQuery slant = Faces.All.Where(f => f.Surface is PlaneGeom p && Math.Abs(p.Frame.Z.X) > 0.5);
        double yEnd = body.Bounds.Max.Y;
        FaceQuery end = Faces.All.Where(f => f.Surface is PlaneGeom p && Math.Abs(p.Frame.Z.Y) > 0.99 && Math.Abs(f.Loops[0].Coedges[0].Edge.Start.Point.Y - yEnd) < 1e-9);
        HashSet<Edge> picked = [.. Edges.Between(Top(), slant).Select(body), .. Edges.Between(Top(), end).Select(body)];
        EdgeQuery corner = Edges.All.Where(picked.Contains);
        Vertex at = body.Vertices.Single(v => v.Point.ApproximatelyEquals(new Vec3(3.4, yEnd, 2), 1e-9));
        return (body, corner, at);
    }

    [Fact]
    public void Chamfers_meeting_at_an_asymmetric_corner_match_the_cut_body()
    {
        // The slanted face's chamfer reaches less far down the vertical edge than the end face's,
        // so it ends first and the end face's chamfer runs on over the slanted face.
        (Solid body, EdgeQuery corner, _) = Trapezoid();
        foreach ((double d1, double d2) in (ReadOnlySpan<(double, double)>)[(0.3, 0.3), (0.2, 0.5), (0.5, 0.2)])
        {
            Solid bevel = Valid(body.Chamfer(corner, d1, d2, Top()));
            List<List<Vec3>> cut = ConvexPolyhedron.Of(body);
            foreach (Edge e in corner.Select(body))
            {
                IReadOnlyList<Face> f = body.FacesOf(e);
                Vec3 p = e.PointAtFraction(0.5), t = (e.End.Point - e.Start.Point).Normalized();
                Face top = f.Single(x => Outward(x, p).Z > 0.99), side = f.Single(x => !ReferenceEquals(x, top));
                Vec3 nt = Outward(top, p), ns = Outward(side, p);
                Vec3 mt = nt.Cross(t), ms = ns.Cross(t);
                mt = mt.Dot(ns) > 0 ? -mt : mt;
                ms = ms.Dot(nt) > 0 ? -ms : ms;
                Vec3 s0 = p + (mt * d1), s1 = p + (ms * d2);
                Vec3 normal = (s1 - s0).Cross(t).Normalized();
                cut = ConvexPolyhedron.Clip(cut, s0, normal.Dot(nt + ns) > 0 ? normal : -normal);
            }

            Assert.Equal(ConvexPolyhedron.Volume(cut), bevel.MassProperties.Volume, 1e-10);
            Assert.Equal(cut.Count, bevel.Faces.Count);
            Assert.Contains(Faces.Of("chamfer").Role(FaceRole.Chamfer).Select(bevel), f => f.Loops[0].Coedges.Count == 5);
        }
    }

    [Fact]
    public void Fillets_meeting_at_an_asymmetric_corner_remove_both_wedges()
    {
        // Near the corner the rounded body is the body less each fillet's wedge (the region
        // between the two faces and the fillet cylinder, extended along the edge): sample points
        // and compare with the result's own point classification.
        const double r = 0.3;
        (Solid body, EdgeQuery corner, Vertex at) = Trapezoid();
        Solid round = Valid(body.Fillet(corner, r));
        Assert.Contains(round.Edges, e => e.Curve is EllipseGeom);
        AssertTangentAcrossBlends(round);

        // The blend that runs on past the other's end has a five-sided face.
        Assert.Contains(Faces.Of("fillet").Role(FaceRole.Fillet).Select(round), f => f.Loops[0].Coedges.Count == 5);

        var inside = new Boolean.SolidClassifier(round.Faces, round.Tolerance.Linear);
        var original = new Boolean.SolidClassifier(body.Faces, body.Tolerance.Linear);
        var wedges = corner.Select(body).Select(e => EdgeTreatmentFuzzTests.Wedge.Of(body, e, r)).ToList();
        var rng = new Random(7);
        int compared = 0, removed = 0;
        for (int i = 0; i < 4000; i++)
        {
            // A box reaching 1.5r into the material from the corner (−x, −y, −z) and 0.3r out of it.
            Vec3 x = at.Point + (new Vec3(rng.NextDouble() - 0.85, rng.NextDouble() - 0.85, rng.NextDouble() - 0.85) * (1.8 * r));
            if (body.Faces.Any(f => f.Surface.DistanceTo(x) < 1e-4) || wedges.Any(w => w.NearBoundary(x)))
            {
                continue;
            }

            bool expected = original.Contains(x) && !wedges.Any(w => w.Contains(x));
            Assert.True(expected == inside.Contains(x), $"{x}: expected {(expected ? "inside" : "outside")}");
            compared++;
            removed += original.Contains(x) && !expected ? 1 : 0;
        }

        Assert.True(compared > 3000 && removed > 50, $"{compared} points compared, {removed} removed");
    }

    /// <summary>A moulded body: <paramref name="outline"/> drafted 8° both ways from a parting line 0.5 up, 1.2 tall.</summary>
    private static Solid DoubleDrafted(Profile outline) =>
        Feature.Extrude(outline, Workplane.XY, 1.2, new ExtrudeOptions(Draft: Angle.Deg(8), NeutralOffset: 0.5, Name: "body"));

    private static (double Exterior, double Interior) Angles(Solid s, Edge e)
    {
        IReadOnlyList<Face> f = s.FacesOf(e);
        Vec3 p = e.PointAtFraction(0.5);
        double exterior = Math.Acos(Math.Clamp(Outward(f[0], p).Dot(Outward(f[1], p)), -1, 1));
        return (exterior, Math.PI - exterior);
    }

    /// <summary>The waste of a fillet of radius r on an edge with interior angle α: the kite less the sector, r²(cot(α/2) − (π − α)/2).</summary>
    private static double FilletWaste(double r, double alpha) => r * r * ((1 / Math.Tan(alpha / 2)) - ((Math.PI - alpha) / 2));

    [Fact]
    public void Corner_edges_of_a_body_drafted_both_ways_meet_at_the_parting_line()
    {
        // The corner edges above and below the parting line meet the parting-line edges in four-
        // edge corners. The blends meet in the parting plane, which with the caps cuts each one's
        // waste prism square to the edge's own z-extent: the removed volume is Σ waste × length.
        Solid body = DoubleDrafted(Profile.Rect(4, 3));
        EdgeQuery corners = Edges.All.Where(e => e.Curve is LineGeom l && Math.Abs(l.Direction.Z) > 0.9);
        List<Edge> edges = corners.Select(body).ToList();
        Assert.Equal(8, edges.Count);

        const double r = 0.3, d = 0.25;
        Solid round = Valid(body.Fillet(corners, r));
        double waste = edges.Sum(e => FilletWaste(r, Angles(body, e).Interior) * (e.End.Point - e.Start.Point).Length);
        Assert.Equal(body.MassProperties.Volume - waste, round.MassProperties.Volume, 1e-10);
        Assert.Equal(4, round.Edges.Count(e => e.Curve is EllipseGeom && Math.Abs(e.Start.Point.Z - 0.5) < 1e-12 && Math.Abs(e.End.Point.Z - 0.5) < 1e-12));
        AssertTangentAcrossBlends(round);

        Solid bevel = Valid(body.Chamfer(corners, d));
        double cut = edges.Sum(e => 0.5 * d * d * Math.Sin(Angles(body, e).Interior) * (e.End.Point - e.Start.Point).Length);
        Assert.Equal(body.MassProperties.Volume - cut, bevel.MassProperties.Volume, 1e-10);
    }

    [Fact]
    public void A_body_drafted_both_ways_rounds_fully_by_steiners_formula()
    {
        // Every edge rounded: four fillets meet at each parting-line corner in a four-sided sphere
        // patch (all four faces moved in by r pass through one point, by symmetry). The body is
        // the inner polytope (faces moved in by r) grown by a ball.
        const double r = 0.15;
        Solid body = DoubleDrafted(Profile.Rect(4, 3));
        Solid round = Valid(body.Fillet(Edges.All, r));
        List<List<Vec3>> inner = ConvexPolyhedron.Of(Primitives.Box(new Vec3(-9, -9, -9), new Vec3(9, 9, 9)));
        foreach (Face f in body.Faces)
        {
            Vec3 p = f.Loops[0].Coedges[0].StartVertex.Point, n = Outward(f, p);
            inner = ConvexPolyhedron.Clip(inner, p - (n * r), n);
        }

        double volume = ConvexPolyhedron.Volume(inner) + (ConvexPolyhedron.Area(inner) * r) + (ConvexPolyhedron.MeanCurvature(inner) * r * r) + (4.0 / 3 * Math.PI * r * r * r);
        Assert.Equal(volume, round.MassProperties.Volume, 1e-10);
        Assert.Equal(4, round.Faces.Count(f => f.Surface is SphereGeom && f.Loops[0].Coedges.Count == 4));
        AssertTangentAcrossBlends(round);
    }

    [Fact]
    public void The_parting_line_of_a_rounded_body_rounds_and_bevels_by_pappus()
    {
        // The parting line runs round the outline; at the seams the fillets along the sides meet
        // those round the corners smoothly. The waste section (symmetric about the parting plane)
        // sweeps the outline with its centroid x̄ inside it: removed = area × (perimeter − 2πx̄).
        Profile outline = Profile.RoundedRect(4, 3, 0.5);
        Solid body = DoubleDrafted(outline);
        EdgeQuery parting = Edges.All.Where(e => Math.Abs(e.Start.Point.Z - 0.5) < 1e-12 && Math.Abs(e.End.Point.Z - 0.5) < 1e-12);
        Edge side = parting.Select(body).First(e => e.Curve is LineGeom);
        double alpha = Angles(body, side).Interior, theta = Math.PI - alpha, perimeter = outline.Outer.Length;

        // Fillet: the kite (P, s₁, c, s₂) less the sector at c; centroids measured from P inwards.
        const double r = 0.15, d = 0.06;
        double dist = r / Math.Sin(alpha / 2), leg = r / Math.Tan(alpha / 2);
        double kite = r * leg, kiteX = ((leg * Math.Cos(alpha / 2)) + dist) / 3;
        double sector = r * r * theta / 2, sectorX = dist - (4 * r * Math.Sin(theta / 2) / (3 * theta));
        double waste = kite - sector, wasteX = ((kite * kiteX) - (sector * sectorX)) / waste;
        Solid round = Valid(body.Fillet(parting, r));
        Assert.Equal(body.MassProperties.Volume - (waste * (perimeter - (2 * Math.PI * wasteX))), round.MassProperties.Volume, 1e-10);
        Assert.Equal(4, round.Faces.Count(f => f.Surface is TorusGeom));

        // Chamfer: the triangle (P, s₁, s₂), centroid 2d·cos(α/2)/3 in.
        double tri = 0.5 * d * d * Math.Sin(alpha), triX = 2 * d * Math.Cos(alpha / 2) / 3;
        Solid bevel = Valid(body.Chamfer(parting, d));
        Assert.Equal(body.MassProperties.Volume - (tri * (perimeter - (2 * Math.PI * triX))), bevel.MassProperties.Volume, 1e-10);
    }

    [Fact]
    public void One_edge_of_a_smooth_chain_treats_the_whole_chain()
    {
        // One straight top edge of a rounded block: the treatment follows the tangent chain round
        // the corners, so the result is the extruder's own cap treatment.
        Profile outline = Profile.RoundedRect(4, 3, 0.5);
        Solid block = Feature.Extrude(outline, Workplane.XY, 1, new ExtrudeOptions(Name: "box"));
        EdgeQuery one = Edges.Nearest(new Vec3(0, -1.5, 1)).Single();
        Solid capped = Feature.Extrude(outline, Workplane.XY, 1, new ExtrudeOptions(EndEdges: EdgeTreatment.Fillet(0.2)));
        AssertSameBody(capped, Valid(block.Fillet(one, 0.2)));
        Solid bevelled = Feature.Extrude(outline, Workplane.XY, 1, new ExtrudeOptions(EndEdges: EdgeTreatment.Chamfer(0.2)));
        AssertSameBody(bevelled, Valid(block.Chamfer(one, 0.2)));

        // Without propagation the fillet would have to stop where the corner starts, which it cannot.
        Assert.Throws<UnsupportedGeometryException>(() => block.Fillet(one, 0.2, followTangents: false));

        // A chain does not cross a sharp corner, nor join an edge of the other convexity.
        Solid box = Box(0, 0, 0, 4, 3, 2);
        Solid single = Valid(box.Fillet(Edges.Nearest(new Vec3(2, 0, 2)).Single(), 0.3));
        Assert.Single(Faces.Of("fillet").Role(FaceRole.Fillet).Select(single));
    }

    [Fact]
    public void Vertical_then_top_edges_round_like_a_capped_rounded_rectangle()
    {
        const double r = 0.15;
        Solid box = Box(-2, -1.5, 0, 2, 1.5, 1);
        Solid corners = Valid(box.Fillet(Edges.All.Where(e => e.Curve is LineGeom l && Math.Abs(l.Direction.Z) > 0.99), 0.5, "corners"));
        Solid round = Valid(corners.Fillet(Edges.Of(Top()), r));
        Solid capped = Feature.Extrude(Profile.RoundedRect(4, 3, 0.5), Workplane.XY, 1, new ExtrudeOptions(EndEdges: EdgeTreatment.Fillet(r)));
        Assert.Equal(capped.MassProperties.Volume, round.MassProperties.Volume, 1e-10);
        Assert.Equal(4, round.Faces.Count(f => f.Surface is TorusGeom));
        AssertTangentAcrossBlends(round);
    }

    [Theory]
    [InlineData(0.0, 0.1)]
    [InlineData(8.0, 0.1)]
    [InlineData(12.0, 0.2)]
    public void A_drafted_body_rounds_like_the_extruders_cap_fillet(double draftDegrees, double r)
    {
        foreach (Profile outline in (Profile[])[Profile.Rect(4.9, 3.9), Profile.RoundedRect(4.9, 3.9, 0.7), Profile.ChamferedRect(4.9, 3.9, 0.5)])
        {
            var plain = new ExtrudeOptions(Draft: Angle.Deg(draftDegrees), Name: "body");
            Solid body = Feature.Extrude(outline, Workplane.XY, 1.5, plain);
            Solid round = Valid(body.Fillet(Edges.Of(Faces.Of("body").Role(FaceRole.EndCap)), r));
            Solid capped = Feature.Extrude(outline, Workplane.XY, 1.5, plain with { EndEdges = EdgeTreatment.Fillet(r) });
            Assert.Equal(capped.MassProperties.Volume, round.MassProperties.Volume, 1e-10);
            Assert.Equal(capped.MassProperties.SurfaceArea, round.MassProperties.SurfaceArea, 1e-9);
            AssertTangentAcrossBlends(round);
        }
    }

    /// <summary>A 2 × 2 square whose top side bulges into an arc about the origin, meeting the sides at 45°.</summary>
    private static Profile DShape() =>
        Profile.Begin(new Vec2(-1, -1)).LineTo(new Vec2(1, -1)).LineTo(new Vec2(1, 1)).ArcTo(new Vec2(-1, 1), Vec2.Zero).Close();

    private static EdgeQuery Vertical => Edges.All.Where(e => e.Curve is LineGeom l && Math.Abs(l.Direction.Z) > 0.99);

    private static void AssertSameBody(Solid expected, Solid actual)
    {
        Assert.Equal(expected.MassProperties.Volume, actual.MassProperties.Volume, 1e-10);
        Assert.Equal(expected.MassProperties.SurfaceArea, actual.MassProperties.SurfaceArea, 1e-9);
        Assert.Equal(expected.Faces.Count, actual.Faces.Count);
    }

    [Fact]
    public void Edges_along_a_cylinder_round_and_bevel_like_the_profiles_corners()
    {
        // Where a side meets an arc of the outline, the edge between them runs along a ruling of
        // the cylinder; treating it matches treating the outline's corner and extruding.
        Profile d = DShape();
        Solid body = Feature.Extrude(d, Workplane.XY, 1);
        EdgeQuery arcCorners = Vertical.Where(e => e.Start.Point.Y > 0.9);
        CornerQuery top = CornerQuery.Where(c => c.Point.Y > 0.9);

        AssertSameBody(Feature.Extrude(d.FilletCorners(top, 0.3), Workplane.XY, 1), Valid(body.Fillet(arcCorners, 0.3)));
        AssertSameBody(Feature.Extrude(d.ChamferCorners(top, 0.25), Workplane.XY, 1), Valid(body.Chamfer(arcCorners, 0.25)));
        AssertSameBody(Feature.Extrude(d.ChamferCorners(top, 0.1, 0.4), Workplane.XY, 1),
            Valid(body.Chamfer(arcCorners.Where(e => e.Start.Point.X > 0), 0.1, 0.4, Faces.All.Where(f => f.Surface is PlaneGeom))
                .Chamfer(Vertical.Where(e => e.Start.Point.X < -0.9 && e.Start.Point.Y > 0.9), 0.4, 0.1, Faces.All.Where(f => f.Surface is PlaneGeom))));
    }

    [Fact]
    public void Edges_along_holes_and_into_bosses_round_like_the_profiles_corners()
    {
        // A notch (a hole's wall, the cylinder's normal pointing at its axis) and a keyhole whose
        // neck meets the round head in concave corners (material added against a convex cylinder).
        Profile notch = Profile.Rect(4, 3).Subtract(Profile.Circle(0.8, new Vec2(0, 1.5)));
        Solid notched = Feature.Extrude(notch, Workplane.XY, 1);
        AssertSameBody(Feature.Extrude(notch.FilletCorners(CornerQuery.Where(c => c.Point.Y > 1.4 && Math.Abs(c.Point.X) < 1), 0.2), Workplane.XY, 1),
            Valid(notched.Fillet(Vertical.Where(e => e.Start.Point.Y > 1.4 && Math.Abs(e.Start.Point.X) < 1), 0.2)));

        Profile key = Profile.Circle(1).Union(Profile.Rect(2, 0.6, new Vec2(1.5, 0)));
        Solid keyhole = Feature.Extrude(key, Workplane.XY, 1);
        AssertSameBody(Feature.Extrude(key.FilletCorners(CornerQuery.Concave, 0.15), Workplane.XY, 1),
            Valid(keyhole.Fillet(Vertical.Concave(), 0.15)));
        AssertSameBody(Feature.Extrude(key.ChamferCorners(CornerQuery.Concave, 0.15), Workplane.XY, 1),
            Valid(keyhole.Chamfer(Vertical.Concave(), 0.15)));
    }

    [Fact]
    public void A_fully_rounded_prism_with_an_arc_side_satisfies_steiners_formula()
    {
        // Spheres close the corners where the arc meets the sides, between the cap, the side plane
        // and the cylinder; the body is the inner prism grown by a ball of radius r.
        const double h = 1.2, r = 0.2;
        Profile d = DShape(), inner = d.Offset(-r);
        Solid round = Valid(Feature.Extrude(d, Workplane.XY, h).Fillet(Edges.All, r));
        double hi = h - (2 * r), a = inner.Area, p = inner.Outer.Length;
        double volume = (a * hi) + (((2 * a) + (p * hi)) * r) + (((Math.PI * hi) + (Math.PI * p / 2)) * r * r) + (4.0 / 3 * Math.PI * r * r * r);
        Assert.Equal(volume, round.MassProperties.Volume, 1e-10);
        Assert.Equal(8, Faces.Of("fillet").Role(FaceRole.Blend).Select(round).Count);
        AssertTangentAcrossBlends(round);
    }

    [Fact]
    public void A_hole_rim_rounds_into_a_torus_and_bevels_into_a_cone()
    {
        const double R = 0.8, r = 0.2;
        Solid plate = Box(-2, -2, 0, 2, 2, 1).Subtract(Primitives.Cylinder(R, 3, Placements.BuildFrame(new Vec3(0, 0, -1), Vec3.UnitZ, Vec3.UnitX)));
        EdgeQuery rim = Edges.Between(Top(), Faces.All.Where(f => f.Surface is CylinderGeom));

        // Pappus: the waste section revolved about the axis at the radius of its centroid.
        Solid round = Valid(plate.Fillet(rim, r));
        Assert.Equal(plate.MassProperties.Volume - (2 * Math.PI * (R + WasteCentroid(r)) * Waste(r)), round.MassProperties.Volume, 1e-10);
        Assert.All(Faces.Of("fillet").AtLeast(2).Select(round), f => Assert.IsType<TorusGeom>(f.Surface));

        Solid bevel = Valid(plate.Chamfer(rim, r));
        Assert.Equal(plate.MassProperties.Volume - (2 * Math.PI * (R + (r / 3)) * (r * r / 2)), bevel.MassProperties.Volume, 1e-10);
        Assert.All(Faces.Of("chamfer").AtLeast(2).Select(bevel), f => Assert.IsType<ConeGeom>(f.Surface));
    }

    [Fact]
    public void A_pin_top_rounds_into_a_torus()
    {
        const double R = 1, h = 2, r = 0.25;
        Solid pin = Primitives.Cylinder(R, h);
        Solid round = Valid(pin.Fillet(Edges.All.Circular().Where(e => e.Start.Point.Z > 1), r));

        // The waste of a convex rim lies inside the radius: centroid at R − x̄.
        Assert.Equal((Math.PI * R * R * h) - (2 * Math.PI * (R - WasteCentroid(r)) * Waste(r)), round.MassProperties.Volume, 1e-10);
        Assert.Equal(h, round.Bounds.Max.Z, 12);
        Assert.Equal(R, round.Bounds.Max.X, 12);
    }

    [Fact]
    public void Inside_corners_round_a_boss_into_its_plate()
    {
        // Concave edges round the foot of a boss: the added section runs round the outline x̄
        // outside it, mitred at the corners where the boss's sharp vertical edges stand.
        const double a = 2, b = 1.2, r = 0.2;
        Solid plate = Box(-2, -2, 0, 2, 2, 0.5).Boss(Profile.Rect(a, b), Workplane.XY.Offset(0.5), 0.8, new ExtrudeOptions(Name: "boss"));
        Solid round = Valid(plate.Fillet(Edges.Of(Faces.Of("boss").Role(FaceRole.Side)).Concave().Exactly(4), r));
        double path = 2 * (a + b + (4 * WasteCentroid(r)));
        Assert.Equal(plate.MassProperties.Volume + (Waste(r) * path), round.MassProperties.Volume, 1e-10);
        AssertTangentAcrossBlends(round);
    }

    [Fact]
    public void A_fillet_running_into_an_oblique_face_ends_in_an_ellipse()
    {
        // The end face leans back (x = 3.5 − y/2); the waste prism is cut obliquely, so it holds
        // its section times the length of its centroid line.
        const double r = 0.3;
        Solid block = Box(0, 0, 0, 4, 2, 1).CutPlane(new Vec3(3.5, 0, 0), new Vec3(1, 0.5, 0));
        Solid round = Valid(block.Fillet(Edges.Nearest(new Vec3(1, 0, 1)), r));
        Assert.Equal(block.MassProperties.Volume - (Waste(r) * (3.5 - (0.5 * WasteCentroid(r)))), round.MassProperties.Volume, 1e-10);
        Assert.Single(round.Edges, e => e.Curve is EllipseGeom);
    }

    [Fact]
    public void Chamfered_caps_match_the_extruders_own()
    {
        foreach (Profile outline in (Profile[])[Profile.Rect(4, 3), Profile.RoundedRect(4, 3, 0.6), Profile.ChamferedRect(4, 3, 0.5)])
        {
            foreach (double draft in (double[])[0, 7])
            {
                var plain = new ExtrudeOptions(Draft: Angle.Deg(draft), Name: "body");
                Solid body = Feature.Extrude(outline, Workplane.XY, 1.2, plain);
                Solid bevel = Valid(body.Chamfer(Edges.Of(Faces.Of("body").Role(FaceRole.EndCap)), 0.15));
                Solid capped = Feature.Extrude(outline, Workplane.XY, 1.2, plain with { EndEdges = EdgeTreatment.Chamfer(0.15) });
                Assert.Equal(capped.MassProperties.Volume, bevel.MassProperties.Volume, 1e-10);
            }
        }
    }

    [Fact]
    public void Blend_faces_take_the_colour_of_the_faces_they_join_when_those_agree()
    {
        var red = Appearance.FromHex("#C03030");
        Solid box = Box(0, 0, 0, 2, 2, 1);
        Solid topRed = box.Paint(f => f.Surface is PlaneGeom p && p.Frame.Z.Z > 0.5, red);
        Assert.Null(Assert.Single(topRed.Fillet(Edges.Nearest(new Vec3(1, 0, 1)), 0.2).Faces, f => f.Lineage?.Role == FaceRole.Fillet).Appearance);
        Solid allRed = box.Paint(_ => true, red);
        Solid round = allRed.Fillet(Edges.All, 0.2);
        Assert.All(round.Faces, f => Assert.Equal(red, f.Appearance));
    }

    [Fact]
    public void A_filleted_body_takes_further_cuts()
    {
        Solid body = Valid(Box(-2, -1.5, 0, 2, 1.5, 1).Fillet(Edges.Of(Top()), 0.3));
        Solid tool = Feature.Extrude(Profile.Rect(0.6, 4), Workplane.XY.Offset(0.6), 1, new ExtrudeOptions(Name: "slot"));
        Solid slotted = Valid(body.Subtract(tool));
        Assert.Equal(body.MassProperties.Volume - body.Intersect(tool).MassProperties.Volume, slotted.MassProperties.Volume, 1e-10);
        Assert.Equal(body.MassProperties.Volume - (0.6 * 0.4 * 3) + (Waste(0.3) * 0.6 * 2), slotted.MassProperties.Volume, 1e-10);
    }

    [Fact]
    public void Unsupported_configurations_are_reported()
    {
        Solid box = Box(0, 0, 0, 2, 2, 2);
        Solid l = Feature.Extrude(Profile.Polygon([new(0, 0), new(3, 0), new(3, 1), new(1, 1), new(1, 3), new(0, 3)]), Workplane.XY, 2);
        Assert.Throws<UnsupportedGeometryException>(() => l.Chamfer(Edges.All, 0.2));
        Assert.Throws<UnsupportedGeometryException>(() => box.Fillet(Edges.Nearest(new Vec3(1, 0, 2)), 2.5));
        Assert.ThrowsAny<ModelingException>(() => CurvedBooleanTests.Sphere(1, Vec3.Zero).Fillet(Edges.All, 0.1));
        Assert.Throws<ArgumentOutOfRangeException>(() => box.Fillet(Edges.All, 0));

        // A radius of half the pin's or more leaves no ring torus.
        Assert.Throws<UnsupportedGeometryException>(() => Primitives.Cylinder(1, 2).Fillet(Edges.All.Circular().Where(e => e.Start.Point.Z > 1), 0.6));
    }

    [Fact]
    public void A_treatment_wider_than_the_wall_it_runs_along_is_reported()
    {
        // A C-shaped section with a 0.2 wall at x = 2.8..3; the edges round its +X end face run
        // along that wall on the two side faces, so their springs leave the wall beyond 0.2.
        Solid c = Feature.Extrude(Profile.Polygon([new(0, 0), new(3, 0), new(3, 2), new(0, 2), new(0, 1.8), new(2.8, 1.8), new(2.8, 0.2), new(0, 0.2)]), Workplane.XY, 1);
        EdgeQuery end = Edges.All.Where(e => e.Start.Point.X > 2.9 && e.End.Point.X > 2.9);
        Assert.Throws<UnsupportedGeometryException>(() => c.Fillet(end, 0.3));
        Assert.Throws<UnsupportedGeometryException>(() => c.Chamfer(end, 0.3));

        // Narrower than the wall it is fine, and removes the fillet waste along the end's four edges
        // (less the mitred corners, as on a plain end of the same size).
        Solid rounded = Valid(c.Fillet(end, 0.15));
        Solid plain = Box(2.5, 0, 0, 3, 2, 1);
        double removed = plain.MassProperties.Volume - Valid(plain.Fillet(Edges.All.Where(e => e.Start.Point.X > 2.9 && e.End.Point.X > 2.9), 0.15)).MassProperties.Volume;
        Assert.Equal(c.MassProperties.Volume - removed, rounded.MassProperties.Volume, 1e-10);
    }

    [Fact]
    public void A_cosmetic_round_falls_back_to_a_chamfer_then_to_nothing()
    {
        Solid pin = Primitives.Cylinder(1, 2);
        EdgeQuery top = Edges.All.Circular().Where(e => e.Start.Point.Z > 1);
        var report = new List<string>();
        Solid bevelled = Valid(pin.FilletOrChamfer(top, 0.6, report, "top round"));
        Assert.Contains(bevelled.Faces, f => f.Lineage?.Role == FaceRole.Chamfer);
        string line = Assert.Single(report);
        Assert.StartsWith("top round: alternative 1 failed", line, StringComparison.Ordinal);

        report.Clear();
        Solid same = pin.FilletOrChamfer(top, 1.5, report);
        Assert.Same(pin, same);
        Assert.Equal(2, report.Count);
        Assert.EndsWith("skipped.", report[1], StringComparison.Ordinal);

        report.Clear();
        Assert.NotSame(pin, pin.FilletOrChamfer(top, 0.2, report));
        Assert.Empty(report);
    }

    /// <summary>
    /// Along every edge where a blend face meets another face, the two faces' normals agree
    /// (fillets and sphere corners are tangent to what they join), except where fillets meet each
    /// other in a mitre.
    /// </summary>
    internal static void AssertTangentAcrossBlends(Solid s)
    {
        int checkedEdges = 0;
        foreach (Edge e in s.Edges)
        {
            IReadOnlyList<Face> f = s.FacesOf(e);
            bool blend0 = f[0].Lineage?.Role is FaceRole.Fillet or FaceRole.Blend;
            bool blend1 = f[1].Lineage?.Role is FaceRole.Fillet or FaceRole.Blend;
            if (blend0 == blend1 && !(blend0 && (f[0].Lineage!.Role == FaceRole.Blend || f[1].Lineage!.Role == FaceRole.Blend)))
            {
                continue;
            }

            for (int i = 1; i < 4; i++)
            {
                Vec3 p = e.PointAtFraction(i / 4.0);
                (double u0, double v0) = f[0].Surface.Project(p);
                (double u1, double v1) = f[1].Surface.Project(p);
                double dot = f[0].OutwardNormal(u0, v0).Dot(f[1].OutwardNormal(u1, v1));
                if (blend0 && blend1)
                {
                    Assert.True(dot > 1 - 1e-9, $"blend corner not tangent at {p}: {dot}");
                }
                else if (dot < 1 - 1e-9)
                {
                    // A fillet ending on a face it is not tangent to (a run-out) is a crease; a
                    // spring curve is not.
                    Assert.True(e.Curve is not LineGeom || f.All(x => x.Surface is not CylinderGeom), $"spring not tangent at {p}: {dot}");
                }
            }

            checkedEdges++;
        }

        Assert.True(checkedEdges > 0);
    }
}
