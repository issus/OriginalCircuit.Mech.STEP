using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;
using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Tessellation;
using OriginalCircuit.Mech.STEP.Topology;
using Face = OriginalCircuit.Mech.STEP.Modeling.Face;

namespace OriginalCircuit.Mech.STEP.Build.Tests;

/// <summary>
/// Whole component bodies built from constructive features alone (no booleans): each is valid,
/// exports, reads back, meshes watertight with the exact volume, and hits its package's major
/// dimensions exactly. Coordinates follow the component convention: origin at the body centre,
/// Z = 0 on the seating plane, +Z up, IPC-7351 zero orientation, millimetres.
/// </summary>
public sealed class ComponentBodyTests
{
    internal static readonly Appearance Epoxy = Appearance.FromHex("#1C1C1C", "black epoxy");
    internal static readonly Appearance Tin = Appearance.FromHex("#C8CACC", "matte tin");
    private static readonly TessellationOptions Mesh = new() { ChordTolerance = 2e-4, MaxCurveSegments = 2000 };

    /// <summary>
    /// The centreline of a gull-wing lead in the plane y = <paramref name="y"/>: it leaves the
    /// body at (<paramref name="x0"/>, <paramref name="zExit"/>) heading +X, runs a short
    /// shoulder, bends down by <paramref name="bend"/>, runs straight, bends back level and ends
    /// in a foot whose tip is at x = <paramref name="xTip"/> and whose underside is on Z = 0.
    /// </summary>
    internal static PlanarPath GullWing(double y, double x0, double zExit, double xTip, double thickness, double bendRadius, Angle bend, double shoulder)
    {
        double t = bend.Radians;
        double drop = zExit - (thickness / 2);
        double slope = (drop - (2 * bendRadius * (1 - Math.Cos(t)))) / Math.Sin(t);
        double run = (2 * bendRadius * Math.Sin(t)) + (slope * Math.Cos(t));
        double foot = xTip - x0 - shoulder - run;
        Assert.True(slope > 0 && foot > 0, "lead does not fit");
        return PlanarPath.Begin(Workplane.XZ.Translated(new Vec3(0, y, 0)), new Vec2(x0, zExit), Vec2.UnitX)
            .Line(shoulder).Arc(bendRadius, -bend).Line(slope).Arc(bendRadius, bend).Line(foot);
    }

    /// <summary>
    /// SOIC-8 (JEDEC MS-012): a 3.90 × 4.90 moulded body with 5° draft both ways from the parting
    /// line, rounded corners and a filleted top edge, and eight gull-wing leads at 1.27 pitch
    /// spanning 6.00. Pin 1 is top left; pins run down the left side and up the right.
    /// </summary>
    internal static Part Soic8()
    {
        const double standoff = 0.10, top = 1.55, exit = 0.70;
        Solid body = Feature.Extrude(Profile.RoundedRect(3.90, 4.90, 0.30), Workplane.XY.Offset(standoff), top - standoff,
            new ExtrudeOptions(Draft: Angle.Deg(5), NeutralOffset: exit - standoff, EndEdges: EdgeTreatment.Fillet(0.10), Name: "body"));

        // One lead on the right at y = 0, started a little inside the drafted wall.
        Solid lead = Feature.Sweep(Profile.Rect(0.20, 0.41),
            GullWing(0, 1.90, exit, 3.00, 0.20, 0.20, Angle.Deg(80), 0.25), "lead");
        IReadOnlyList<Solid> column = Pattern.Linear(lead.Translated(new Vec3(0, 1.905, 0)), new Vec3(0, -1.27, 0), 4);

        var part = new Part("SOIC-8").Add("body", body, Epoxy);
        for (int i = 0; i < 4; i++)
        {
            part = part.Add($"pin{i + 1}", column[i].Mirrored(Vec3.Zero, Vec3.UnitX), Tin);
        }

        for (int i = 0; i < 4; i++)
        {
            part = part.Add($"pin{8 - i}", column[i], Tin);
        }

        return part;
    }

    /// <summary>
    /// An axial 0.25 W resistor (1 kΩ 5 %: brown, black, red, gold) lying on the board, 6.3 long
    /// and 2.5 across at its end caps, with 0.6 leads bent down at 10.16 pitch. The bands are
    /// named segments of the revolved profile, painted by lineage.
    /// </summary>
    internal static Part AxialResistor()
    {
        // Meridian (x along the body, height above the axis), counter-clockwise: up the right
        // end, left along the cap, the waist (split into bands) and the other cap, down the left
        // end, and back along the axis.
        Profile meridian = Profile.Begin(new Vec2(3.15, 0))
            .LineTo(new Vec2(3.15, 0.95), "end")
            .ArcTo(new Vec2(2.85, 1.25), new Vec2(2.85, 0.95), name: "cap")
            .LineTo(new Vec2(2.20, 1.25), "cap")
            .LineTo(new Vec2(2.00, 1.15), "shoulder")
            .LineTo(new Vec2(1.40, 1.15), "body")
            .LineTo(new Vec2(1.00, 1.15), "band4")
            .LineTo(new Vec2(0.10, 1.15), "body")
            .LineTo(new Vec2(-0.30, 1.15), "band3")
            .LineTo(new Vec2(-0.60, 1.15), "body")
            .LineTo(new Vec2(-1.00, 1.15), "band2")
            .LineTo(new Vec2(-1.30, 1.15), "body")
            .LineTo(new Vec2(-1.70, 1.15), "band1")
            .LineTo(new Vec2(-2.00, 1.15), "body")
            .LineTo(new Vec2(-2.20, 1.25), "shoulder")
            .LineTo(new Vec2(-2.85, 1.25), "cap")
            .ArcTo(new Vec2(-3.15, 0.95), new Vec2(-2.85, 0.95), name: "cap")
            .LineTo(new Vec2(-3.15, 0), "end")
            .Close("axis");

        (string Band, string Hex, string Name)[] bands =
            [("band1", "#7A4A1E", "brown"), ("band2", "#141414", "black"), ("band3", "#C62828", "red"), ("band4", "#C9A13B", "gold")];
        Solid body = Feature.Revolve(meridian, Workplane.XZ.Translated(new Vec3(0, 0, 1.25)), Vec2.Zero, Vec2.UnitX, name: "body");
        foreach ((string band, string hex, string name) in bands)
        {
            body = body.Paint(f => f.Lineage?.Segment == band, Appearance.FromHex(hex, name));
        }

        // Right lead: out of the end cap, a 90° bend down on the 10.16 pitch, through the board.
        Solid lead = Feature.Sweep(Profile.Circle(0.30),
            PlanarPath.Begin(Workplane.XZ, new Vec2(3.15, 1.25), Vec2.UnitX).Line(1.13).Arc(0.80, Angle.Deg(-90)).Line(3.95), "lead");

        return new Part("R-axial-0207")
            .Add("body", body, Appearance.FromHex("#D8C49A", "film body"))
            .Add("lead1", lead.Mirrored(Vec3.Zero, Vec3.UnitX), Tin)
            .Add("lead2", lead, Tin);
    }

    /// <summary>
    /// A 7 × 7 BGA with an 8 × 8 array of 0.45 balls at 0.8 pitch: substrate, drafted mould cap
    /// with a filleted top edge, and balls truncated where they meet the substrate (standoff 0.35).
    /// Ball A1 is top left.
    /// </summary>
    internal static Part Bga64()
    {
        const double ballRadius = 0.225, standoff = 0.35, substrateTop = 0.71, height = 1.20;
        double padRadius = Math.Sqrt((ballRadius * ballRadius) - ((standoff - ballRadius) * (standoff - ballRadius)));
        Profile ballMeridian = Profile.Begin(Vec2.Zero)
            .ArcTo(new Vec2(padRadius, standoff), new Vec2(0, ballRadius), name: "ball")
            .LineTo(new Vec2(0, standoff), "pad")
            .Close("axis");
        Solid ball = Feature.Revolve(ballMeridian, Workplane.XZ, Vec2.Zero, Vec2.UnitY, name: "ball");

        Solid substrate = Primitives.Box(new Vec3(-3.5, -3.5, standoff), new Vec3(3.5, 3.5, substrateTop), name: "substrate");
        Solid cap = Feature.Extrude(Profile.Rect(6.6, 6.6), Workplane.XY.Offset(substrateTop), height - substrateTop,
            new ExtrudeOptions(Draft: Angle.Deg(5), EndEdges: EdgeTreatment.Fillet(0.1), Name: "cap"));

        var part = new Part("BGA-64")
            .Add("substrate", substrate, Appearance.FromHex("#3E5B3A", "BT substrate"))
            .Add("cap", cap, Epoxy);
        IReadOnlyList<Solid> balls = Pattern.Grid(ball.Translated(new Vec3(-2.8, 2.8, 0)), new Vec3(0.8, 0, 0), 8, new Vec3(0, -0.8, 0), 8);
        for (int i = 0; i < balls.Count; i++)
        {
            part = part.Add($"{(char)('A' + (i / 8))}{(i % 8) + 1}", balls[i], Tin);
        }

        return part;
    }

    private const double LedHeight = 0.70, LedBaseTop = 0.20, LedCupDepth = 0.40, LedTopRound = 0.10;
    private static readonly Profile LedCup = Profile.ChamferedRect(2.85, 2.33, 0.46);
    private static readonly ExtrudeOptions LedCupOptions = new(Draft: Angle.Deg(20), Name: "cup");

    /// <summary>
    /// A 2835 mid-power LED: 3.50 × 2.80 × 0.70. A moulded base band carries a narrower housing
    /// with 3° draft; a chamfered-octagon reflector cup (2.85 × 2.33 at the top, 20° walls) is
    /// filled flush with phosphor; the housing's top edges are rounded (r 0.10, mitred at the
    /// corners); a stepped corner at +X −Y marks the cathode; the lead frame
    /// (cathode 2.02 wide at +X, anode 0.96 at −X, 1.90 deep) sits flush in pockets in the
    /// housing's underside and shows at its ends, and side notches open down onto the leads.
    /// Major dimensions follow the datasheet drawing; cup depth, draft, base height, top round
    /// and notch sizes are inferred.
    /// </summary>
    internal static Part Led2835()
    {
        Solid housing = LedHousingEnvelope();

        // The cup, and the phosphor that fills it: the same drafted tool, so they meet exactly.
        housing = housing.Cut(LedCup, Workplane.XY.Offset(LedHeight), LedCupDepth, LedCupOptions);
        Solid phosphor = Feature.Extrude(LedCup, Workplane.XY.Offset(LedHeight - LedCupDepth), LedCupDepth,
            LedCupOptions with { NeutralOffset = LedCupDepth, Name = "phosphor" });

        // Cathode marker: a triangle overhanging the corner takes 0.5 off each top edge, 0.2 deep.
        housing = housing.Cut(Profile.Polygon([new(0.90, -1.60), new(1.90, -1.60), new(1.90, -0.60)]),
            Workplane.XY.Offset(LedHeight), 0.20, new ExtrudeOptions(Name: "marker"));

        Solid cathode = Primitives.Box(new Vec3(-0.27, -0.95, 0), new Vec3(1.75, 0.95, LedBaseTop), name: "cathode");
        Solid anode = Primitives.Box(new Vec3(-1.75, -0.95, 0), new Vec3(-0.79, 0.95, LedBaseTop), name: "anode");
        housing = housing.Subtract(cathode).Subtract(anode);

        foreach (double x in (double[])[-1.65, 1.65])
        {
            foreach (double y in (double[])[-0.50, 0.50])
            {
                housing = housing.Cut(Profile.Rect(0.16, 0.30, new Vec2(x, y)), Workplane.XY.Offset(LedHeight),
                    LedHeight - LedBaseTop, new ExtrudeOptions(Name: "notch"));
            }
        }

        return new Part("LED-2835")
            .Add("housing", housing, Appearance.FromHex("#F4F4F0", "housing white"))
            .Add("phosphor", phosphor, Appearance.FromHex("#F2C14E", "phosphor"))
            .Add("anode", anode, Silver)
            .Add("cathode", cathode, Silver);
    }

    private static readonly Appearance Silver = Appearance.FromHex("#D9DBDE", "silver plating");

    /// <summary>The LED housing before its cuts: the base band, the drafted housing, and its rounded top edges.</summary>
    private static Solid LedHousingEnvelope() =>
        Feature.Extrude(Profile.Rect(3.50, 2.80), Workplane.XY, LedBaseTop, new ExtrudeOptions(Name: "base"))
            .Boss(Profile.Rect(3.30, 2.80), Workplane.XY.Offset(LedBaseTop), LedHeight - LedBaseTop,
                new ExtrudeOptions(Draft: Angle.Deg(3), Name: "housing"))
            .Fillet(Edges.Between(Faces.Of("housing").Role(FaceRole.EndCap), Faces.Of("housing").Role(FaceRole.Side)).Exactly(4),
                LedTopRound, "top round");

    internal static Box3 Bounds(Part part) =>
        part.Bodies.Aggregate(Box3.Empty, (box, b) => box.Union(b.Solid.Bounds));

    internal static void AssertBounds(Part part, Vec3 min, Vec3 max)
    {
        Box3 box = Bounds(part);
        Assert.True(box.Min.ApproximatelyEquals(min, 1e-9) && box.Max.ApproximatelyEquals(max, 1e-9), $"{part.Name} bounds {box}");
    }

    /// <summary>Every body validates, exports, reads back and meshes watertight with its exact volume.</summary>
    internal static StepModel AssertExportsCleanly(Part part)
    {
        foreach (PartBody body in part.Bodies)
        {
            ValidationReport report = body.Solid.Validate();
            Assert.True(report.IsValid, $"{body.Name}: {report}");
        }

        string text = StepExporter.Export(part).ToText();
        StepFile reparsed = StepFile.Parse(text);
        Assert.Equal(text, reparsed.ToText());
        var model = new StepModel(reparsed);

        var tess = new Tessellator(model, Mesh);
        ManifoldSolidBrep[] breps = [.. model.OfType<ManifoldSolidBrep>()];
        Assert.Equal(part.Bodies.Count, breps.Length);
        foreach (ManifoldSolidBrep brep in breps)
        {
            Solid solid = part.Bodies.Single(b => b.Name == brep.Name).Solid;
            TriangleMesh mesh = tess.TessellateShell(brep.Outer!);
            Assert.Equal(0, tess.UnsupportedFaceCount);
            Assert.True(MeshChecks.IsWatertight(mesh), $"{brep.Name} is not watertight");
            // Every mesh point lies within the chord tolerance of the surface, so the volume can
            // differ by at most area × tolerance.
            MassProperties exact = solid.MassProperties;
            Assert.True(Math.Abs(MeshChecks.Volume(mesh) - exact.Volume) <= exact.SurfaceArea * Mesh.ChordTolerance,
                $"{brep.Name}: mesh volume {MeshChecks.Volume(mesh)} vs exact {exact.Volume}");
        }

        return model;
    }

    [Fact]
    public void Soic8_has_a_drafted_filleted_body_and_gull_wing_leads()
    {
        Part soic = Soic8();
        Assert.Equal(9, soic.Bodies.Count);

        // Overall span 6.00 (lead tips), body length 4.90 at the parting line, 1.55 tall, feet on Z = 0.
        AssertBounds(soic, new Vec3(-3.0, -2.45, 0), new Vec3(3.0, 2.45, 1.55));
        Box3 pin1 = soic.Bodies.Single(b => b.Name == "pin1").Solid.Bounds;
        Assert.True(pin1.Center.X < 0 && pin1.Center.Y > 1.8, $"pin 1 at {pin1.Center}");
        Assert.Equal(0.41, pin1.Size.Y, 1e-9);

        // The top face is the end cap; draft and fillet leave it smaller than the parting outline.
        Solid body = soic.Bodies[0].Solid;
        Assert.Contains(body.Faces, f => f.Lineage?.Role == FaceRole.EndCap);
        Assert.Contains(body.Faces, f => f.Lineage?.Role == FaceRole.Fillet);

        AssertExportsCleanly(soic);
    }

    [Fact]
    public void Axial_resistor_has_painted_colour_bands_and_bent_leads()
    {
        Part resistor = AxialResistor();
        Solid body = resistor.Bodies[0].Solid;

        // Each band is a strip of faces with its own colour; the rest of the body is undecorated.
        foreach (string band in new[] { "band1", "band2", "band3", "band4" })
        {
            Face[] faces = [.. body.Faces.Where(f => f.Lineage?.Segment == band)];
            Assert.NotEmpty(faces);
            Assert.All(faces, f => Assert.NotNull(f.Appearance));
        }

        Assert.All(body.Faces.Where(f => f.Lineage?.Segment == "body"), f => Assert.Null(f.Appearance));

        // 6.3 long, 2.5 across, lying on the board; leads at ±5.08 reach 3.5 below it.
        Box3 b = body.Bounds;
        Assert.Equal(6.3, b.Size.X, 1e-9);
        Assert.Equal(2.5, b.Size.Y, 1e-9);
        Assert.Equal(0, b.Min.Z, 1e-9);
        AssertBounds(resistor, new Vec3(-5.38, -1.25, -3.5), new Vec3(5.38, 1.25, 2.5));

        StepModel model = AssertExportsCleanly(resistor);
        string text = model.File.ToText();
        Assert.Contains("'brown'", text);
        Assert.Contains("'gold'", text);
    }

    [Fact]
    public void Bga64_has_a_full_ball_grid_under_a_drafted_cap()
    {
        Part bga = Bga64();
        Assert.Equal(2 + 64, bga.Bodies.Count);
        AssertBounds(bga, new Vec3(-3.5, -3.5, 0), new Vec3(3.5, 3.5, 1.2));

        Solid a1 = bga.Bodies.Single(b => b.Name == "A1").Solid;
        Assert.True(a1.Bounds.Center.X < 0 && a1.Bounds.Center.Y > 0);
        Assert.Equal(0.45, a1.Bounds.Size.X, 1e-9);
        Assert.Equal(0.35, a1.Bounds.Size.Z, 1e-9);

        // The ball is a spherical cap of height h on radius R: V = πh²(3R − h)/3.
        const double r = 0.225, h = 0.35;
        double expected = Math.PI * h * h * ((3 * r) - h) / 3;
        Assert.Equal(expected, a1.MassProperties.Volume, 1e-12);

        AssertExportsCleanly(bga);
    }

    [Fact]
    public void Led2835_has_a_filled_cup_a_cathode_step_and_a_flush_lead_frame()
    {
        Part led = Led2835();
        Assert.Equal(4, led.Bodies.Count);
        AssertBounds(led, new Vec3(-1.75, -1.40, 0), new Vec3(1.75, 1.40, LedHeight));
        Solid housing = led.Bodies.Single(b => b.Name == "housing").Solid;
        Solid phosphor = led.Bodies.Single(b => b.Name == "phosphor").Solid;

        // The phosphor is flush with the top and exactly the cup's 2.85 × 2.33 opening.
        Box3 p = phosphor.Bounds;
        Assert.True(p.Min.ApproximatelyEquals(new Vec3(-1.425, -1.165, LedHeight - LedCupDepth), 1e-9) &&
            p.Max.ApproximatelyEquals(new Vec3(1.425, 1.165, LedHeight), 1e-9), $"phosphor {p}");

        // Its section is the opening offset inwards by s·tan 20° at depth s, an area quadratic in
        // s, so the prismatoid formula V = h/6·(A₀ + 4M + A₁) is exact.
        double inset = LedCupDepth * Math.Tan(LedCupOptions.Draft.Radians);
        double a0 = LedCup.Area, m = LedCup.Offset(-inset / 2).Area, a1 = LedCup.Offset(-inset).Area;
        Assert.True(a1 < m && m < a0);
        Assert.Equal(LedCupDepth / 6 * (a0 + (4 * m) + a1), phosphor.MassProperties.Volume, 1e-9);

        // Structure, by lineage: eight cup walls and a floor, the marker's step, the notches,
        // and pockets for the leads (their faces carry the lead's name).
        Assert.Equal(8, Faces.Of("cup").Role(FaceRole.Wall).Select(housing).Count);
        Faces.Of("cup").Role(FaceRole.Floor).Single().Select(housing);
        Face step = Faces.Of("marker").Role(FaceRole.Floor).Single().Select(housing)[0];
        Assert.Equal(LedHeight - 0.20, step.Surface.Evaluate(0, 0).Z, 1e-12);
        Faces.Of("marker").Role(FaceRole.Wall).Single().Select(housing);
        Faces.Of("notch").Role(FaceRole.Wall).AtLeast(4).Select(housing);
        Faces.Of("cathode").AtLeast(1).Select(housing);
        Faces.Of("anode").AtLeast(1).Select(housing);

        // The top round: cylinders along the four top edges (cut by the marker and the notches),
        // mitred in ellipses at the three corners the marker leaves; the marker's slanted wall
        // cuts the two rounds it crosses in two more.
        Assert.All(Faces.Of("top round").Role(FaceRole.Fillet).AtLeast(4).Select(housing), f => Assert.IsType<CylinderGeom>(f.Surface));
        Assert.Equal(5, housing.Edges.Count(e => e.Curve is EllipseGeom));

        // The leads sit flush in the underside: housing, phosphor and leads together fill the
        // housing's own outer envelope with no overlap, so the bodies' volumes add up to the
        // envelope's (the drafted boss above the base, less the marker and the notches).
        Solid envelope = LedHousingEnvelope();
        envelope = envelope.Cut(Profile.Polygon([new(0.90, -1.60), new(1.90, -1.60), new(1.90, -0.60)]), Workplane.XY.Offset(LedHeight), 0.20);
        foreach (double x in (double[])[-1.65, 1.65])
        {
            foreach (double y in (double[])[-0.50, 0.50])
            {
                envelope = envelope.Cut(Profile.Rect(0.16, 0.30, new Vec2(x, y)), Workplane.XY.Offset(LedHeight), LedHeight - LedBaseTop);
            }
        }

        // (Where a notch opens onto a lead, the lead fills what the envelope's base filled.)
        double total = led.Bodies.Sum(b => b.Solid.MassProperties.Volume);
        Assert.Equal(envelope.MassProperties.Volume, total, 1e-9);

        AssertExportsCleanly(led);
    }

    [Fact]
    public void Traced_blend_seams_export_as_b_splines_and_mesh_watertight()
    {
        // The top edges of a D-shaped prism meet the arc at sharp corners, so the torus round the
        // arc meets the side fillets in curves with no closed form; they are traced and fitted.
        Profile d = Profile.Begin(new Vec2(-1, -1)).LineTo(new Vec2(1, -1)).LineTo(new Vec2(1, 1)).ArcTo(new Vec2(-1, 1), Vec2.Zero).Close();
        Solid body = Feature.Extrude(d, Workplane.XY, 1)
            .Fillet(Edges.All.Where(e => e.Start.Point.Z > 0.5 && e.End.Point.Z > 0.5), 0.2);
        Assert.Equal(2, body.Edges.Count(e => e.Curve is SplineGeom));
        StepModel model = AssertExportsCleanly(new Part("D").Add("body", body, Epoxy));
        Assert.Equal(2, model.OfType<BSplineCurveWithKnots>().Count());
    }
}
