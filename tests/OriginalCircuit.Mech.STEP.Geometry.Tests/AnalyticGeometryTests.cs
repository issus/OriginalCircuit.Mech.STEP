using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Schema;
using static OriginalCircuit.Mech.STEP.Geometry.Tests.MathTests;

namespace OriginalCircuit.Mech.STEP.Geometry.Tests;

public sealed class AnalyticGeometryTests
{
    private const double Pi = System.Math.PI;

    private static StepModel Model(string data) => StepModel.Parse(
        "ISO-10303-21;\r\nHEADER;\r\nFILE_SCHEMA(('AUTOMOTIVE_DESIGN { 1 0 10303 214 1 1 1 1 }'));\r\n" +
        "ENDSEC;\r\nDATA;\r\n" + data + "ENDSEC;\r\nEND-ISO-10303-21;\r\n");

    private static T Get<T>(StepModel m, long id) where T : StepInstance => (T)m.Resolve(id)!;

    // ---- placement ---------------------------------------------------------

    [Fact]
    public void Axis_placement_builds_expected_frame()
    {
        StepModel m = Model(
            "#10=CARTESIAN_POINT('',(1.,2.,3.));\r\n" +
            "#11=DIRECTION('',(0.,0.,1.));\r\n" +
            "#12=DIRECTION('',(0.,1.,0.));\r\n" +
            "#13=AXIS2_PLACEMENT_3D('',#10,#11,#12);\r\n");

        Frame f = Placements.ToFrame(Get<Axis2Placement3d>(m, 13));
        AssertVec(new Vec3(1, 2, 3), f.Origin);
        AssertVec(new Vec3(0, 1, 0), f.X);   // ref_direction
        AssertVec(new Vec3(0, 0, 1), f.Z);   // axis
        AssertVec(new Vec3(-1, 0, 0), f.Y);  // Z x X, right-handed
    }

    [Fact]
    public void Axis_placement_orthonormalizes_ref_direction()
    {
        // ref_direction not perpendicular to the axis: it must be projected and normalised.
        StepModel m = Model(
            "#10=CARTESIAN_POINT('',(0.,0.,0.));\r\n" +
            "#11=DIRECTION('',(0.,0.,1.));\r\n" +
            "#12=DIRECTION('',(1.,1.,5.));\r\n" +
            "#13=AXIS2_PLACEMENT_3D('',#10,#11,#12);\r\n");

        Frame f = Placements.ToFrame(Get<Axis2Placement3d>(m, 13));
        Assert.Equal(1.0, f.X.Length, 9);
        Assert.Equal(0.0, f.X.Dot(f.Z), 9);             // X ⟂ Z
        AssertVec(new Vec3(1, 1, 0).Normalized(), f.X); // projection of ref into the XY plane
    }

    // ---- surfaces ----------------------------------------------------------

    private static ISurfaceEvaluator Surface(StepModel m, long id) =>
        SurfaceEvaluators.Create(Get<Surface>(m, id))!;

    private static string Frame13(string axis = "0.,0.,1.", string refd = "1.,0.,0.", string loc = "0.,0.,0.") =>
        $"#10=CARTESIAN_POINT('',({loc}));\r\n#11=DIRECTION('',({axis}));\r\n#12=DIRECTION('',({refd}));\r\n" +
        "#13=AXIS2_PLACEMENT_3D('',#10,#11,#12);\r\n";

    [Fact]
    public void Plane_evaluates_point_and_normal()
    {
        StepModel m = Model(Frame13() + "#20=PLANE('',#13);\r\n");
        ISurfaceEvaluator s = Surface(m, 20);
        AssertVec(new Vec3(2, 3, 0), s.Evaluate(2, 3));
        AssertVec(Vec3.UnitZ, s.Normal(2, 3));
    }

    [Fact]
    public void Cylinder_evaluates_point_and_normal()
    {
        StepModel m = Model(Frame13() + "#20=CYLINDRICAL_SURFACE('',#13,5.);\r\n");
        ISurfaceEvaluator s = Surface(m, 20);

        AssertVec(new Vec3(5, 0, 10), s.Evaluate(0, 10));
        AssertVec(new Vec3(0, 5, 0), s.Evaluate(Pi / 2, 0));
        AssertVec(Vec3.UnitX, s.Normal(0, 0));
        AssertVec(Vec3.UnitY, s.Normal(Pi / 2, 0));
    }

    [Fact]
    public void Sphere_evaluates_point_and_normal()
    {
        StepModel m = Model(Frame13() + "#20=SPHERICAL_SURFACE('',#13,2.);\r\n");
        ISurfaceEvaluator s = Surface(m, 20);

        AssertVec(new Vec3(2, 0, 0), s.Evaluate(0, 0));
        AssertVec(new Vec3(0, 0, 2), s.Evaluate(0, Pi / 2));
        AssertVec(Vec3.UnitX, s.Normal(0, 0));
        // Normal is the outward radial unit vector.
        Assert.Equal(1.0, s.Normal(1.1, 0.7).Length, 9);
    }

    [Fact]
    public void Cone_evaluates_point_and_unit_normal()
    {
        // radius 1 at v=0, 45° half-angle.
        StepModel m = Model(Frame13() + $"#20=CONICAL_SURFACE('',#13,1.,{Pi / 4});\r\n");
        ISurfaceEvaluator s = Surface(m, 20);

        AssertVec(new Vec3(1, 0, 0), s.Evaluate(0, 0));
        AssertVec(new Vec3(2, 0, 1), s.Evaluate(0, 1)); // radius grows by tan(45°)*1 = 1
        Vec3 n = s.Normal(0, 0);
        Assert.Equal(1.0, n.Length, 9);
        AssertVec(new Vec3(System.Math.Sqrt(0.5), 0, -System.Math.Sqrt(0.5)), n);
    }

    [Fact]
    public void Torus_evaluates_point_and_normal()
    {
        StepModel m = Model(Frame13() + "#20=TOROIDAL_SURFACE('',#13,10.,2.);\r\n");
        ISurfaceEvaluator s = Surface(m, 20);

        AssertVec(new Vec3(12, 0, 0), s.Evaluate(0, 0));     // outer equator
        AssertVec(new Vec3(10, 0, 2), s.Evaluate(0, Pi / 2)); // top of tube
        AssertVec(Vec3.UnitX, s.Normal(0, 0));
    }

    // ---- curves ------------------------------------------------------------

    private static ICurveEvaluator Curve(StepModel m, long id) =>
        CurveEvaluators.Create(Get<Curve>(m, id), m)!;

    [Fact]
    public void Line_evaluates_along_direction()
    {
        StepModel m = Model(
            "#10=CARTESIAN_POINT('',(1.,0.,0.));\r\n" +
            "#11=DIRECTION('',(0.,0.,2.));\r\n" +
            "#12=VECTOR('',#11,1.);\r\n" +
            "#20=LINE('',#10,#12);\r\n");
        ICurveEvaluator c = Curve(m, 20);

        AssertVec(new Vec3(1, 0, 0), c.Evaluate(0));
        AssertVec(new Vec3(1, 0, 5), c.Evaluate(5)); // unit direction (0,0,1) * t
    }

    [Fact]
    public void Circle_evaluates_around_frame()
    {
        StepModel m = Model(Frame13() + "#20=CIRCLE('',#13,3.);\r\n");
        ICurveEvaluator c = Curve(m, 20);

        AssertVec(new Vec3(3, 0, 0), c.Evaluate(0));
        AssertVec(new Vec3(0, 3, 0), c.Evaluate(Pi / 2));
        AssertVec(new Vec3(-3, 0, 0), c.Evaluate(Pi));
    }

    [Fact]
    public void Ellipse_evaluates_semi_axes()
    {
        StepModel m = Model(Frame13() + "#20=ELLIPSE('',#13,4.,2.);\r\n");
        ICurveEvaluator c = Curve(m, 20);

        AssertVec(new Vec3(4, 0, 0), c.Evaluate(0));
        AssertVec(new Vec3(0, 2, 0), c.Evaluate(Pi / 2));
    }
}
