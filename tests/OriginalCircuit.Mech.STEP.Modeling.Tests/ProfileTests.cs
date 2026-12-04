using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

public class ProfileTests
{
    private const double Tol = 1e-9;

    /// <summary>Every joint between consecutive segments of every contour is closed exactly.</summary>
    private static void AssertClosed(Profile p)
    {
        foreach (Contour c in p.Contours)
        {
            for (int i = 0; i < c.Segments.Count; i++)
            {
                Assert.Equal(c.Segments[i].End, c.Segments[(i + 1) % c.Segments.Count].Start);
            }
        }
    }

    [Fact]
    public void Rectangle_has_named_sides_and_exact_area()
    {
        Profile p = Profile.Rect(4, 2, new Vec2(1, 1));
        Assert.Equal(8, p.Area, Tol);
        Assert.Equal(["-Y", "+X", "+Y", "-X"], p.Segments.Select(s => s.Name));
        Assert.True(p.Outer.IsCounterClockwise);
        Assert.True(p.Contains(new Vec2(1, 1)));
        Assert.False(p.Contains(new Vec2(3.5, 1)));
        Assert.Equal((new Vec2(-1, 0), new Vec2(3, 2)), p.Bounds);
    }

    [Fact]
    public void Circle_is_two_arcs_with_area_pi_r_squared()
    {
        Profile p = Profile.Circle(1.5, new Vec2(2, -1));
        Assert.Equal(2, p.Segments.Count);
        Assert.All(p.Segments, s => Assert.IsType<ArcSegment>(s));
        Assert.Equal(Math.PI * 1.5 * 1.5, p.Area, 1e-12);
        Assert.True(p.Contains(new Vec2(2, 0.4)));
        Assert.False(p.Contains(new Vec2(2, 0.6)));
        Assert.Equal((new Vec2(0.5, -2.5), new Vec2(3.5, 0.5)), p.Bounds);
    }

    [Fact]
    public void Rounded_and_chamfered_rectangles_have_closed_form_areas()
    {
        Profile rounded = Profile.RoundedRect(3.5, 2.8, 0.4);
        Assert.Equal((3.5 * 2.8) - ((4 - Math.PI) * 0.4 * 0.4), rounded.Area, 1e-12);
        Assert.Equal(8, rounded.Segments.Count);
        Assert.All(rounded.Corners, c => Assert.True(c.IsTangent));
        AssertClosed(rounded);

        Profile chamfered = Profile.ChamferedRect(3, 2, 0.3);
        Assert.Equal(6 - (4 * 0.5 * 0.3 * 0.3), chamfered.Area, 1e-12);
        Assert.Contains(chamfered.Segments, s => s.Name == "+X+Y");
    }

    [Fact]
    public void Obround_with_full_round_ends_drops_the_zero_length_sides()
    {
        Profile p = Profile.Obround(4, 2);
        Assert.Equal(6, p.Segments.Count); // two lines and four quarter arcs
        Assert.Equal((2 * 2) + (Math.PI * 1 * 1), p.Area, 1e-12);
        AssertClosed(p);
    }

    [Fact]
    public void Single_corner_marker_chamfer_only_changes_that_corner()
    {
        Profile p = Profile.ChamferedRect(2.85, 2.33, new CornerSpec(TopLeft: EdgeTreatment.Chamfer(0.5)));
        Assert.Equal((2.85 * 2.33) - 0.125, p.Area, 1e-12);
        Assert.Equal(5, p.Segments.Count);
    }

    [Fact]
    public void Polygon_is_normalised_counter_clockwise_and_concave_corners_are_detected()
    {
        // An L shape given clockwise.
        Profile p = Profile.Polygon([new(0, 0), new(0, 2), new(1, 2), new(1, 1), new(2, 1), new(2, 0)]);
        Assert.True(p.Outer.IsCounterClockwise);
        Assert.Equal(3, p.Area, Tol);
        Assert.Single(p.Corners, c => c.IsConcave);
        Assert.Equal(new Vec2(1, 1), p.Corners.Single(c => c.IsConcave).Point);
    }

    [Fact]
    public void Concave_fillet_adds_material_and_stays_tangent()
    {
        Profile l = Profile.Polygon([new(0, 0), new(2, 0), new(2, 1), new(1, 1), new(1, 2), new(0, 2)]);
        Profile f = l.FilletCorners(CornerQuery.Concave, 0.25);
        Assert.Equal(3 + ((1 - (Math.PI / 4)) * 0.25 * 0.25), f.Area, 1e-12);
        Assert.Equal(5, f.Corners.Count(c => !c.IsTangent)); // the five convex corners remain sharp
        AssertClosed(f);
    }

    [Fact]
    public void Fillet_between_a_line_and_an_arc_is_tangent_to_both()
    {
        // A "D": a line closed by a counter-clockwise half circle.
        Profile d = Profile.Begin(new Vec2(1, -1))
            .ArcTo(new Vec2(1, 1), new Vec2(1, 0))
            .Close();
        Profile f = d.FilletCorners(CornerQuery.All, 0.2);
        Assert.Equal(4, f.Segments.Count);
        Assert.All(f.Corners, c => Assert.True(c.IsTangent, $"corner at {c.Point} turns {c.Turn}"));
        Assert.True(f.Area < d.Area);
        AssertClosed(f);
    }

    [Fact]
    public void Fillet_that_does_not_fit_is_refused()
    {
        Profile p = Profile.Rect(1, 1);
        Assert.Throws<InvalidProfileException>(() => p.FilletCorners(CornerQuery.All, 0.6));
        Assert.Throws<InvalidProfileException>(() => p.ChamferCorners(CornerQuery.All, 1.2));
    }

    [Fact]
    public void Offset_with_miter_and_round_joins_matches_closed_forms()
    {
        Profile r = Profile.Rect(3, 2);
        Assert.Equal(5 * 4, r.Offset(1).Area, 1e-12);
        Assert.Equal((3 * 2) + (2 * (3 + 2) * 1) + Math.PI, r.Offset(1, OffsetJoin.Round).Area, 1e-12);
        Assert.Equal(1.5 * 0.5, r.Offset(-0.75).Area, 1e-12);

        // Shrinking a rounded rectangle shrinks its corner radius by the same amount.
        Profile rr = Profile.RoundedRect(3, 2, 0.5).Offset(-0.25);
        Assert.Equal((2.5 * 1.5) - ((4 - Math.PI) * 0.25 * 0.25), rr.Area, 1e-12);
        Assert.All(rr.Segments.OfType<ArcSegment>(), a => Assert.Equal(0.25, a.Radius, 1e-12));
    }

    [Fact]
    public void Offset_that_collapses_an_arc_or_segment_is_refused()
    {
        Assert.Throws<InvalidProfileException>(() => Profile.RoundedRect(3, 2, 0.5).Offset(-0.6));
        Assert.Throws<InvalidProfileException>(() => Profile.Rect(3, 2).Offset(-1.2));
    }

    [Fact]
    public void Holes_reduce_area_and_are_clockwise()
    {
        Profile p = Profile.Rect(4, 4).WithHole(Profile.Circle(1));
        Assert.Equal(16 - Math.PI, p.Area, 1e-12);
        Assert.False(p.Holes[0].IsCounterClockwise);
        Assert.False(p.Contains(Vec2.Zero));
        Assert.True(p.Contains(new Vec2(1.5, 1.5)));

        // Growing the region shrinks the hole; growing it by the hole radius would close it.
        Assert.Equal(25 - (Math.PI * 0.25), p.Offset(0.5).Area, 1e-12);
        Assert.Throws<InvalidProfileException>(() => p.Offset(1));
    }

    [Fact]
    public void Self_crossing_and_misplaced_holes_are_refused()
    {
        Assert.Throws<InvalidProfileException>(() => Profile.Polygon([new(0, 0), new(1, 1), new(1, 0), new(0, 1)]));
        Assert.Throws<InvalidProfileException>(() => Profile.Rect(1, 1).WithHole(Profile.Circle(0.2, new Vec2(3, 0))));
        Assert.Throws<InvalidProfileException>(() => Profile.Rect(1, 1).WithHole(Profile.Circle(0.6)));
    }

    [Fact]
    public void Builder_arcs_through_points_and_tangent_arcs_are_exact()
    {
        Profile p = Profile.Begin(new Vec2(0, 0))
            .LineTo(new Vec2(2, 0))
            .TangentArcTo(new Vec2(2, 2))
            .LineTo(new Vec2(0, 2), "top")
            .Close("left");
        var arc = Assert.IsType<ArcSegment>(p.Segments[1]);
        Assert.Equal(new Vec2(2, 1), arc.Center);
        Assert.False(arc.Clockwise);
        Assert.Equal(4 + (Math.PI / 2), p.Area, 1e-12);
        Assert.Equal("top", p.Segments[2].Name);
        Assert.Equal("left", p.Segments[3].Name);

        Profile q = Profile.Begin(new Vec2(-1, 0)).ArcThrough(new Vec2(0, -1), new Vec2(1, 0)).Close();
        var a = Assert.IsType<ArcSegment>(q.Segments[0]);
        Assert.True(a.Center.ApproximatelyEquals(Vec2.Zero, 1e-12));
        Assert.Equal(Math.PI / 2, q.Area, 1e-12);
    }

    [Fact]
    public void Transforms_keep_area_and_orientation()
    {
        Profile p = Profile.RoundedRect(3, 2, 0.4, new Vec2(1, 0));
        Profile mirrored = p.Mirrored(Vec2.Zero, Vec2.UnitY);
        Assert.True(mirrored.Outer.IsCounterClockwise);
        Assert.Equal(p.Area, mirrored.Area, 1e-12);
        Assert.Equal(-2.5, mirrored.Bounds.Min.X, 1e-12);

        Profile rotated = p.Rotated(Angle.Deg(90));
        Assert.Equal(p.Area, rotated.Area, 1e-12);
        Assert.Equal(-1, rotated.Bounds.Min.X, 1e-12);
        Assert.Equal(2.5, rotated.Bounds.Max.Y, 1e-12);

        Profile slot = Profile.Slot(new Vec2(0, 0), new Vec2(3, 4), 1);
        Assert.Equal((5 * 1) + (Math.PI * 0.25), slot.Area, 1e-12);
    }

    [Fact]
    public void Named_segments_carry_their_names()
    {
        Profile p = Profile.Rect(2, 1).Named("cathode", 1);
        Assert.Equal("cathode", p.Segments[1].Name);
        Assert.Equal("-Y", p.Segments[0].Name);
    }
}
