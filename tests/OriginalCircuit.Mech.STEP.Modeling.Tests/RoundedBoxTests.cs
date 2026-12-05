using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

public class RoundedBoxTests
{
    [Theory]
    [InlineData(2, 1.5, 1, 0.2)]
    [InlineData(1, 1, 1, 0.45)]
    [InlineData(3.2, 1.6, 0.55, 0.05)]
    public void Rounded_box_has_the_closed_form_volume_and_area(double x, double y, double z, double r)
    {
        Solid s = Feature.RoundedBox(new Vec3(x, y, z), r, new Vec3(1, -2, 0.5));
        ValidationReport report = s.Validate();
        Assert.True(report.IsValid, report.ToString());
        Assert.Equal(26, s.Faces.Count);

        // Inner box a·b·c grown by r: faces a·b·r, edges π r²/4 per unit length, corners a ball.
        double a = x - (2 * r), b = y - (2 * r), c = z - (2 * r);
        double volume = (a * b * c) + (2 * r * ((a * b) + (b * c) + (c * a))) + (Math.PI * r * r * (a + b + c)) + (4.0 / 3 * Math.PI * r * r * r);
        double area = (2 * ((a * b) + (b * c) + (c * a))) + (2 * Math.PI * r * (a + b + c)) + (4 * Math.PI * r * r);
        Assert.Equal(volume, s.MassProperties.Volume, 1e-10);
        Assert.Equal(area, s.MassProperties.SurfaceArea, 1e-10);
        Assert.True(s.MassProperties.Centroid.ApproximatelyEquals(new Vec3(1, -2, 0.5), 1e-10));

        Box3 box = s.Bounds;
        Assert.True(box.Min.ApproximatelyEquals(new Vec3(1 - (x / 2), -2 - (y / 2), 0.5 - (z / 2)), 1e-12), box.Min.ToString());
        Assert.True(box.Max.ApproximatelyEquals(new Vec3(1 + (x / 2), -2 + (y / 2), 0.5 + (z / 2)), 1e-12), box.Max.ToString());
    }

    [Fact]
    public void Faces_are_named_and_rounds_are_fillets()
    {
        Solid s = Feature.RoundedBox(new Vec3(2, 2, 1), 0.1, name: "chip");
        Assert.Equal(6, s.Faces.Count(f => f.Lineage!.Role == FaceRole.Side));
        Assert.Equal(20, s.Faces.Count(f => f.Lineage!.Role == FaceRole.Fillet));
        Face top = s.Faces.Single(f => f.Lineage!.Segment == "+Z");
        Assert.True(top.Surface.DistanceTo(new Vec3(0, 0, 0.5)) < 1e-12);
        Assert.All(s.Faces, f => Assert.Equal("chip", f.Lineage!.Feature));
    }

    [Fact]
    public void Zero_radius_is_a_box_and_bad_radii_are_refused()
    {
        Assert.Equal(6, Feature.RoundedBox(new Vec3(1, 2, 3), 0).Faces.Count);
        Assert.Throws<ArgumentException>(() => Feature.RoundedBox(new Vec3(1, 2, 3), 0.5));
        Assert.Throws<ArgumentException>(() => Feature.RoundedBox(new Vec3(1, 2, 3), -0.1));
        Assert.Throws<ArgumentException>(() => Feature.RoundedBox(new Vec3(0, 2, 3), 0.1));
    }
}
