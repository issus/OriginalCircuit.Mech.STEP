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

    internal static Solid RandomSolid(Random r) => r.Next(2) == 0 ? RandomBox(r) : RandomPrism(r);

    private static readonly Vec3[] Axes = [Vec3.UnitX, Vec3.UnitY, Vec3.UnitZ, -Vec3.UnitX, -Vec3.UnitY, -Vec3.UnitZ];

    /// <summary>
    /// A grid-snapped round body on the axis through <paramref name="at"/> along
    /// <paramref name="axis"/>: a cylinder, a drafted cylinder (two cones from a parting line), a
    /// pointed cone or a sphere centred on the axis. Snapping makes tangencies (a box face at the
    /// radius, a sphere the radius of a cylinder) and coincident caps common.
    /// </summary>
    private static Solid RandomRound(Random r, Vec3 at, Vec3 axis)
    {
        Frame f = Placements.BuildFrame(at, axis, Math.Abs(axis.Z) < 0.9 ? Vec3.UnitZ : Vec3.UnitX);
        double radius = Grid * r.Next(1, 4), h = Grid * r.Next(1, 6);
        var place = Matrix4.FromFrame(f.Origin, f.X, f.Y, f.Z);
        return r.Next(4) switch
        {
            0 => Primitives.Cylinder(radius, h, f),
            1 => Feature.Extrude(Profile.Circle(radius), Workplane.XY, h, new ExtrudeOptions(Draft: Angle.Deg(5 * r.Next(1, 3)), NeutralOffset: Grid * r.Next(0, (int)(h / Grid) + 1))).Transformed(place),
            2 => Feature.Revolve(Profile.Polygon([Vec2.Zero, new Vec2(radius, 0), new Vec2(0, h)]), Workplane.XZ, Vec2.Zero, Vec2.UnitY).Transformed(place),
            _ => Feature.Revolve(Profile.Begin(new Vec2(0, -radius)).ArcTo(new Vec2(0, radius), Vec2.Zero).Close(), Workplane.XZ, Vec2.Zero, Vec2.UnitY)
                .Transformed(place).Translated(axis * (h / 2)),
        };
    }

    private static Vec3 SnapPoint(Random r) => new(Snap(r, 0, 3), Snap(r, 0, 3), Snap(r, 0, 3));

    /// <summary>A round body anywhere, on an axis along X, Y or Z (either way).</summary>
    internal static Solid RandomRound(Random r) => RandomRound(r, SnapPoint(r), Axes[r.Next(Axes.Length)]);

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
    public void Round_bodies_against_boxes_and_prisms_satisfy_the_volume_identities() =>
        RunCases(Cases(600), 120000, RandomRound, RandomSolid);

    /// <summary>
    /// Seeds that once failed: a sphere trimmed by planes close to its poles (the boundary
    /// integral needed adaptive refinement), and a sphere whose equator, cut by a coaxial plane,
    /// had a stretch with its midpoint at the projection point of the face's stereographic chart.
    /// </summary>
    [Fact]
    public void Previously_failing_round_body_seeds_pass()
    {
        RunCases(1, 120784, RandomRound, RandomSolid);
        (Solid A, Solid B) pair = default;
        RunCases(1, 150809, r => (pair = CoaxialPair(r)).A, _ => pair.B!);
    }

    [Fact]
    public void Coaxial_and_parallel_round_bodies_satisfy_the_volume_identities()
    {
        (Solid A, Solid B) pair = default;
        RunCases(Cases(500), 150000, r => (pair = CoaxialPair(r)).A, _ => pair.B!);
    }

    /// <summary>
    /// Pairs the kernel supports: any two round bodies on one axis, and two plain cylinders on
    /// parallel axes.
    /// </summary>
    internal static (Solid A, Solid B) CoaxialPair(Random r)
    {
        Vec3 axisPoint = SnapPoint(r);
        Vec3 axis = Axes[r.Next(Axes.Length)];
        Solid a = RandomRound(r, axisPoint, axis);
        if (r.Next(3) > 0)
        {
            return (a, RandomRound(r, axisPoint + (axis * Grid * r.Next(-4, 5)), Axes[(Array.IndexOf(Axes, axis) % 3) + (3 * r.Next(2))]));
        }

        // Two plain cylinders on parallel axes.
        Vec3 side = Math.Abs(axis.Z) < 0.9 ? Vec3.UnitZ : Vec3.UnitX;
        Frame fa = Placements.BuildFrame(axisPoint, axis, side);
        Frame fb = Placements.BuildFrame(axisPoint + (side * Grid * r.Next(-3, 4)) + (axis * Grid * r.Next(-2, 3)), axis, side);
        return (Primitives.Cylinder(Grid * r.Next(1, 4), Grid * r.Next(1, 6), fa), Primitives.Cylinder(Grid * r.Next(1, 4), Grid * r.Next(1, 6), fb));
    }

    [Fact]
    public void Round_bodies_and_prisms_turned_together_satisfy_the_volume_identities()
    {
        (Solid A, Solid B) pair = default;
        RunCases(Cases(300), 180000, r => (pair = TurnedRoundPair(r)).A, _ => pair.B!);
    }

    /// <summary>A round body and a prism sharing one random rotation.</summary>
    internal static (Solid A, Solid B) TurnedRoundPair(Random r)
    {
        var axis = new Vec3(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5);
        Matrix4 turn = Matrix4.Rotation(axis.Length > 1e-3 ? axis : Vec3.UnitZ, Angle.Rad(r.NextDouble() * 2 * Math.PI), new Vec3(1, 1, 1));
        Solid a = RandomRound(r).Transformed(turn);
        return (a, RandomSolid(r).Transformed(turn));
    }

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
