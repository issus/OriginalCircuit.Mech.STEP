using OriginalCircuit.Mech.STEP.Geometry;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

public sealed class ValidatorTests
{
    /// <summary>A unit cube built by hand, with hooks to corrupt it.</summary>
    private static Solid Cube(bool dropTop = false, bool flipTop = false, double topZ = 1, bool validate = false)
    {
        var b = new BrepBuilder();
        Vertex[] v = new Vertex[8];
        for (int i = 0; i < 8; i++)
        {
            v[i] = b.AddVertex(new Vec3(i & 1, (i >> 1) & 1, (i >> 2) & 1));
        }

        Edge E(int a, int c) => b.AddLine(v[a], v[c]);
        Edge b01 = E(0, 1), b13 = E(1, 3), b32 = E(3, 2), b20 = E(2, 0);
        Edge t45 = E(4, 5), t57 = E(5, 7), t76 = E(7, 6), t64 = E(6, 4);
        Edge z04 = E(0, 4), z15 = E(1, 5), z37 = E(3, 7), z26 = E(2, 6);

        PlaneGeom P(Vec3 o, Vec3 x, Vec3 y) => new(new Frame(o, x, y, x.Cross(y)));
        b.AddFace(P(Vec3.Zero, Vec3.UnitX, -Vec3.UnitY), true, [(b20, false), (b32, false), (b13, false), (b01, false)]);
        if (!dropTop)
        {
            PlaneGeom top = P(new Vec3(0, 0, topZ), Vec3.UnitX, Vec3.UnitY);
            b.AddFace(top, !flipTop, flipTop
                ? [(t64, false), (t76, false), (t57, false), (t45, false)]
                : [(t45, true), (t57, true), (t76, true), (t64, true)]);
        }

        b.AddFace(P(Vec3.Zero, Vec3.UnitX, Vec3.UnitZ), true, [(b01, true), (z15, true), (t45, false), (z04, false)]);
        b.AddFace(P(new Vec3(1, 0, 0), Vec3.UnitY, Vec3.UnitZ), true, [(b13, true), (z37, true), (t57, false), (z15, false)]);
        b.AddFace(P(new Vec3(1, 1, 0), -Vec3.UnitX, Vec3.UnitZ), true, [(b32, true), (z26, true), (t76, false), (z37, false)]);
        b.AddFace(P(new Vec3(0, 1, 0), -Vec3.UnitY, Vec3.UnitZ), true, [(b20, true), (z04, true), (t64, false), (z26, false)]);
        return b.Build(validate: validate);
    }

    [Fact]
    public void Hand_built_cube_is_valid()
    {
        Solid cube = Cube(validate: true);
        Assert.Equal(1, cube.MassProperties.Volume, 12);
    }

    [Fact]
    public void Missing_face_is_reported_as_open_shell()
    {
        ValidationReport report = Cube(dropTop: true).Validate();
        Assert.False(report.IsValid);
        Assert.True(report.Has(ValidationCheck.EdgeUseCount));
        Assert.Equal(4, report.Issues.Count(i => i.Check == ValidationCheck.EdgeUseCount));
    }

    [Fact]
    public void Reversed_face_loop_is_reported()
    {
        // The top loop runs clockwise while still claiming the +Z normal: its edges are now used
        // in the same direction as by the side faces.
        ValidationReport report = Cube(flipTop: true).Validate();
        Assert.True(report.Has(ValidationCheck.CoedgeSenseOpposite));
    }

    [Fact]
    public void Edges_off_their_face_surface_are_reported()
    {
        ValidationReport report = Cube(topZ: 1.01).Validate();
        Assert.True(report.Has(ValidationCheck.CurveOnSurface));
        Assert.True(report.Has(ValidationCheck.VertexOnSurface));
    }

    [Fact]
    public void Build_throws_with_the_report_attached()
    {
        ValidationException ex = Assert.Throws<ValidationException>(() => Cube(dropTop: true, validate: true));
        Assert.True(ex.Report.Has(ValidationCheck.EdgeUseCount));
        Assert.Contains("EdgeUseCount", ex.Message);
    }

    [Fact]
    public void Inside_out_solid_fails_the_volume_check()
    {
        // Every face reversed (flip sense and loop order) gives a consistent but inward shell.
        Solid cube = Primitives.Box(Vec3.Zero, new Vec3(1, 1, 1));
        var b = new BrepBuilder();
        foreach (Face f in cube.Faces)
        {
            b.AddFace(f.Surface, !f.SameSense, f.OuterLoop.Coedges.Reverse().Select(c => (c.Edge, !c.SameSense)));
        }

        ValidationReport report = b.Build(validate: false).Validate();
        Assert.True(report.Has(ValidationCheck.PositiveVolume) || report.Has(ValidationCheck.LoopOrientation), report.ToString());
        Assert.False(report.IsValid);
    }

    [Fact]
    public void Two_disjoint_boxes_are_not_one_connected_solid()
    {
        Solid a = Primitives.Box(Vec3.Zero, new Vec3(1, 1, 1));
        Solid c = Primitives.Box(new Vec3(3, 0, 0), new Vec3(4, 1, 1));
        var b = new BrepBuilder();
        foreach (Face f in a.Faces.Concat(c.Faces))
        {
            b.AddFace(f.Surface, f.SameSense, f.OuterLoop.Coedges.Select(ce => (ce.Edge, ce.SameSense)));
        }

        ValidationReport report = b.Build(validate: false).Validate();
        Assert.True(report.Has(ValidationCheck.Connectivity));
    }
}
