using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling.Analysis;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

public sealed class GeometryTests
{
    private static readonly Frame Tilted = Placements.BuildFrame(new Vec3(1, -2, 0.5), new Vec3(1, 2, 3), new Vec3(0, 1, 0));

    public static TheoryData<string> SurfaceNames => ["plane", "cylinder", "cone", "sphere", "torus"];

    private static (SurfaceGeom Kernel, ISurfaceEvaluator Reader) Pair(string name) => name switch
    {
        "plane" => (new PlaneGeom(Tilted), new PlaneSurface(Tilted)),
        "cylinder" => (new CylinderGeom(Tilted, 1.5), new CylinderSurface(Tilted, 1.5)),
        "cone" => (new ConeGeom(Tilted, 1.5, 0.3), new ConeSurface(Tilted, 1.5, 0.3)),
        "sphere" => (new SphereGeom(Tilted, 1.5), new SphereSurface(Tilted, 1.5)),
        _ => (new TorusGeom(Tilted, 3, 0.75), new TorusSurface(Tilted, 3, 0.75)),
    };

    [Theory]
    [MemberData(nameof(SurfaceNames))]
    public void Kernel_surfaces_match_the_reader_evaluators(string name)
    {
        // The kernel writes what the reader reads back: both must parameterise identically.
        (SurfaceGeom kernel, ISurfaceEvaluator reader) = Pair(name);
        foreach ((double u, double v) in new[] { (0.3, 0.4), (-2.0, 0.9), (2.9, -0.7) })
        {
            Assert.True(reader.Evaluate(u, v).ApproximatelyEquals(kernel.Evaluate(u, v), 1e-12));
            Assert.True(reader.Normal(u, v).ApproximatelyEquals(kernel.Normal(u, v), 1e-9), $"{name} normal at ({u},{v})");
        }
    }

    [Theory]
    [MemberData(nameof(SurfaceNames))]
    public void Derivatives_match_finite_differences_and_projection_round_trips(string name)
    {
        (SurfaceGeom s, _) = Pair(name);
        const double h = 1e-6;
        foreach ((double u, double v) in new[] { (0.3, 0.4), (-2.0, 0.9), (2.9, -0.7) })
        {
            (Vec3 du, Vec3 dv) = s.Derivatives(u, v);
            Vec3 fu = (s.Evaluate(u + h, v) - s.Evaluate(u - h, v)) / (2 * h);
            Vec3 fv = (s.Evaluate(u, v + h) - s.Evaluate(u, v - h)) / (2 * h);
            Assert.True(du.ApproximatelyEquals(fu, 1e-7), $"{name} du");
            Assert.True(dv.ApproximatelyEquals(fv, 1e-7), $"{name} dv");

            Vec3 p = s.Evaluate(u, v);
            (double pu, double pv) = s.Project(p);
            Assert.True(s.Evaluate(pu, pv).ApproximatelyEquals(p, 1e-9), $"{name} projection");
            Assert.True(s.DistanceTo(p) < 1e-9);
            Assert.Equal(0.25, s.DistanceTo(p + (s.Normal(u, v) * 0.25)), 9);
        }
    }

    [Fact]
    public void Curves_evaluate_project_and_measure_distance()
    {
        var circle = new CircleGeom(Tilted, 2);
        var ellipse = new EllipseGeom(Tilted, 3, 1);
        var line = new LineGeom(new Vec3(1, 1, 1), new Vec3(0, 0, 4));

        foreach (CurveGeom c in new CurveGeom[] { circle, ellipse, line })
        {
            foreach (double t in new[] { -2.5, 0.2, 1.7 })
            {
                Vec3 p = c.Evaluate(t);
                Assert.Equal(t, c.ParameterOf(p), 9);
                Assert.True(c.DistanceTo(p) < 1e-9);
                Vec3 fd = (c.Evaluate(t + 1e-6) - c.Evaluate(t - 1e-6)) / 2e-6;
                Assert.True(c.Derivative(t).ApproximatelyEquals(fd, 1e-6));
            }
        }

        Assert.Equal(0.5, circle.DistanceTo(Tilted.PointAt(2.5, 0, 0)), 12);
        Assert.Equal(Math.Sqrt(0.25 + 0.09), circle.DistanceTo(Tilted.PointAt(0, 2.5, 0.3)), 12);
        Assert.Equal(0.5, ellipse.DistanceTo(Tilted.PointAt(0, 1.5, 0)), 9);
        Assert.Equal(1, line.DistanceTo(new Vec3(2, 1, 7)), 12);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(8)]
    [InlineData(24)]
    public void Gauss_legendre_is_exact_to_degree_2n_minus_1(int n)
    {
        (double[] x, double[] w) = GaussLegendre.Rule(n);
        Assert.Equal(2, w.Sum(), 12);
        int degree = (2 * n) - 1;
        double integral = x.Zip(w, (xi, wi) => wi * Math.Pow(xi, degree - 1)).Sum();
        Assert.Equal(2.0 / degree, integral, 12); // ∫₋₁¹ x^(2n−2) dx
        Assert.Equal(0, x.Zip(w, (xi, wi) => wi * Math.Pow(xi, degree)).Sum(), 12);
    }

    [Fact]
    public void Edge_parameters_run_forward_across_the_branch_cut()
    {
        var b = new BrepBuilder();
        Vertex a = b.AddVertex(new Vec3(-1, 0.1, 0).Normalized());
        Vertex c = b.AddVertex(new Vec3(-1, -0.1, 0).Normalized());
        Edge e = b.AddArc(a, c, Vec3.Zero, Vec3.UnitZ);
        Assert.True(e.T1 > e.T0);
        Assert.True(e.T1 - e.T0 < 0.3, "short arc across ±π");
        Assert.True(e.PointAtFraction(0.5).ApproximatelyEquals(new Vec3(-1, 0, 0), 1e-12));
    }

    [Fact]
    public void Appearance_validates_and_parses()
    {
        Appearance a = Appearance.FromHex("#FF8000", "Orange");
        Assert.Equal(1, a.Red, 12);
        Assert.Equal(128 / 255.0, a.Green, 12);
        Assert.Equal(0, a.Blue, 12);
        Assert.Equal("Orange", a.Name);
        Assert.Throws<ArgumentOutOfRangeException>(() => new Appearance(1.2, 0, 0));
        Assert.Throws<FormatException>(() => Appearance.FromHex("12345"));
        Assert.Equal(Appearance.FromBytes(255, 128, 0, "Orange"), a);
    }

    [Fact]
    public void Paint_and_part_composition_are_immutable()
    {
        var red = new Appearance(1, 0, 0);
        var grey = new Appearance(0.5, 0.5, 0.5);
        Solid box = Primitives.Box(Vec3.Zero, new Vec3(1, 1, 1)).WithAppearance(grey);
        Solid painted = box.Paint(f => f.Lineage!.Role == FaceRole.EndCap, red);

        Assert.All(box.Faces, f => Assert.Null(f.Appearance));
        Assert.Equal(red, painted.EffectiveAppearance(painted.Faces.Single(f => f.Lineage!.Role == FaceRole.EndCap)));
        Assert.Equal(grey, painted.EffectiveAppearance(painted.Faces.First(f => f.Lineage!.Role == FaceRole.Side)));
        Assert.True(painted.Validate().IsValid);

        Part part = new Part("p").Add("body", painted).Add("pin", Primitives.Cylinder(0.2, 1), red);
        Assert.Equal(["body", "pin"], part.Bodies.Select(b => b.Name));
        Assert.Equal(red, part.Bodies[1].Solid.Appearance);
        Assert.Throws<ArgumentException>(() => part.Add("pin", box));
    }
}
