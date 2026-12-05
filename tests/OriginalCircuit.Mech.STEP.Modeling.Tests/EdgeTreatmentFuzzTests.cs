using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;
using Xunit.Abstractions;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

/// <summary>
/// Randomised edge treatments on prisms: every result must be valid and match an independent
/// construction (the extruder's own cap treatment, or Steiner's formula for a fully rounded
/// convex prism). The seed is fixed; set STEP_FUZZ_CASES for a longer run.
/// </summary>
public class EdgeTreatmentFuzzTests(ITestOutputHelper output)
{
    private static int Cases(int fallback) =>
        int.TryParse(Environment.GetEnvironmentVariable("STEP_FUZZ_CASES"), out int n) && n > 0 ? n : fallback;

    private static double Uniform(Random r, double lo, double hi) => lo + ((hi - lo) * r.NextDouble());

    /// <summary>A star-shaped polygon (concave corners likely) or a convex one, about the origin.</summary>
    private static List<Vec2> Polygon(Random r, bool convex)
    {
        int n = r.Next(3, 9);
        var angles = Enumerable.Range(0, n).Select(i => (2 * Math.PI * (i + Uniform(r, 0.1, 0.9)) / n)).ToList();
        double radius = Uniform(r, 1.5, 2.5);
        return [.. angles.Select(a => new Vec2(Math.Cos(a), Math.Sin(a)) * (convex ? radius : Uniform(r, 1.2, 2.5)))];
    }

    [Fact]
    public void Treated_caps_of_random_drafted_prisms_match_the_extruder()
    {
        int count = Cases(150), compared = 0;
        var failures = new List<string>();
        for (int i = 0; i < count; i++)
        {
            int seed = 31000 + i;
            var r = new Random(seed);
            Profile outline;
            try
            {
                outline = Profile.Polygon(Polygon(r, convex: false));
                if (r.Next(2) == 0)
                {
                    outline = outline.FilletCorners(CornerQuery.All, Uniform(r, 0.1, 0.4));
                }
            }
            catch (ModelingException)
            {
                continue;
            }

            double h = Uniform(r, 0.6, 2), size = Uniform(r, 0.03, 0.25);
            bool fillet = r.Next(3) != 0;
            EdgeTreatment treatment = fillet ? EdgeTreatment.Fillet(size) : EdgeTreatment.Chamfer(size);
            var plain = new ExtrudeOptions(Draft: Angle.Deg(r.Next(2) == 0 ? 0 : Uniform(r, 1, 10)), Name: "body");

            Solid body, expected;
            try
            {
                body = Feature.Extrude(outline, Workplane.XY, h, plain);
                expected = Feature.Extrude(outline, Workplane.XY, h, plain with { EndEdges = treatment });
                _ = expected.MassProperties.Volume;
            }
            catch (ModelingException)
            {
                // The extruder cannot treat this outline (too tight for the size): nothing to compare.
                continue;
            }

            try
            {
                EdgeQuery cap = Edges.Of(Faces.Of("body").Role(FaceRole.EndCap));
                Solid actual = fillet ? body.Fillet(cap, size) : body.Chamfer(cap, size);
                ValidationReport report = actual.Validate();
                double dv = Math.Abs(actual.MassProperties.Volume - expected.MassProperties.Volume);
                if (!report.IsValid || dv > 1e-9 * expected.MassProperties.Volume)
                {
                    failures.Add($"seed {seed}: valid {report.IsValid}, volume off by {dv:G3}");
                }

                compared++;
            }
            catch (ModelingException e)
            {
                failures.Add($"seed {seed}: {e.GetType().Name}: {e.Message}");
            }
        }

        output.WriteLine($"{compared} of {count} cases compared.");
        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
        Assert.True(compared > count / 2, $"only {compared} of {count} cases compared");
    }

    [Fact]
    public void Fully_rounded_convex_prisms_satisfy_steiners_formula()
    {
        // The prism is the Minkowski sum of an inner prism (outline offset by −r, height h − 2r)
        // and a ball of radius r: V = V' + S'r + M'r² + 4πr³/3, where S' is the inner surface
        // area and M' = Σ edge length × exterior angle / 2 = π·h' + π·P'/2 (P' the perimeter).
        int count = Cases(80);
        for (int i = 0; i < count; i++)
        {
            int seed = 52000 + i;
            var r = new Random(seed);
            List<Vec2> pts = Polygon(r, convex: true);
            double h = Uniform(r, 0.8, 2), rad = Uniform(r, 0.05, 0.3);
            Profile outline = Profile.Polygon(pts), inner = outline.Offset(-rad);
            if (inner.Outer.Segments.Count != pts.Count)
            {
                continue;
            }

            Solid prism = Feature.Extrude(outline, Workplane.XY, h);
            Solid round;
            try
            {
                round = prism.Fillet(Edges.All, rad);
            }
            catch (ModelingException e)
            {
                Assert.Fail($"seed {seed}: {e.Message}");
                return;
            }

            ValidationReport report = round.Validate();
            Assert.True(report.IsValid, $"seed {seed}: {report}");
            double hi = h - (2 * rad), a = inner.Area, p = inner.Outer.Length;
            double volume = (a * hi) + (((2 * a) + (p * hi)) * rad) + (((Math.PI * hi) + (Math.PI * p / 2)) * rad * rad) + (4.0 / 3 * Math.PI * Math.Pow(rad, 3));
            Assert.True(Math.Abs(volume - round.MassProperties.Volume) < 1e-9 * volume, $"seed {seed}: {round.MassProperties.Volume} vs {volume}");
        }
    }
}
