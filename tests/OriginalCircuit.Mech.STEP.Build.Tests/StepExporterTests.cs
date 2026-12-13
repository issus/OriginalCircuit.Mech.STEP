using OriginalCircuit.Mech.STEP.Assembly;
using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;
using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Tessellation;
using OriginalCircuit.Mech.STEP.Topology;
using Face = OriginalCircuit.Mech.STEP.Modeling.Face;

namespace OriginalCircuit.Mech.STEP.Build.Tests;

public sealed class StepExporterTests
{
    private static readonly Appearance White = new(0.95, 0.95, 0.92, "White EMC");
    private static readonly Appearance Yellow = new(0.95, 0.75, 0.2, "Phosphor");
    private static readonly Appearance Tin = new(0.8, 0.8, 0.82, "Matte tin");

    private static readonly TessellationOptions Fine = new() { ChordTolerance = 1e-4, MaxCurveSegments = 2000 };

    /// <summary>A small LED-like part: white housing with a yellow top, a lens cylinder and a pad.</summary>
    private static Part LedLikePart()
    {
        Solid housing = Primitives.Box(new Vec3(-1.75, -1.4, 0), new Vec3(1.75, 1.4, 0.7), name: "housing")
            .Paint(f => f.Lineage!.Role == FaceRole.EndCap, Yellow);
        Solid lens = Primitives.Cylinder(0.8, 0.1, new Frame(new Vec3(0, 0, 0.7), Vec3.UnitX, Vec3.UnitY, Vec3.UnitZ), name: "lens");
        Solid pad = Primitives.Prism([new(0.5, -0.9), new(1.6, -0.9), new(1.6, 0.9), new(0.5, 0.9)], 0.05,
            new Frame(new Vec3(0, 0, -0.05), Vec3.UnitX, Vec3.UnitY, Vec3.UnitZ), name: "pad");
        return new Part("LED-2835 test")
            .Add("housing", housing, White)
            .Add("lens", lens, Yellow)
            .Add("pad", pad, Tin);
    }

    /// <summary>Writes, re-parses and checks byte-exact re-serialisation; returns the typed model.</summary>
    private static StepModel RoundTrip(StepFile file, out string text)
    {
        text = file.ToText();
        StepFile reparsed = StepFile.Parse(text);
        Assert.Equal(text, reparsed.ToText());
        return new StepModel(reparsed);
    }

    [Fact]
    public void Exported_part_has_a_complete_ap214_product_structure()
    {
        StepModel model = RoundTrip(StepExporter.Export(LedLikePart()), out string text);

        Assert.Contains("FILE_SCHEMA(('AUTOMOTIVE_DESIGN { 1 0 10303 214 1 1 1 1 }'));", text);
        Assert.Contains("APPLICATION_PROTOCOL_DEFINITION('international standard','automotive_design',2000,", text);
        Assert.Contains("(LENGTH_UNIT()NAMED_UNIT(*)SI_UNIT(.MILLI.,.METRE.))", text);
        Assert.Contains("UNCERTAINTY_MEASURE_WITH_UNIT(LENGTH_MEASURE(1.E-06),", text);
        Assert.Single(model.OfType<Product>());
        Assert.Single(model.OfType<ProductDefinition>());
        Assert.Single(model.OfType<AdvancedBrepShapeRepresentation>());
        Assert.Equal(["housing", "lens", "pad"], model.OfType<ManifoldSolidBrep>().Select(b => b.Name));
        Assert.Equal("LED-2835 test", model.OfType<Product>().Single().Name);

        AssemblyModel asm = AssemblyModel.Build(model);
        Assert.Single(asm.Roots);
        Assert.NotNull(asm.ShapeOf(asm.Roots[0].Component));
    }

    [Fact]
    public void Exported_bodies_tessellate_watertight_with_the_kernel_volume_and_bounds()
    {
        Part part = LedLikePart();
        StepModel model = RoundTrip(StepExporter.Export(part), out _);
        var tess = new Tessellator(model, Fine);

        foreach (ManifoldSolidBrep brep in model.OfType<ManifoldSolidBrep>())
        {
            Solid solid = part.Bodies.Single(b => b.Name == brep.Name).Solid;
            TriangleMesh mesh = tess.TessellateShell(brep.Outer!);
            Assert.Equal(0, tess.UnsupportedFaceCount);
            Assert.True(MeshChecks.IsWatertight(mesh), $"{brep.Name} is not watertight");

            double expected = solid.MassProperties.Volume;
            Assert.True(Math.Abs(MeshChecks.Volume(mesh) - expected) <= 1e-3 * expected,
                $"{brep.Name}: mesh volume {MeshChecks.Volume(mesh)} vs exact {expected}");

            Box3 meshBounds = MeshChecks.Bounds(mesh);
            Assert.True(solid.Bounds.Contains(meshBounds, 1e-9), $"{brep.Name}: mesh escapes exact bounds");
            Assert.True(meshBounds.Inflate(1e-3).Contains(solid.Bounds), $"{brep.Name}: exact bounds larger than mesh");
        }
    }

    [Fact]
    public void Body_and_face_colours_are_written_once_per_appearance()
    {
        StepModel model = RoundTrip(StepExporter.Export(LedLikePart()), out _);
        var colours = new ColorResolver(model);

        Rgba Expect(Appearance a) => new(a.Red, a.Green, a.Blue);
        Dictionary<string, ManifoldSolidBrep> breps = model.OfType<ManifoldSolidBrep>().ToDictionary(b => b.Name ?? string.Empty);
        Assert.Equal(Expect(White), colours.ColorFor(breps["housing"].Id));
        Assert.Equal(Expect(Yellow), colours.ColorFor(breps["lens"].Id));
        Assert.Equal(Expect(Tin), colours.ColorFor(breps["pad"].Id));

        // Only the housing's top face differs from its body colour.
        AdvancedFace[] faces = [.. model.OfType<AdvancedFace>()];
        Assert.Single(faces, f => colours.ColorFor(f.Id) is not null);
        Assert.Equal(Expect(Yellow), faces.Select(f => colours.ColorFor(f.Id)).Single(c => c is not null));

        // Yellow is used twice but written once.
        Assert.Equal(3, model.OfType<ColourRgb>().Count());
        Assert.Single(model.OfType<MechanicalDesignGeometricPresentationRepresentation>());
    }

    [Fact]
    public void A_transparent_appearance_is_written_beside_its_colour_and_read_back_as_alpha()
    {
        Appearance tint = new Appearance(0.9, 0.1, 0.1, "red lens") { Transparency = 0.6 };
        Part part = new Part("lens")
            .Add("lens", Primitives.Box(new Vec3(-1, -1, 0), new Vec3(1, 1, 0.5), name: "lens"), tint)
            .Add("base", Primitives.Box(new Vec3(-1, -1, -0.5), new Vec3(1, 1, 0), name: "base"), Tin);
        StepModel model = RoundTrip(StepExporter.Export(part), out string text);

        Assert.Contains("SURFACE_STYLE_TRANSPARENT(0.6)", text);
        Assert.Single(model.OfType<SurfaceStyleRenderingWithProperties>());
        Assert.Equal(2, model.OfType<ColourRgb>().Count());   // the rendering shares the fill's colour
        var colours = new ColorResolver(model);
        Dictionary<string, ManifoldSolidBrep> breps = model.OfType<ManifoldSolidBrep>().ToDictionary(b => b.Name ?? string.Empty);
        Assert.Equal(new Rgba(0.9, 0.1, 0.1, 0.4), colours.ColorFor(breps["lens"].Id));
        Assert.Equal(new Rgba(Tin.Red, Tin.Green, Tin.Blue), colours.ColorFor(breps["base"].Id));

        // Opaque appearances write no rendering style; out-of-range values are refused.
        Assert.DoesNotContain("SURFACE_STYLE_RENDERING", StepExporter.Export(LedLikePart()).ToText());
        Assert.NotEqual(tint, tint with { Transparency = 0 });
        Assert.Throws<ArgumentOutOfRangeException>(() => Tin with { Transparency = 1.5 });
    }

    [Fact]
    public void An_exported_part_splits_into_opaque_and_translucent_files_by_transparency()
    {
        Appearance clear = new Appearance(0.9, 0.1, 0.1, "clear red lens") { Transparency = 0.45 };
        Appearance diffused = new Appearance(0.3, 0.9, 0.3, "diffused green lens") { Transparency = 0.15 };
        Part part = new Part("LED")
            .Add("housing", Primitives.Box(new Vec3(-2, -1, 0), new Vec3(2, 1, 0.5), name: "housing"), White)
            .Add("lens1", Primitives.Box(new Vec3(-1.5, -0.5, 0.5), new Vec3(-0.5, 0.5, 0.9), name: "lens1"), clear)
            .Add("lens2", Primitives.Box(new Vec3(-0.5, -0.5, 0.5), new Vec3(0.5, 0.5, 0.9), name: "lens2"), diffused)
            .Add("lens3", Primitives.Box(new Vec3(0.5, -0.5, 0.5), new Vec3(1.5, 0.5, 1.2), name: "lens3"), clear);
        TranslucencySplit split = StepTranslucency.Split(StepExporter.Export(part));
        Assert.Null(split.Note);

        static string[] Bodies(StepFile f) => [.. new StepModel(StepFile.Parse(f.ToText())).OfType<ManifoldSolidBrep>().Select(b => b.Name ?? "").Order()];
        Assert.Equal(["housing"], Bodies(split.Opaque!));
        Assert.Equal([0.15, 0.45], split.Translucent.Select(t => t.Transparency));
        Assert.Equal(["lens2"], Bodies(split.Translucent[0].File));
        Assert.Equal(["lens1", "lens3"], Bodies(split.Translucent[1].File));

        // Each keeps its colour, and its bounds are those of its solids.
        Box3 b = split.Translucent[1].Bounds;
        Assert.Equal(0, b.Min.DistanceTo(new Vec3(-1.5, -0.5, 0.5)), 9);
        Assert.Equal(0, b.Max.DistanceTo(new Vec3(1.5, 0.5, 1.2)), 9);
        StepModel lenses = new(StepFile.Parse(split.Translucent[1].File.ToText()));
        Assert.Equal(new Rgba(0.9, 0.1, 0.1, 0.55), new ColorResolver(lenses).ColorFor(lenses.OfType<ManifoldSolidBrep>().First().Id));
        Assert.Single(lenses.OfType<ColourRgb>());   // the other colours went with their solids
    }

    [Fact]
    public void Face_colours_can_be_omitted()
    {
        StepModel model = RoundTrip(StepExporter.Export(LedLikePart(), new StepExportOptions { WriteFaceColors = false }), out _);
        var colours = new ColorResolver(model);
        Assert.All(model.OfType<AdvancedFace>(), f => Assert.Null(colours.ColorFor(f.Id)));
    }

    [Fact]
    public void Export_is_deterministic()
    {
        string a = StepExporter.Export(LedLikePart()).ToText();
        string b = StepExporter.Export(LedLikePart()).ToText();
        Assert.Equal(a, b);
        Assert.Contains("'1970-01-01T00:00:00'", a);

        string stamped = StepExporter.Export(LedLikePart(), new StepExportOptions { Timestamp = new DateTimeOffset(2026, 12, 4, 10, 30, 0, TimeSpan.Zero) }).ToText();
        Assert.Contains("'2026-12-04T10:30:00'", stamped);
    }

    [Fact]
    public void Assembly_layout_places_each_body_as_a_component()
    {
        Part part = LedLikePart();
        StepModel model = RoundTrip(StepExporter.Export(part, new StepExportOptions { Layout = BodyLayout.AssemblyPerBody }), out _);

        Assert.Equal(4, model.OfType<Product>().Count());
        Assert.Equal(3, model.OfType<NextAssemblyUsageOccurrence>().Count());

        AssemblyModel asm = AssemblyModel.Build(model);
        AssemblyOccurrence root = Assert.Single(asm.Roots);
        Assert.Equal(3, root.Children.Count);
        Assert.All(root.Children, c => Assert.Equal(Matrix4.Identity, c.WorldTransform));

        SceneNode scene = new Tessellator(model, Fine).TessellateScene();
        Assert.Equal(3, scene.Children.Count(n => n.Mesh is not null));
        Assert.All(scene.Children.Where(n => n.Mesh is not null), n => Assert.True(MeshChecks.IsWatertight(n.Mesh!)));
    }

    [Fact]
    public void Invalid_bodies_are_refused_unless_validation_is_off()
    {
        // An open box: five faces of a valid one.
        Solid box = Primitives.Box(Vec3.Zero, new Vec3(1, 1, 1));
        var b = new BrepBuilder();
        foreach (Face f in box.Faces.Skip(1))
        {
            b.AddFace(f.Surface, f.SameSense, f.OuterLoop.Coedges.Select(c => (c.Edge, c.SameSense)));
        }

        Part part = new Part("broken").Add("lid-less", b.Build(validate: false));
        ValidationException ex = Assert.Throws<ValidationException>(() => StepExporter.Export(part));
        Assert.Contains("broken/lid-less", ex.Message);

        StepFile written = StepExporter.Export(part, new StepExportOptions { ValidateBeforeWrite = false });
        Assert.Contains("MANIFOLD_SOLID_BREP('lid-less'", written.ToText());
    }

    [Fact]
    public void Names_are_encoded_as_valid_part21_strings()
    {
        Part part = new Part("Bob's µLED \\ v2").Add("body", Primitives.Box(Vec3.Zero, new Vec3(1, 1, 1)));
        StepModel model = RoundTrip(StepExporter.Export(part, new StepExportOptions { Author = "O'Neil" }), out string text);

        Assert.Contains("FILE_NAME('Bob''s \\X2\\00B5\\X0\\LED \\\\ v2'", text);
        Assert.Contains("('O''Neil')", text);
        Assert.Equal("Bob's \\X2\\00B5\\X0\\LED \\\\ v2", model.OfType<Product>().Single().Name);
        Assert.All(text, c => Assert.InRange(c, '\0', '~'));
    }

    [Fact]
    public void Ap242_can_be_selected()
    {
        string text = StepExporter.Export(LedLikePart(), new StepExportOptions { Schema = StepSchemaId.Ap242 }).ToText();
        Assert.Contains("AP242_MANAGED_MODEL_BASED_3D_ENGINEERING_MIM_LF", text);
        Assert.Contains("'ap242_managed_model_based_3d_engineering',2014,", text);
    }

    [Fact]
    public void Empty_parts_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => StepExporter.Export(new Part("nothing")));
    }

    [Fact]
    public void Sphere_and_torus_faces_round_trip_through_the_reader()
    {
        Frame tilted = Placements.BuildFrame(new Vec3(1, 2, 3), new Vec3(1, 1, 2), new Vec3(1, 0, 0));
        Part part = new Part("curved")
            .Add("octant", Modeling.Tests.TestSolids.BallOctant(1.5, tilted))
            .Add("ring", Modeling.Tests.TestSolids.TorusQuarter(2, 0.4, tilted));
        StepModel model = RoundTrip(StepExporter.Export(part), out _);
        var tess = new Tessellator(model, Fine);

        foreach (ManifoldSolidBrep brep in model.OfType<ManifoldSolidBrep>())
        {
            Solid solid = part.Bodies.Single(b => b.Name == brep.Name).Solid;
            TriangleMesh mesh = tess.TessellateShell(brep.Outer!);
            Assert.Equal(0, tess.UnsupportedFaceCount);
            Assert.True(MeshChecks.IsWatertight(mesh), $"{brep.Name} is not watertight");
            double expected = solid.MassProperties.Volume;
            Assert.True(Math.Abs(MeshChecks.Volume(mesh) - expected) <= 2e-3 * expected,
                $"{brep.Name}: mesh volume {MeshChecks.Volume(mesh)} vs exact {expected}");
            Assert.True(solid.Bounds.Contains(MeshChecks.Bounds(mesh), 1e-9));
        }
    }

    [Fact]
    public void Drafted_extrusions_with_conic_corner_edges_round_trip_through_the_reader()
    {
        Profile d = Profile.Begin(new Vec2(0, -1)).ArcTo(new Vec2(0, 1), Vec2.Zero).Close();
        Profile notched = Profile.Rect(3, 2).Subtract(Profile.Circle(0.5, new Vec2(1.5, 0)));
        Profile lens = Profile.Circle(1, new Vec2(-0.5, 0)).Intersect(Profile.Circle(1, new Vec2(0.5, 0)));
        Part part = new Part("drafted")
            .Add("d", Feature.Extrude(d, Workplane.XY, 0.8, new ExtrudeOptions(Draft: Angle.Deg(6))))
            .Add("notched", Feature.Extrude(notched, Workplane.XY.Offset(2), 1, new ExtrudeOptions(Draft: Angle.Deg(5), NeutralOffset: 0.4)))
            .Add("lens", Feature.Extrude(lens, Workplane.XZ, 0.5, new ExtrudeOptions(Draft: Angle.Deg(5))))
            .Add("housing", Feature.Extrude(Profile.RoundedRect(3.5, 2.8, 0.4), Workplane.XY.Offset(-2), 0.7,
                new ExtrudeOptions(Draft: Angle.Deg(5), EndEdges: EdgeTreatment.Fillet(0.1))));
        Assert.Contains(part.Bodies, b => b.Solid.Edges.Any(e => e.Curve is ParabolaGeom));
        Assert.Contains(part.Bodies, b => b.Solid.Edges.Any(e => e.Curve is HyperbolaGeom));

        StepModel model = RoundTrip(StepExporter.Export(part), out string text);
        Assert.Contains("PARABOLA(", text, StringComparison.Ordinal);
        Assert.Contains("HYPERBOLA(", text, StringComparison.Ordinal);
        var tess = new Tessellator(model, Fine);

        foreach (ManifoldSolidBrep brep in model.OfType<ManifoldSolidBrep>())
        {
            Solid solid = part.Bodies.Single(b => b.Name == brep.Name).Solid;
            TriangleMesh mesh = tess.TessellateShell(brep.Outer!);
            Assert.Equal(0, tess.UnsupportedFaceCount);
            Assert.True(MeshChecks.IsWatertight(mesh), $"{brep.Name} is not watertight");
            double expected = solid.MassProperties.Volume;
            Assert.True(Math.Abs(MeshChecks.Volume(mesh) - expected) <= 2e-3 * expected,
                $"{brep.Name}: mesh volume {MeshChecks.Volume(mesh)} vs exact {expected}");
            Assert.True(solid.Bounds.Contains(MeshChecks.Bounds(mesh), 1e-9));
        }
    }

    [Fact]
    public void Revolved_solids_with_poles_round_trip_through_the_reader()
    {
        // Kept small: the reader's fine tessellation of sphere and torus faces grows with area.
        Profile half = Profile.Begin(new Vec2(0, -0.4)).ArcTo(new Vec2(0, 0.4), Vec2.Zero).Close();
        double r = 0.25, c = 0.2;
        Profile ball = Profile.Begin(new Vec2(0, 0)).LineTo(new Vec2(Math.Sqrt((r * r) - (c * c)), 0))
            .ArcTo(new Vec2(Math.Sqrt((r * r) - (0.2 * 0.2)), 0.4), new Vec2(0, c)).LineTo(new Vec2(0, 0.4)).Close();
        Part part = new Part("revolved")
            .Add("sphere", Feature.Revolve(half, Workplane.XY, Vec2.Zero, Vec2.UnitY))
            .Add("ball", Feature.Revolve(ball, Workplane.XZ.Offset(-3), Vec2.Zero, Vec2.UnitY))
            .Add("cone", Feature.Revolve(Profile.Polygon([new(0, 0), new(1, 0), new(0, 2)]), Workplane.XY.Offset(3), Vec2.Zero, Vec2.UnitY))
            .Add("torus", Feature.Revolve(Profile.Circle(0.15, new Vec2(0.5, 0)), Workplane.YZ.Offset(6), Vec2.Zero, Vec2.UnitY))
            .Add("wedge", Feature.Revolve(half, Workplane.XY.Offset(9), Vec2.Zero, Vec2.UnitY, Angle.Deg(200)));

        StepModel model = RoundTrip(StepExporter.Export(part), out _);
        var tess = new Tessellator(model, Fine);
        foreach (ManifoldSolidBrep brep in model.OfType<ManifoldSolidBrep>())
        {
            Solid solid = part.Bodies.Single(b => b.Name == brep.Name).Solid;
            TriangleMesh mesh = tess.TessellateShell(brep.Outer!);
            Assert.Equal(0, tess.UnsupportedFaceCount);
            Assert.True(MeshChecks.IsWatertight(mesh), $"{brep.Name} is not watertight");
            double expected = solid.MassProperties.Volume;
            Assert.True(Math.Abs(MeshChecks.Volume(mesh) - expected) <= 2e-3 * expected,
                $"{brep.Name}: mesh volume {MeshChecks.Volume(mesh)} vs exact {expected}");
            Assert.True(solid.Bounds.Contains(MeshChecks.Bounds(mesh), 1e-9), $"{brep.Name}: mesh outside bounds");
        }
    }

    [Fact]
    public void Swept_and_rounded_solids_round_trip_through_the_reader()
    {
        PlanarPath lead = PlanarPath.Begin(Workplane.XZ, new Vec2(0, 0.35), Vec2.UnitX)
            .Line(0.15).Arc(0.175, Angle.Deg(-70)).Line(0.12).Arc(0.175, Angle.Deg(70)).Line(0.3);
        PlanarPath wire = PlanarPath.Begin(Workplane.XY.Offset(2), Vec2.Zero, Vec2.UnitX).Line(0.5).Arc(0.3, Angle.Deg(120)).Line(0.5);
        Part part = new Part("swept")
            .Add("lead", Feature.Sweep(Profile.Rect(0.15, 0.4), lead))
            .Add("wire", Feature.Sweep(Profile.Circle(0.08), wire))
            .Add("chip", Feature.RoundedBox(new Vec3(1.6, 0.8, 0.45), 0.08, new Vec3(0, 0, -2)));

        StepModel model = RoundTrip(StepExporter.Export(part), out _);
        var tess = new Tessellator(model, Fine);
        foreach (ManifoldSolidBrep brep in model.OfType<ManifoldSolidBrep>())
        {
            Solid solid = part.Bodies.Single(b => b.Name == brep.Name).Solid;
            TriangleMesh mesh = tess.TessellateShell(brep.Outer!);
            Assert.Equal(0, tess.UnsupportedFaceCount);
            Assert.True(MeshChecks.IsWatertight(mesh), $"{brep.Name} is not watertight");
            double expected = solid.MassProperties.Volume;
            Assert.True(Math.Abs(MeshChecks.Volume(mesh) - expected) <= 2e-3 * expected,
                $"{brep.Name}: mesh volume {MeshChecks.Volume(mesh)} vs exact {expected}");
            Assert.True(solid.Bounds.Contains(MeshChecks.Bounds(mesh), 1e-9), $"{brep.Name}: mesh outside bounds");
        }
    }

    [Fact]
    public void Mirrored_and_patterned_solids_round_trip_through_the_reader()
    {
        // Mirror images flip every loop and put the conic and torus frames through a reflection;
        // a circular pattern rotates them.
        Solid drafted = Feature.Extrude(Profile.Begin(new Vec2(0, -1)).ArcTo(new Vec2(0, 1), Vec2.Zero).Close(), Workplane.XY, 0.8,
            new ExtrudeOptions(Draft: Angle.Deg(6)));
        Solid filleted = Feature.Extrude(Profile.RoundedRect(2, 1.4, 0.3), Workplane.XY, 0.8,
            new ExtrudeOptions(Draft: Angle.Deg(4), EndEdges: EdgeTreatment.Fillet(0.1)));
        Solid lead = Feature.Sweep(Profile.Rect(0.15, 0.4), PlanarPath.Begin(Workplane.XZ, new Vec2(0, 0.35), Vec2.UnitX)
            .Line(0.15).Arc(0.175, Angle.Deg(-70)).Line(0.12).Arc(0.175, Angle.Deg(70)).Line(0.3));
        IReadOnlyList<Solid> ring = Pattern.Circular(lead, new Vec3(-1, 0, 0), new Vec3(0.2, 0.1, 1), 3);
        Part part = new Part("mirrored")
            .Add("drafted", drafted.Mirrored(new Vec3(3, 0, 0), new Vec3(1, 0.3, -0.2)))
            .Add("filleted", filleted.Mirrored(new Vec3(0, -3, 0), new Vec3(0.1, 1, 0.4)))
            .Add("lead0", ring[0].Mirrored(Vec3.Zero, Vec3.UnitY))
            .Add("lead1", ring[1])
            .Add("lead2", ring[2].Mirrored(new Vec3(0, 0, 5), Vec3.UnitZ));

        StepModel model = RoundTrip(StepExporter.Export(part), out _);
        var tess = new Tessellator(model, Fine);
        foreach (ManifoldSolidBrep brep in model.OfType<ManifoldSolidBrep>())
        {
            Solid solid = part.Bodies.Single(b => b.Name == brep.Name).Solid;
            TriangleMesh mesh = tess.TessellateShell(brep.Outer!);
            Assert.Equal(0, tess.UnsupportedFaceCount);
            Assert.True(MeshChecks.IsWatertight(mesh), $"{brep.Name} is not watertight");
            double expected = solid.MassProperties.Volume;
            Assert.True(Math.Abs(MeshChecks.Volume(mesh) - expected) <= 2e-3 * expected,
                $"{brep.Name}: mesh volume {MeshChecks.Volume(mesh)} vs exact {expected}");
            Assert.True(solid.Bounds.Contains(MeshChecks.Bounds(mesh), 1e-9), $"{brep.Name}: mesh outside bounds");
        }
    }
}
