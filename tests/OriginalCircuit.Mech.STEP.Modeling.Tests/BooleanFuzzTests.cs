using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;
using Xunit.Abstractions;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

/// <summary>
/// Randomised boolean checks against volume identities:
/// V(A ∪ B) + V(A ∩ B) = V(A) + V(B) and V(A − B) = V(A) − V(A ∩ B), with every piece of every
/// result valid. Inputs are snapped to a coarse grid so that coincident faces, shared edges and
/// touching vertices are common, not rare. The seed is fixed; set STEP_FUZZ_CASES for a longer run.
/// </summary>
public class BooleanFuzzTests(ITestOutputHelper output)
{
    private const double Grid = 0.5;

    private static int Cases(int fallback) =>
        int.TryParse(Environment.GetEnvironmentVariable("STEP_FUZZ_CASES"), out int n) && n > 0 ? n : fallback;

    private static double Snap(Random r, double lo, double hi) => lo + (Grid * r.Next(0, (int)Math.Round((hi - lo) / Grid) + 1));

    private static Solid RandomBox(Random r)
    {
        while (true)
        {
            double x0 = Snap(r, 0, 3), x1 = Snap(r, 0, 3), y0 = Snap(r, 0, 3), y1 = Snap(r, 0, 3), z0 = Snap(r, 0, 3), z1 = Snap(r, 0, 3);
            if (x0 != x1 && y0 != y1 && z0 != z1)
            {
                return Primitives.Box(new Vec3(Math.Min(x0, x1), Math.Min(y0, y1), Math.Min(z0, z1)),
                    new Vec3(Math.Max(x0, x1), Math.Max(y0, y1), Math.Max(z0, z1)));
            }
        }
    }

    /// <summary>A grid-snapped rectilinear or star-shaped polygon extruded along a random axis.</summary>
    private static Solid RandomPrism(Random r)
    {
        while (true)
        {
            try
            {
                List<Vec2> pts = r.Next(2) == 0 ? Rectilinear(r) : Star(r);
                Profile p = Profile.Polygon(pts);
                double z0 = Snap(r, 0, 2.5), h = Grid * r.Next(1, 4);
                Solid s = Feature.Extrude(p, Workplane.XY.Offset(z0), h);
                return r.Next(3) switch
                {
                    0 => s,
                    1 => s.Rotated(new Vec3(1.5, 1.5, 1.5), Vec3.UnitX, Angle.Deg(90)),
                    _ => s.Rotated(new Vec3(1.5, 1.5, 1.5), Vec3.UnitY, Angle.Deg(90)),
                };
            }
            catch (ModelingException)
            {
                // a degenerate polygon: draw again
            }
        }
    }

    private static List<Vec2> Rectilinear(Random r)
    {
        // An L or U shape: a rectangle with one or two rectangular bites from its edges.
        double x0 = Snap(r, 0, 1), y0 = Snap(r, 0, 1), x1 = x0 + (Grid * r.Next(2, 5)), y1 = y0 + (Grid * r.Next(2, 5));
        double bx = x1 - (Grid * r.Next(1, (int)Math.Round((x1 - x0) / Grid))), by = y1 - (Grid * r.Next(1, (int)Math.Round((y1 - y0) / Grid)));
        return [new(x0, y0), new(x1, y0), new(x1, by), new(bx, by), new(bx, y1), new(x0, y1)];
    }

    private static List<Vec2> Star(Random r)
    {
        int n = r.Next(3, 7);
        var c = new Vec2(1.5, 1.5);
        var pts = new List<Vec2>();
        for (int i = 0; i < n; i++)
        {
            double a = (2 * Math.PI * (i + (0.6 * r.NextDouble()))) / n;
            double rad = 0.5 + (r.NextDouble() * 1.2);
            pts.Add(new Vec2(Math.Round((c.X + (rad * Math.Cos(a))) / Grid) * Grid, Math.Round((c.Y + (rad * Math.Sin(a))) / Grid) * Grid));
        }

        return pts;
    }

    private static Solid RandomSolid(Random r) => r.Next(2) == 0 ? RandomBox(r) : RandomPrism(r);

    private static double Volume(IReadOnlyList<Solid> pieces, string what, int seed)
    {
        foreach (Solid s in pieces)
        {
            ValidationReport report = s.Validate();
            Assert.True(report.IsValid, $"seed {seed}: {what} piece invalid: {report}");
        }

        return pieces.Sum(p => p.MassProperties.Volume);
    }

    private void RunCases(int count, int baseSeed, Func<Random, Solid> makeA, Func<Random, Solid> makeB)
    {
        int voids = 0;
        for (int i = 0; i < count; i++)
        {
            int seed = baseSeed + i;
            var r = new Random(seed);
            Solid a = makeA(r), b = makeB(r);
            double va = a.MassProperties.Volume, vb = b.MassProperties.Volume;
            double vu, vi, vd;
            try
            {
                vu = Volume(Booleans.Union(a, b), "union", seed);
                vi = Volume(Booleans.Intersect(a, b), "intersect", seed);
            }
            catch (Exception e) when (e is not Xunit.Sdk.XunitException)
            {
                throw new Xunit.Sdk.XunitException($"seed {seed}: {e}");
            }

            Assert.True(Math.Abs(vu + vi - va - vb) <= 1e-9 * (va + vb), $"seed {seed}: V(A∪B) + V(A∩B) = {vu + vi} but V(A) + V(B) = {va + vb}");
            try
            {
                vd = Volume(Booleans.Subtract(a, b), "subtract", seed);
            }
            catch (UnsupportedGeometryException e) when (e.Message.Contains("void", StringComparison.Ordinal))
            {
                voids++;
                continue;
            }
            catch (Exception e) when (e is not Xunit.Sdk.XunitException)
            {
                throw new Xunit.Sdk.XunitException($"seed {seed}: {e}");
            }

            Assert.True(Math.Abs(vd - (va - vi)) <= 1e-9 * va, $"seed {seed}: V(A−B) = {vd} but V(A) − V(A∩B) = {va - vi}");
        }

        output.WriteLine($"{count} cases, {voids} subtractions refused for leaving a void.");
    }

    [Fact]
    public void Random_snapped_boxes_satisfy_the_volume_identities() => RunCases(Cases(1500), 1000, RandomBox, RandomBox);

    [Fact]
    public void Random_snapped_prisms_satisfy_the_volume_identities() => RunCases(Cases(800), 50000, RandomSolid, RandomSolid);

    [Fact]
    public void Snapped_pairs_turned_together_to_an_arbitrary_orientation_satisfy_the_volume_identities()
    {
        // Both bodies share one random rotation: the coincidences survive, but no coordinate is
        // exact any more.
        Matrix4 turn = Matrix4.Identity;
        Solid Turned(Random r, bool first)
        {
            if (first)
            {
                var axis = new Vec3(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5);
                turn = Matrix4.Rotation(axis.Length > 1e-3 ? axis : Vec3.UnitZ, Angle.Rad(r.NextDouble() * 2 * Math.PI), new Vec3(1, 1, 1));
            }

            return RandomSolid(r).Transformed(turn);
        }

        RunCases(Cases(600), 90000, r => Turned(r, true), r => Turned(r, false));
    }
}
