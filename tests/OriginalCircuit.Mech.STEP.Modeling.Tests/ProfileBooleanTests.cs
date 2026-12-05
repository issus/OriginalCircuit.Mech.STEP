using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

public class ProfileBooleanTests
{
    [Fact]
    public void Overlapping_rectangles_follow_inclusion_exclusion()
    {
        Profile a = Profile.Rect(4, 2);
        Profile b = Profile.Rect(2, 4, new Vec2(1, 0));

        // Overlap is 2 × 2 = 4.
        Assert.Equal(8 + 8 - 4, a.Union(b).Area, 1e-12);
        Assert.Equal(4, a.Intersect(b).Area, 1e-12);
        Assert.Equal(8 - 4, a.Subtract(b).Area, 1e-12);
        Assert.Equal(8, a.Union(b).Segments.Count); // a plus-like shape with merged collinear sides
    }

    [Fact]
    public void Circle_and_square_areas_are_exact()
    {
        Profile square = Profile.Rect(2, 2);
        Profile circle = Profile.Circle(1, new Vec2(1, 1));

        // A quarter of the circle lies inside the square.
        double quarter = Math.PI / 4;
        Assert.Equal(quarter, square.Intersect(circle).Area, 1e-12);
        Assert.Equal(4 - quarter, square.Subtract(circle).Area, 1e-12);
        Assert.Equal(4 + Math.PI - quarter, square.Union(circle).Area, 1e-12);
    }

    [Fact]
    public void Notch_cut_into_a_pad_keeps_exact_arcs_and_names()
    {
        Profile pad = Profile.Rect(2, 1);
        Profile notch = Profile.Circle(0.25, new Vec2(1, 0));
        Profile cut = pad.Subtract(notch);
        Assert.Equal(2 - (Math.PI * 0.25 * 0.25 / 2), cut.Area, 1e-12);
        Assert.Contains(cut.Segments, s => s is ArcSegment { Clockwise: true });
        Assert.Equal(2, cut.Segments.Count(s => s.Name == "+X")); // the right side, split by the notch
    }

    [Fact]
    public void Inner_subtraction_makes_a_hole_and_shared_edges_merge()
    {
        Profile ring = Profile.Rect(4, 4).Subtract(Profile.Circle(1));
        Assert.Single(ring.Holes);
        Assert.Equal(16 - Math.PI, ring.Area, 1e-12);

        // Two rectangles sharing an edge union into one rectangle with four sides.
        Profile joined = Profile.Rect(2, 1, new Vec2(-1, 0)).Union(Profile.Rect(2, 1, new Vec2(1, 0)));
        Assert.Equal(4, joined.Area, 1e-12);
        Assert.Equal(4, joined.Segments.Count);
    }

    [Fact]
    public void Disconnected_results_are_reported_as_separate_regions()
    {
        Profile bar = Profile.Rect(6, 1);
        Profile cutter = Profile.Rect(1, 3);
        IReadOnlyList<Profile> halves = Profile.Boolean(bar, cutter, ProfileBooleanOp.Subtract);
        Assert.Equal(2, halves.Count);
        Assert.All(halves, h => Assert.Equal(2.5, h.Area, 1e-12));
        Assert.Throws<InvalidProfileException>(() => bar.Subtract(cutter));
        Assert.Empty(Profile.Boolean(Profile.Rect(1, 1), Profile.Rect(1, 1, new Vec2(5, 5)), ProfileBooleanOp.Intersect));
    }

    [Theory]
    [InlineData(0.15)]  // a radius whose centre and lowest point do not subtract exactly in floating point
    [InlineData(0.25)]
    public void A_ray_grazing_an_arc_end_at_the_bottom_of_its_circle_counts_the_crossing(double r)
    {
        // A pad whose top right corner is bitten by a notch centred on its right side: the
        // boundary runs up the right side to the notch's lowest point, then round the notch's arc.
        // A ray along +X at that height grazes the circle exactly at the arc's end, where the
        // boundary crosses from below the ray to above it: one crossing.
        Profile pad = Profile.Rect(1, 2, new Vec2(-0.5, 0)).Subtract(Profile.Circle(r, new Vec2(0, 1)));
        Vec2 left = new(-2, 1 - r), right = new(0.5, 1 - r);
        Assert.False(pad.Contains(left));
        Assert.False(pad.Contains(right));
        Assert.True(pad.Contains(new Vec2(-0.5, 1 - r)));

        // So a notch level with it but beyond the pad is disjoint from it.
        Assert.Empty(Profile.Boolean(pad, Profile.Circle(r, new Vec2(-2, 1)), ProfileBooleanOp.Intersect));
    }

    [Fact]
    public void A_ray_grazing_the_inside_of_an_arc_does_not_cross_it()
    {
        // The top half of a circle: a ray through the arc's highest point only touches it.
        Profile dome = Profile.Begin(new Vec2(1, 0)).ArcTo(new Vec2(-1, 0), Vec2.Zero).Close();
        Assert.False(dome.Contains(new Vec2(-2, 1)));
        Assert.True(dome.Contains(new Vec2(0, 0.5)));
    }
}
