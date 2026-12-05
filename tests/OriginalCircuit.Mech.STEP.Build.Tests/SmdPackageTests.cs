using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;
using Face = OriginalCircuit.Mech.STEP.Modeling.Face;

namespace OriginalCircuit.Mech.STEP.Build.Tests;

/// <summary>
/// Surface-mount packages modelled from manufacturers' outline drawings (and JEDEC outlines), with
/// booleans on curved faces where the package has them: spherical pin-1 dimples in drafted,
/// filleted mould bodies, no-lead terminals with rounded ends cut flush into the plastic, and
/// solder balls truncated by the substrate. Every package hits its drawing's major dimensions
/// exactly (nominal values); minor ones (lead thickness, bend radii, parting-line height, draft,
/// pad positions the drawing gives only as references) are typical values. Coordinates follow the
/// component convention: origin at the body centre, Z = 0 on the seating plane, +Z up, IPC-7351
/// zero orientation (pin 1 top left), millimetres.
/// </summary>
public sealed class SmdPackageTests
{
    private static readonly Appearance Epoxy = ComponentBodyTests.Epoxy;
    private static readonly Appearance Tin = ComponentBodyTests.Tin;
    private static readonly Appearance Gold = Appearance.FromHex("#D4AF37", "gold flash");
    private static readonly Appearance Laser = Appearance.FromHex("#4A4A4A", "laser mark");
    private static readonly Appearance Substrate = Appearance.FromHex("#3E5B3A", "BT substrate");

    // ---- shared builders -------------------------------------------------------------------------

    /// <summary>
    /// A moulded body: the outline at the parting line (height <paramref name="parting"/>), drafted
    /// both ways from it, from the standoff to the top, with the top edge filleted.
    /// </summary>
    private static Solid MouldedBody(Profile outline, double standoff, double top, double parting, double draftDegrees, double fillet) =>
        Feature.Extrude(outline, Workplane.XY.Offset(standoff), top - standoff, new ExtrudeOptions(
            Draft: Angle.Deg(draftDegrees), NeutralOffset: parting - standoff, EndEdges: EdgeTreatment.Fillet(fillet), Name: "body"));

    /// <summary>
    /// One gull-wing lead on the right (+X) at y = 0: it starts at x = <paramref name="x0"/> a
    /// little inside the body at the parting-line height, bends down 80° and back, and ends at
    /// <paramref name="tip"/> with its foot on the seating plane.
    /// </summary>
    private static Solid GullWingLead(double x0, double exit, double tip, double thickness, double width, double bendRadius, double shoulder) =>
        Feature.Sweep(Profile.Rect(thickness, width),
            ComponentBodyTests.GullWing(0, x0, exit, tip, thickness, bendRadius, Angle.Deg(80), shoulder), "lead");

    private static Solid TurnedZ(Solid s, double degrees) => degrees == 0 ? s : s.Rotated(Vec3.Zero, Vec3.UnitZ, Angle.Deg(degrees));

    /// <summary>A right-side lead or terminal moved to place <paramref name="j"/> of <paramref name="count"/>, counted up the side.</summary>
    private static Solid AtPlace(Solid right, int j, int count, double pitch) =>
        right.Translated(new Vec3(0, (j - ((count - 1) / 2.0)) * pitch, 0));

    /// <summary>
    /// Pins on two sides, numbered as IPC-7351 has them: pin 1 at the top of the left side, down
    /// the left and up the right. The left side is the right side turned half a turn; the
    /// right-side pin for each place comes from <paramref name="right"/>.
    /// </summary>
    private static List<Solid> DualPins(Func<int, Solid> right, int perSide, double pitch)
    {
        var pins = new Solid[2 * perSide];
        for (int j = 0; j < perSide; j++)
        {
            Solid pin = AtPlace(right(j), j, perSide, pitch);
            pins[j] = TurnedZ(pin, 180);
            pins[perSide + j] = pin;
        }

        return [.. pins];
    }

    /// <summary>
    /// Pins on four sides, counter-clockwise from pin 1 at the top of the left side: down the
    /// left, along the bottom, up the right and back along the top.
    /// </summary>
    private static List<Solid> QuadPins(Func<int, Solid> right, int perSide, double pitch)
    {
        var pins = new Solid[4 * perSide];
        for (int j = 0; j < perSide; j++)
        {
            Solid pin = AtPlace(right(j), j, perSide, pitch);
            pins[j] = TurnedZ(pin, 180);
            pins[perSide + j] = TurnedZ(pin, -90);
            pins[(2 * perSide) + j] = pin;
            pins[(3 * perSide) + j] = TurnedZ(pin, 90);
        }

        return [.. pins];
    }

    private static Part AddPins(Part part, IReadOnlyList<Solid> pins, Appearance appearance)
    {
        for (int i = 0; i < pins.Count; i++)
        {
            part = part.Add($"pin{i + 1}", pins[i], appearance);
        }

        return part;
    }

    /// <summary>
    /// A no-lead package: a sawn plastic block with the lead frame (terminals and pads, all
    /// <paramref name="frame"/> thick from the seating plane) cut flush into it, and a laser-marked
    /// pin-1 dot on the top.
    /// </summary>
    private static Part NoLead(string name, double sizeX, double sizeY, double standoff, double height, double frame,
        IReadOnlyList<Solid> pins, IReadOnlyList<(string Name, Solid Solid)> pads, Vec2 dot)
    {
        Solid body = Primitives.Box(new Vec3(-sizeX / 2, -sizeY / 2, standoff), new Vec3(sizeX / 2, sizeY / 2, height), name: "body");
        foreach (Solid m in pins.Concat(pads.Select(p => p.Solid)))
        {
            body = body.Subtract(m);
        }

        body = body.Imprint(Profile.Circle(0.12, dot), Workplane.XY.Offset(height), "pin1dot")
            .Paint(Faces.Of("pin1dot").Role(FaceRole.Imprint).Single(), Laser);
        Part part = AddPins(new Part(name).Add("body", body, Epoxy), pins, Tin);
        foreach ((string padName, Solid pad) in pads)
        {
            part = part.Add(padName, pad, Tin);
        }

        return part;
    }

    /// <summary>
    /// A right-side no-lead terminal: <paramref name="width"/> wide, running <paramref name="length"/>
    /// in from the edge at x = <paramref name="edge"/>, its inner end square or rounded to a half
    /// circle.
    /// </summary>
    private static Solid Terminal(double edge, double length, double width, double frame, bool rounded)
    {
        double h = width / 2, inner = edge - length;
        Profile outline = rounded
            ? Profile.Begin(new Vec2(edge, h)).LineTo(new Vec2(inner + h, h))
                .ArcTo(new Vec2(inner + h, -h), new Vec2(inner + h, 0), name: "end").LineTo(new Vec2(edge, -h)).Close()
            : Profile.Rect(length, width, new Vec2(edge - (length / 2), 0));
        return Feature.Extrude(outline, Workplane.XY, frame, new ExtrudeOptions(Name: "terminal"));
    }

    /// <summary>A whole sphere: a half-disc revolved about Z (three lunes).</summary>
    private static Solid Sphere(double r, Vec3 centre) =>
        Feature.Revolve(Profile.Begin(new Vec2(0, -r)).ArcTo(new Vec2(0, r), Vec2.Zero, name: "ball").Close("axis"),
            Workplane.XZ, Vec2.Zero, Vec2.UnitY, name: "ball").Translated(centre);

    /// <summary>The volume of a spherical dimple (a cap of rim radius a and depth d): πd(3a² + d²)/6.</summary>
    private static double DimpleVolume(double diameter, double depth) =>
        Math.PI * depth * ((3 * diameter * diameter / 4) + (depth * depth)) / 6;

    private static Box3 PinBounds(Part part, int pin) => part.Bodies.Single(b => b.Name == $"pin{pin}").Solid.Bounds;

    private static Solid Body(Part part, string name = "body") => part.Bodies.Single(b => b.Name == name).Solid;

    private static void AssertPinAt(Part part, int pin, double? x, double? y)
    {
        Vec3 c = PinBounds(part, pin).Center;
        Assert.True((x is null || Math.Abs(c.X - x.Value) < 1e-9) && (y is null || Math.Abs(c.Y - y.Value) < 1e-9), $"{part.Name} pin {pin} at {c}");
    }

    /// <summary>Plastic and metal fill a no-lead envelope exactly: the gap under the plastic is filled only where metal is.</summary>
    private static void AssertNoLeadFills(Part part, double area, double standoff, double height, double frame)
    {
        double metal = part.Bodies.Where(b => b.Name != "body").Sum(b => b.Solid.MassProperties.Volume);
        double total = part.Bodies.Sum(b => b.Solid.MassProperties.Volume);
        Assert.Equal((area * (height - standoff)) + (metal / frame * standoff), total, 1e-9);
    }

    // ---- QFP: TI PZP0100K (TQFP-100 PowerPAD) and JEDEC MS-026 LQFP-48 ---------------------------

    /// <summary>The parameters of a quad flat pack: body, leads, and an optional exposed pad.</summary>
    private sealed record QfpSpec(
        string Name, double Body, double Standoff, double Top, double Exit, double Span, int PerSide, double Pitch,
        double LeadWidth, double LeadThickness, double Chamfer, Vec2 Pin1, double Pin1Diameter, Profile? Pad);

    private const double QfpDraft = 12, QfpFillet = 0.10;

    private static Solid QfpBody(QfpSpec s) =>
        MouldedBody(Profile.ChamferedRect(s.Body, s.Body, s.Chamfer), s.Standoff, s.Top, s.Exit, QfpDraft, QfpFillet);

    /// <summary>
    /// A QFP: the moulded body (12° draft both ways from the parting line, chamfered corners, a
    /// filleted top edge) with a pin-1 dimple, gull-wing leads on four sides, and the exposed pad
    /// (if any) flush with the underside.
    /// </summary>
    private static Part Qfp(QfpSpec s)
    {
        Solid body = QfpBody(s).Dimple(Workplane.XY.Offset(s.Top).MovedTo(s.Pin1), s.Pin1Diameter, 0.06, "pin1");
        var part = new Part(s.Name);
        if (s.Pad is Profile padOutline)
        {
            Solid pad = Feature.Extrude(padOutline, Workplane.XY.Offset(s.Standoff), s.LeadThickness, new ExtrudeOptions(Name: "pad"));
            body = body.Subtract(pad);
            part = part.Add("body", body, Epoxy).Add("pad", pad, Tin);
        }
        else
        {
            part = part.Add("body", body, Epoxy);
        }

        // The lead starts 0.1 inside the parting-line edge and leaves with a 0.2 shoulder.
        Solid lead = GullWingLead((s.Body / 2) - 0.10, s.Exit, s.Span / 2, s.LeadThickness, s.LeadWidth, 0.15, 0.30);
        return AddPins(part, QuadPins(_ => lead, s.PerSide, s.Pitch), Tin);
    }

    /// <summary>
    /// The PowerPAD of PZP0100K: 5.34 square (the middle of 4.68–6.00), its corners notched 0.26
    /// and three 0.4 wide, 0.2 deep strap notches on each side.
    /// </summary>
    private static Profile PowerPad()
    {
        const double size = 5.34, h = size / 2;
        Profile outline = Profile.Rect(size, size);
        foreach (Vec2 corner in (Vec2[])[new(h, h), new(-h, h), new(-h, -h), new(h, -h)])
        {
            outline = outline.Subtract(Profile.Rect(0.52, 0.52, corner));
        }

        foreach (double at in (double[])[-1.6, 0, 1.6])
        {
            foreach (Vec2 c in (Vec2[])[new(h, at), new(-h, at), new(at, h), new(at, -h)])
            {
                outline = outline.Subtract(Profile.Rect(0.40, 0.40, c));
            }
        }

        return outline;
    }

    /// <summary>
    /// TI PZP0100K (JEDEC MS-026 ACD): a 14 × 14 body 1.00 thick on a 0.10 standoff (1.10 tall,
    /// under the 1.2 maximum), 100 leads 0.22 wide at 0.5 pitch spanning 16.0, and the exposed
    /// PowerPAD.
    /// </summary>
    private static readonly QfpSpec Tqfp100Spec = new("TQFP-100-PowerPAD", 14.0, 0.10, 1.10, 0.60, 16.0, 25, 0.5, 0.22, 0.15, 0.40,
        new Vec2(-6.0, 6.0), 1.0, PowerPad());

    /// <summary>
    /// LQFP-48 (JEDEC MS-026 BBC): a 7 × 7 body 1.40 thick on a 0.10 standoff (1.50 tall, under
    /// the 1.6 maximum), 48 leads 0.22 wide at 0.5 pitch spanning 9.0.
    /// </summary>
    private static readonly QfpSpec Lqfp48Spec = new("LQFP-48", 7.0, 0.10, 1.50, 0.70, 9.0, 12, 0.5, 0.22, 0.15, 0.30,
        new Vec2(-2.6, 2.6), 0.8, null);

    internal static Part Tqfp100PowerPad() => Qfp(Tqfp100Spec);

    internal static Part Lqfp48() => Qfp(Lqfp48Spec);

    [Fact]
    public void Tqfp100_powerpad_has_a_pin1_dimple_an_exposed_pad_and_100_leads()
    {
        Part qfp = Tqfp100PowerPad();
        Assert.Equal(2 + 100, qfp.Bodies.Count);

        // 16.0 across the lead tips both ways, 1.10 tall, feet on the seating plane.
        ComponentBodyTests.AssertBounds(qfp, new Vec3(-8.0, -8.0, 0), new Vec3(8.0, 8.0, 1.10));

        // Pin 1 tops the left side, 26 starts the bottom, 51 the right (from the bottom), 76 the top (from the right).
        AssertPinAt(qfp, 1, null, 6.0);
        AssertPinAt(qfp, 26, -6.0, null);
        AssertPinAt(qfp, 51, null, -6.0);
        AssertPinAt(qfp, 76, 6.0, null);
        Assert.True(PinBounds(qfp, 1).Center.X < -7 && PinBounds(qfp, 26).Center.Y < -7 && PinBounds(qfp, 51).Center.X > 7 && PinBounds(qfp, 76).Center.Y > 7);
        Assert.Equal(0.22, PinBounds(qfp, 1).Size.Y, 1e-9);

        // The dimple is a spherical cap of the given rim and depth, and the pad is set flush into the underside.
        Solid body = Body(qfp), pad = Body(qfp, "pad");
        Face dimple = Faces.Of("pin1").Role(FaceRole.Floor).AtLeast(1).Select(body)[0];
        Assert.IsType<SphereGeom>(dimple.Surface);
        Assert.Equal(QfpBody(Tqfp100Spec).MassProperties.Volume - DimpleVolume(1.0, 0.06) - pad.MassProperties.Volume, body.MassProperties.Volume, 1e-9);
        Assert.Equal(5.34, pad.Bounds.Size.X, 1e-9);
        Assert.Equal(0.10, pad.Bounds.Min.Z, 1e-12);
        Assert.Equal(0.10, body.Bounds.Min.Z, 1e-12);

        ComponentBodyTests.AssertExportsCleanly(qfp);
    }

    [Fact]
    public void Lqfp48_has_48_leads_and_a_pin1_dimple()
    {
        Part qfp = Lqfp48();
        Assert.Equal(1 + 48, qfp.Bodies.Count);
        ComponentBodyTests.AssertBounds(qfp, new Vec3(-4.5, -4.5, 0), new Vec3(4.5, 4.5, 1.50));
        AssertPinAt(qfp, 1, null, 2.75);
        AssertPinAt(qfp, 13, -2.75, null);
        AssertPinAt(qfp, 48, -2.75, null);
        Assert.Equal(QfpBody(Lqfp48Spec).MassProperties.Volume - DimpleVolume(0.8, 0.06), Body(qfp).MassProperties.Volume, 1e-9);
        ComponentBodyTests.AssertExportsCleanly(qfp);
    }

    // ---- TI PW0020A: TSSOP-20 --------------------------------------------------------------------

    private static Solid TssopBody() => MouldedBody(Profile.Rect(4.40, 6.50), 0.10, 1.10, 0.55, 12, 0.08);

    /// <summary>
    /// TI PW0020A (JEDEC MO-153): a 4.40 × 6.50 body 1.00 thick on a 0.10 standoff (1.10 tall,
    /// under the 1.2 maximum), 12° draft, a pin-1 dimple in the index area, and twenty 0.245
    /// gull-wing leads 0.15 thick at 0.65 pitch spanning 6.40.
    /// </summary>
    internal static Part Tssop20()
    {
        Solid body = TssopBody().Dimple(Workplane.XY.Offset(1.10).MovedTo(new Vec2(-1.35, 2.35)), 0.80, 0.05, "pin1");
        Solid lead = GullWingLead(2.10, 0.55, 3.20, 0.15, 0.245, 0.12, 0.25);
        return AddPins(new Part("TSSOP-20-PW").Add("body", body, Epoxy), DualPins(_ => lead, 10, 0.65), Tin);
    }

    [Fact]
    public void Tssop20_has_twenty_leads_and_a_pin1_dimple()
    {
        Part tssop = Tssop20();
        Assert.Equal(21, tssop.Bodies.Count);
        ComponentBodyTests.AssertBounds(tssop, new Vec3(-3.2, -3.25, 0), new Vec3(3.2, 3.25, 1.10));
        AssertPinAt(tssop, 1, null, 2.925);
        AssertPinAt(tssop, 10, null, -2.925);
        AssertPinAt(tssop, 11, null, -2.925);
        Assert.True(PinBounds(tssop, 1).Center.X < 0 && PinBounds(tssop, 11).Center.X > 0);
        Assert.Equal(0.245, PinBounds(tssop, 1).Size.Y, 1e-9);
        Assert.Equal(TssopBody().MassProperties.Volume - DimpleVolume(0.80, 0.05), Body(tssop).MassProperties.Volume, 1e-9);
        ComponentBodyTests.AssertExportsCleanly(tssop);
    }

    // ---- Nexperia SOT108-1: SO-14 -----------------------------------------------------------------

    private const double SoTop = 1.65, SoStandoff = 0.175, SoParting = 0.55;

    /// <summary>The SO-14 outline: 3.90 × 8.65 with 0.30 corner radii (inferred).</summary>
    private static Profile So14Outline => Profile.RoundedRect(3.90, 8.65, 0.30);

    private static ExtrudeOptions So14Mould => new(Draft: Angle.Deg(6), NeutralOffset: SoParting - SoStandoff, Name: "body");

    /// <summary>
    /// The SO-14 body as a mould leaves it: the rounded outline drafted 6° both ways from the
    /// parting line, then its top and bottom perimeters rounded (0.08 and 0.05) by filleting the
    /// edges of the finished body. Draft, corner radii and rounds are inferred.
    /// </summary>
    private static Solid So14Body() =>
        Feature.Extrude(So14Outline, Workplane.XY.Offset(SoStandoff), SoTop - SoStandoff, So14Mould)
            .Fillet(Edges.Of(Faces.Of("body").Role(FaceRole.EndCap)), 0.08, "top round")
            .Fillet(Edges.Of(Faces.Of("body").Role(FaceRole.StartCap)), 0.05, "bottom round");

    /// <summary>
    /// Nexperia SOT108-1 (JEDEC MS-012), SO-14: an 8.65 × 3.90 body 1.475 thick on a 0.175
    /// standoff (1.65 seated, under the 1.75 maximum), fourteen 0.41 gull-wing leads 0.20 thick
    /// at 1.27 pitch spanning 6.00, and a pin-1 dimple. Body, pitch, span and lead width are the
    /// drawing's nominal values; the parting-line height and lead bends are inferred.
    /// </summary>
    internal static Part So14()
    {
        Solid body = So14Body().Dimple(Workplane.XY.Offset(SoTop).MovedTo(new Vec2(-1.05, 3.45)), 0.80, 0.05, "pin1");
        Solid lead = GullWingLead(1.85, SoParting, 3.00, 0.20, 0.41, 0.15, 0.20);
        return AddPins(new Part("SO-14-SOT108-1").Add("body", body, Epoxy), DualPins(_ => lead, 7, 1.27), Tin);
    }

    [Fact]
    public void So14_has_a_drafted_body_with_rounded_corners_and_filleted_edges()
    {
        Part so = So14();
        Assert.Equal(15, so.Bodies.Count);
        ComponentBodyTests.AssertBounds(so, new Vec3(-3.0, -4.325, 0), new Vec3(3.0, 4.325, SoTop));
        AssertPinAt(so, 1, null, 3.81);
        AssertPinAt(so, 7, null, -3.81);
        AssertPinAt(so, 8, null, -3.81);
        AssertPinAt(so, 14, null, 3.81);
        Assert.True(PinBounds(so, 1).Center.X < 0 && PinBounds(so, 8).Center.X > 0);
        Assert.Equal(0.41, PinBounds(so, 1).Size.Y, 1e-9);

        // Filleting the finished body's edges gives the body the extruder makes with cap fillets:
        // cylinders along the straight edges, tori round the drafted corners, top and bottom.
        Solid capped = Feature.Extrude(So14Outline, Workplane.XY.Offset(SoStandoff), SoTop - SoStandoff,
            So14Mould with { StartEdges = EdgeTreatment.Fillet(0.05), EndEdges = EdgeTreatment.Fillet(0.08) });
        Solid body = Body(so);
        Assert.Equal(capped.MassProperties.Volume - DimpleVolume(0.80, 0.05), body.MassProperties.Volume, 1e-9);
        Assert.Equal(8, body.Faces.Count(f => f.Surface is TorusGeom));
        Assert.Equal(4, Faces.Of("top round").Role(FaceRole.Fillet).Select(body).Count(f => f.Surface is CylinderGeom));
        Assert.Equal(4, Faces.Of("bottom round").Role(FaceRole.Fillet).Select(body).Count(f => f.Surface is CylinderGeom));
        ComponentBodyTests.AssertExportsCleanly(so);
    }

    // ---- TI DBV0006A / DBV0005A: SOT-23-6 and SOT-23-5 ----------------------------------------------

    /// <summary>
    /// TI DBV0006A (JEDEC MO-178): a 1.60 × 2.90 body 1.10 thick on a 0.075 standoff, 10° draft,
    /// leads 0.375 wide and 0.15 thick at 0.95 pitch spanning 2.80. With five leads (DBV0005A,
    /// the same outline) the middle place on the right is empty: pins 4 and 5 are its bottom
    /// and top.
    /// </summary>
    internal static Part Sot23(int leads)
    {
        Assert.True(leads is 5 or 6);
        Solid body = MouldedBody(Profile.Rect(1.60, 2.90), 0.075, 1.175, 0.45, 10, 0.05);
        Solid lead = GullWingLead(0.75, 0.45, 1.40, 0.15, 0.375, 0.10, 0.15);
        List<Solid> pins = DualPins(_ => lead, 3, 0.95);
        if (leads == 5)
        {
            pins.RemoveAt(4);
        }

        return AddPins(new Part($"SOT-23-{leads}").Add("body", body, Epoxy), pins, Tin);
    }

    [Fact]
    public void Sot23_has_three_leads_left_and_three_or_two_right()
    {
        foreach (int leads in (int[])[6, 5])
        {
            Part sot = Sot23(leads);
            Assert.Equal(1 + leads, sot.Bodies.Count);
            ComponentBodyTests.AssertBounds(sot, new Vec3(-1.40, -1.45, 0), new Vec3(1.40, 1.45, 1.175));
            AssertPinAt(sot, 1, null, 0.95);
            AssertPinAt(sot, 2, null, 0);
            AssertPinAt(sot, 4, null, -0.95);
            AssertPinAt(sot, leads, null, 0.95);
            Assert.True(PinBounds(sot, 1).Center.X < 0 && PinBounds(sot, 4).Center.X > 0);
            ComponentBodyTests.AssertExportsCleanly(sot);
        }
    }

    // ---- Toshiba 11-3C1: SO-4 (TLP291 optocoupler) ----------------------------------------------

    private static Solid So4Body() => MouldedBody(Profile.Rect(4.55, 2.60), 0.10, 2.10, 0.45, 5, 0.10);

    /// <summary>
    /// Toshiba 11-3C1 (TLP291 SO-4): a 4.55 × 2.60 body 2.10 tall on a 0.10 standoff, 5° draft
    /// from a low parting line, a pin-1 dimple, and four 0.38 gull-wing leads at 1.27 pitch
    /// spanning 7.0. The drawing has the leads leaving the short ends with pin 1 bottom left;
    /// turned into IPC orientation they leave the left and right sides.
    /// </summary>
    internal static Part So4Tlp291()
    {
        Solid body = So4Body().Dimple(Workplane.XY.Offset(2.10).MovedTo(new Vec2(-1.60, 0.65)), 0.50, 0.05, "pin1");
        Solid lead = GullWingLead(2.175, 0.45, 3.50, 0.15, 0.38, 0.15, 0.35);
        return AddPins(new Part("SO-4-11-3C1").Add("body", body, Epoxy), DualPins(_ => lead, 2, 1.27), Tin);
    }

    [Fact]
    public void So4_optocoupler_has_a_tall_drafted_body_and_a_pin1_dimple()
    {
        Part so4 = So4Tlp291();
        Assert.Equal(5, so4.Bodies.Count);
        ComponentBodyTests.AssertBounds(so4, new Vec3(-3.5, -1.30, 0), new Vec3(3.5, 1.30, 2.10));
        AssertPinAt(so4, 1, null, 0.635);
        AssertPinAt(so4, 3, null, -0.635);
        Assert.True(PinBounds(so4, 1).Center.X < 0 && PinBounds(so4, 3).Center.X > 0);
        Assert.Equal(0.38, PinBounds(so4, 1).Size.Y, 1e-9);
        Assert.Equal(So4Body().MassProperties.Volume - DimpleVolume(0.50, 0.05), Body(so4).MassProperties.Volume, 1e-9);
        ComponentBodyTests.AssertExportsCleanly(so4);
    }

    // ---- Nexperia SOT1023A: LFPAK56 -------------------------------------------------------------

    private static Solid Lfpak56Moulding() => MouldedBody(Profile.Rect(4.60, 5.10), 0, 1.00, 0.50, 5, 0.10);

    /// <summary>
    /// The LFPAK56 mounting base (the drain, pin 5): a c1 = 0.27 slab on the seating plane,
    /// exposed under the body for D1 = 3.7 back from the tab end and E1 = 3.6 wide, and running
    /// out of the body as the tab 0.40 long (H − D − L) and b1 = 4.015 wide, with three rounded
    /// slots b2 = 0.85 wide at 1.27 pitch across the body edge. The slots' 0.56 length and their
    /// place are measured off the bottom view; the plastic fills them under the body.
    /// </summary>
    private static Solid Lfpak56Base()
    {
        Profile outline = Profile.Polygon([new(-1.0, -1.8), new(2.3, -1.8), new(2.3, -2.0075), new(2.7, -2.0075),
            new(2.7, 2.0075), new(2.3, 2.0075), new(2.3, 1.8), new(-1.0, 1.8)]);
        foreach (double y in (double[])[-1.27, 0, 1.27])
        {
            outline = outline.WithHole(Profile.RoundedRect(0.56, 0.85, 0.15, new Vec2(2.12, y)));
        }

        return Feature.Extrude(outline, Workplane.XY, 0.27, new ExtrudeOptions(Name: "mounting base"));
    }

    /// <summary>
    /// Nexperia SOT1023A (LFPAK56): a 4.60 × 5.10 body 1.00 tall, drafted 5° both ways from a
    /// parting line 0.50 up (read off detail X, as is the 0.61 height where the leads leave),
    /// four 0.425 × 0.22 gull-wing leads at 1.27 pitch on one side reaching L = 1.05 beyond it,
    /// and the mounting base under the body and out the other side as the drain tab. The drawing
    /// has the leads along the bottom with pin 1 on the left; turned a quarter clockwise into IPC
    /// orientation they leave the left side with pin 1 at the top and the tab is on the right.
    /// The pin-1 dimple (Ø0.8) is measured off the top view.
    /// </summary>
    internal static Part Lfpak56()
    {
        Solid mounting = Lfpak56Base();
        Solid body = Lfpak56Moulding().Subtract(mounting).Dimple(Workplane.XY.Offset(1.00).MovedTo(new Vec2(0, 1.92)), 0.80, 0.05, "pin1");
        Solid lead = TurnedZ(GullWingLead(2.0, 0.61, 3.35, 0.22, 0.425, 0.15, 0.2), 180);
        Part part = new Part("LFPAK56-SOT1023A").Add("body", body, Epoxy);
        for (int i = 0; i < 4; i++)
        {
            part = part.Add($"pin{i + 1}", lead.Translated(new Vec3(0, 1.905 - (1.27 * i), 0)), Tin);
        }

        return part.Add("pin5", mounting, Tin);
    }

    [Fact]
    public void Lfpak56_has_four_leads_on_one_side_and_a_slotted_drain_tab_on_the_other()
    {
        Part lfpak = Lfpak56();
        Assert.Equal(6, lfpak.Bodies.Count);

        // H = 6.05 from the lead tips to the tab end; the body is 5.10 wide and 1.00 tall.
        ComponentBodyTests.AssertBounds(lfpak, new Vec3(-3.35, -2.55, 0), new Vec3(2.70, 2.55, 1.00));
        AssertPinAt(lfpak, 1, null, 1.905);
        AssertPinAt(lfpak, 4, null, -1.905);
        Assert.True(Enumerable.Range(1, 4).All(p => PinBounds(lfpak, p).Max.X < -1.99));
        Assert.Equal(0.425, PinBounds(lfpak, 2).Size.Y, 1e-9);

        // The base: its outline less the three slots, 0.27 thick; the plastic is the moulding
        // less what the base takes out of it, less the dimple.
        double slot = (0.56 * 0.85) - ((4 - Math.PI) * 0.15 * 0.15);
        double area = (3.3 * 3.6) + (0.4 * 4.015) - (3 * slot);
        Solid mounting = Body(lfpak, "pin5");
        Assert.Equal(area * 0.27, mounting.MassProperties.Volume, 1e-10);
        Assert.Equal(4.015, mounting.Bounds.Size.Y, 1e-9);
        Solid moulding = Lfpak56Moulding();
        double taken = moulding.Intersect(mounting).MassProperties.Volume;
        // Under the body: 3.3 × 3.6 less the slots (all but 0.10 of their length is inside),
        // less the sliver the 5° draft of the end face leaves outside (at most 0.044 deep).
        double under = ((3.3 * 3.6) - (3 * (slot - (0.10 * 0.85)))) * 0.27;
        Assert.True(taken < under && taken > under - (0.044 * 3.6 * 0.27), $"the base takes {taken} of {under} out of the moulding");
        Assert.Equal(moulding.MassProperties.Volume - taken - DimpleVolume(0.80, 0.05), Body(lfpak).MassProperties.Volume, 1e-9);
        ComponentBodyTests.AssertExportsCleanly(lfpak);
    }

    // ---- Infineon (IR) PQFN 2x2: 6-lead dual flat no-lead ----------------------------------------

    /// <summary>
    /// IR PQFN 2x2 (IRLHS6242): a sawn 2.00 × 2.00 body 0.90 tall with the plastic 0.02 above the
    /// seating plane, six terminals 0.30 × 0.25 at 0.65 pitch, a 1.20 × 1.00 exposed pad with a
    /// 0.15 pin-1 chamfer and a 0.23 × 0.785 side tab, all of the 0.203 lead frame. The drawing
    /// shows pins 1–3 along the bottom edge; turned a quarter clockwise into IPC orientation they
    /// run down the left side. The pads' positions are inferred from the footprint drawing.
    /// </summary>
    internal static Part Pqfn2x2()
    {
        const double frame = 0.203;
        Solid terminal = Terminal(1.0, 0.25, 0.30, frame, rounded: false);
        Profile padOutline = Profile.Polygon([new(-0.60, -0.57), new(0.60, -0.57), new(0.60, 0.43), new(-0.45, 0.43), new(-0.60, 0.28)]);
        (string, Solid)[] pads =
        [
            ("pad", Feature.Extrude(padOutline, Workplane.XY, frame, new ExtrudeOptions(Name: "pad"))),
            ("tab", Primitives.Box(new Vec3(-0.3925, -1.0, 0), new Vec3(0.3925, -0.77, frame), name: "tab")),
        ];
        return NoLead("PQFN-2x2", 2.0, 2.0, 0.02, 0.90, frame, DualPins(_ => terminal, 3, 0.65), pads, new Vec2(-0.55, 0.55));
    }

    [Fact]
    public void Pqfn2x2_has_flush_terminals_a_chamfered_pad_and_a_laser_dot()
    {
        Part qfn = Pqfn2x2();
        Assert.Equal(1 + 6 + 2, qfn.Bodies.Count);
        ComponentBodyTests.AssertBounds(qfn, new Vec3(-1.0, -1.0, 0), new Vec3(1.0, 1.0, 0.90));
        AssertPinAt(qfn, 1, -0.875, 0.65);
        AssertPinAt(qfn, 4, 0.875, -0.65);
        AssertPinAt(qfn, 6, 0.875, 0.65);
        AssertNoLeadFills(qfn, 4, 0.02, 0.90, 0.203);

        // The pad's chamfer: 1.20 × 1.00 less a 0.15 × 0.15 corner.
        Assert.Equal(((1.20 * 1.00) - (0.15 * 0.15 / 2)) * 0.203, Body(qfn, "pad").MassProperties.Volume, 1e-12);
        Face dot = Faces.Of("pin1dot").Role(FaceRole.Imprint).Single().Select(Body(qfn))[0];
        Assert.Equal(Laser, dot.Appearance);
        ComponentBodyTests.AssertExportsCleanly(qfn);
    }

    // ---- TI DRC0010K: VSON-10 3 × 3 ---------------------------------------------------------------

    /// <summary>
    /// TI DRC0010K: a sawn 3.00 × 3.00 body 0.90 tall (1 maximum) with the plastic 0.02 above the
    /// seating plane, ten 0.25 × 0.40 terminals at 0.5 pitch with half-round inner ends, and a
    /// 1.65 × 2.40 exposed pad with a pin-1 chamfer, all of the 0.2 lead frame. (The drawing's
    /// 0.05 pull-back of the terminal ends from the sawn edge is left out: they are flush.)
    /// </summary>
    internal static Part Vson10()
    {
        const double frame = 0.20;
        Solid terminal = Terminal(1.5, 0.40, 0.25, frame, rounded: true);
        Profile padOutline = Profile.Polygon([new(-0.825, -1.20), new(0.825, -1.20), new(0.825, 1.20), new(-0.575, 1.20), new(-0.825, 0.95)]);
        (string, Solid)[] pads = [("pad", Feature.Extrude(padOutline, Workplane.XY, frame, new ExtrudeOptions(Name: "pad")))];
        return NoLead("VSON-10-DRC", 3.0, 3.0, 0.02, 0.90, frame, DualPins(_ => terminal, 5, 0.5), pads, new Vec2(-1.1, 1.1));
    }

    [Fact]
    public void Vson10_has_round_ended_terminals_cut_flush_into_the_body()
    {
        Part son = Vson10();
        Assert.Equal(1 + 10 + 1, son.Bodies.Count);
        ComponentBodyTests.AssertBounds(son, new Vec3(-1.5, -1.5, 0), new Vec3(1.5, 1.5, 0.90));
        AssertPinAt(son, 1, null, 1.0);
        AssertPinAt(son, 6, null, -1.0);
        Assert.True(PinBounds(son, 1).Center.X < 0 && PinBounds(son, 6).Center.X > 0);

        // A terminal is a 0.275 × 0.25 rectangle and a half disc of radius 0.125.
        double area = (0.275 * 0.25) + (Math.PI * 0.125 * 0.125 / 2);
        Assert.Equal(area * 0.20, Body(son, "pin1").MassProperties.Volume, 1e-12);

        // The body takes the terminals' half-round ends as cylindrical walls.
        Assert.Contains(Body(son).Faces, f => f.Surface is CylinderGeom);
        AssertNoLeadFills(son, 9, 0.02, 0.90, 0.20);
        ComponentBodyTests.AssertExportsCleanly(son);
    }

    // ---- Microchip REB: VQFN-20 3 × 3 --------------------------------------------------------------

    /// <summary>
    /// Microchip REB (C04-21380): a sawn 3.00 × 3.00 body 0.85 tall with the plastic 0.035 above
    /// the seating plane, twenty 0.20 × 0.40 terminals at 0.4 pitch (the end terminals of each
    /// row chamfered at their inner corner towards the package corner), and a 1.70 square exposed
    /// pad with its 0.35 pin-1 chamfer, all of the 0.203 lead frame.
    /// </summary>
    internal static Part Vqfn20()
    {
        const double frame = 0.203;
        Solid square = Terminal(1.5, 0.40, 0.20, frame, rounded: false);

        // End terminals: the inner corner nearer the package corner cut 0.1 × 0.1.
        Solid Chamfered(int j)
        {
            if (j is not (0 or 4))
            {
                return square;
            }

            double s = j == 0 ? -1 : 1;
            Vec2[] pts = [new(1.5, -0.10 * s), new(1.5, 0.10 * s), new(1.2, 0.10 * s), new(1.1, 0.0), new(1.1, -0.10 * s)];
            Profile outline = Profile.Polygon(s > 0 ? pts : [.. pts.Reverse()]);
            return Feature.Extrude(outline, Workplane.XY, frame, new ExtrudeOptions(Name: "terminal"));
        }

        Profile padOutline = Profile.Polygon([new(-0.85, -0.85), new(0.85, -0.85), new(0.85, 0.85), new(-0.50, 0.85), new(-0.85, 0.50)]);
        (string, Solid)[] pads = [("pad", Feature.Extrude(padOutline, Workplane.XY, frame, new ExtrudeOptions(Name: "pad")))];
        return NoLead("VQFN-20-REB", 3.0, 3.0, 0.035, 0.85, frame, QuadPins(Chamfered, 5, 0.4), pads, new Vec2(-1.1, 1.1));
    }

    [Fact]
    public void Vqfn20_has_twenty_terminals_on_four_sides_and_a_chamfered_pad()
    {
        Part qfn = Vqfn20();
        Assert.Equal(1 + 20 + 1, qfn.Bodies.Count);
        ComponentBodyTests.AssertBounds(qfn, new Vec3(-1.5, -1.5, 0), new Vec3(1.5, 1.5, 0.85));
        AssertPinAt(qfn, 3, -1.3, 0);
        AssertPinAt(qfn, 8, 0, -1.3);
        AssertPinAt(qfn, 13, 1.3, 0);
        AssertPinAt(qfn, 18, 0, 1.3);
        Assert.True(PinBounds(qfn, 1).Center.Y > 0.7 && PinBounds(qfn, 20).Center.X < -0.7);

        // End terminals lose half of a 0.1 square; the pad loses half of a 0.35 square.
        Assert.Equal(((0.08) - 0.005) * 0.203, Body(qfn, "pin1").MassProperties.Volume, 1e-12);
        Assert.Equal(0.08 * 0.203, Body(qfn, "pin3").MassProperties.Volume, 1e-12);
        Assert.Equal(((1.70 * 1.70) - (0.35 * 0.35 / 2)) * 0.203, Body(qfn, "pad").MassProperties.Volume, 1e-12);
        AssertNoLeadFills(qfn, 9, 0.035, 0.85, 0.203);
        ComponentBodyTests.AssertExportsCleanly(qfn);
    }

    // ---- Bosch BMI323: LGA-14 2.5 × 3.0 --------------------------------------------------------------

    private const double LgaSubstrate = 0.13, LgaHeight = 0.83, LgaPad = 0.03;

    /// <summary>
    /// Bosch LGA-14 (BMI323): a 3.00 × 2.50 package 0.83 tall, a 0.13 substrate under a 0.70
    /// mould cap, with fourteen 0.475 × 0.25 lands 0.1 in from the edges (four down each side at
    /// 0.5 pitch, three along the top and bottom) and a pin-1 marker land, all gold-flashed and
    /// flush with the underside. Pin 1 tops the left side.
    /// </summary>
    internal static Part Lga14()
    {
        Solid Land(Vec2 centre, double sx, double sy, string name) =>
            Primitives.Box(new Vec3(centre.X - (sx / 2), centre.Y - (sy / 2), 0), new Vec3(centre.X + (sx / 2), centre.Y + (sy / 2), LgaPad), name: name);

        var lands = new List<Solid>();
        foreach (double y in (double[])[0.75, 0.25, -0.25, -0.75])
        {
            lands.Add(Land(new Vec2(-1.1625, y), 0.475, 0.25, "land")); // pins 1–4, down the left
        }

        foreach (double x in (double[])[-0.5, 0, 0.5])
        {
            lands.Add(Land(new Vec2(x, -0.9125), 0.25, 0.475, "land")); // pins 5–7, along the bottom
        }

        foreach (double y in (double[])[-0.75, -0.25, 0.25, 0.75])
        {
            lands.Add(Land(new Vec2(1.1625, y), 0.475, 0.25, "land")); // pins 8–11, up the right
        }

        foreach (double x in (double[])[0.5, 0, -0.5])
        {
            lands.Add(Land(new Vec2(x, 0.9125), 0.25, 0.475, "land")); // pins 12–14, back along the top
        }

        Solid marker = Land(new Vec2(-1.1, 1.05), 0.20, 0.10, "marker");
        Solid substrate = Primitives.Box(new Vec3(-1.5, -1.25, 0), new Vec3(1.5, 1.25, LgaSubstrate), name: "substrate");
        foreach (Solid m in lands.Append(marker))
        {
            substrate = substrate.Subtract(m);
        }

        Solid cap = Primitives.Box(new Vec3(-1.5, -1.25, LgaSubstrate), new Vec3(1.5, 1.25, LgaHeight), name: "cap");
        Part part = new Part("LGA-14-BMI323").Add("substrate", substrate, Substrate).Add("cap", cap, Epoxy);
        return AddPins(part, lands, Gold).Add("marker", marker, Gold);
    }

    [Fact]
    public void Lga14_has_flush_lands_in_the_substrate()
    {
        Part lga = Lga14();
        Assert.Equal(2 + 14 + 1, lga.Bodies.Count);
        ComponentBodyTests.AssertBounds(lga, new Vec3(-1.5, -1.25, 0), new Vec3(1.5, 1.25, LgaHeight));

        // Lands sit 0.1 in from the edges.
        Box3 p1 = PinBounds(lga, 1), p6 = PinBounds(lga, 6);
        Assert.Equal(-1.4, p1.Min.X, 1e-12);
        Assert.Equal(-1.15, p6.Min.Y, 1e-12);
        AssertPinAt(lga, 1, null, 0.75);
        AssertPinAt(lga, 14, -0.5, null);

        // Substrate and lands fill the substrate's slab exactly.
        double slab = Body(lga, "substrate").MassProperties.Volume + lga.Bodies.Where(b => b.Name.StartsWith("pin", StringComparison.Ordinal) || b.Name == "marker").Sum(b => b.Solid.MassProperties.Volume);
        Assert.Equal(3.0 * 2.5 * LgaSubstrate, slab, 1e-12);
        ComponentBodyTests.AssertExportsCleanly(lga);
    }

    // ---- ST B0LA: VFBGA169, 6 × 6, 0.4 pitch ------------------------------------------------------

    private const double BgaBall = 0.26, BgaStandoff = 0.20, BgaSubstrateTop = 0.41, BgaHeight = 0.82;

    /// <summary>The ball rows, skipping I as JEDEC does.</summary>
    private const string BgaRows = "ABCDEFGHJKLMN";

    /// <summary>
    /// ST B0LA (VFBGA169): a sawn 6.00 × 6.00 substrate and mould cap 0.62 thick over a 13 × 13
    /// array of Ø0.26 balls at 0.40 pitch (array 4.80 square), 0.82 tall (VFBGA: 0.80 &lt; A ≤ 1.00),
    /// with an A1 dimple on the cap. Each ball is a whole sphere cut by the substrate's underside
    /// at the 0.20 standoff, so the balls are truncated spheres of their full diameter.
    /// </summary>
    internal static Part Vfbga169()
    {
        const double r = BgaBall / 2;
        Solid ball = Sphere(r, new Vec3(0, 0, r)).CutPlane(new Vec3(0, 0, BgaStandoff), Vec3.UnitZ, "pad");
        Solid substrate = Primitives.Box(new Vec3(-3, -3, BgaStandoff), new Vec3(3, 3, BgaSubstrateTop), name: "substrate");
        Solid cap = Primitives.Box(new Vec3(-3, -3, BgaSubstrateTop), new Vec3(3, 3, BgaHeight), name: "cap")
            .Dimple(Workplane.XY.Offset(BgaHeight).MovedTo(new Vec2(-2.5, 2.5)), 0.50, 0.04, "a1");

        var part = new Part("VFBGA-169").Add("substrate", substrate, Substrate).Add("cap", cap, Epoxy);
        for (int row = 0; row < 13; row++)
        {
            for (int col = 0; col < 13; col++)
            {
                Vec3 at = new(-2.4 + (0.4 * col), 2.4 - (0.4 * row), 0);
                part = part.Add($"{BgaRows[row]}{col + 1}", ball.Translated(at), Tin);
            }
        }

        return part;
    }

    [Fact]
    public void Vfbga169_has_truncated_balls_under_a_sawn_body()
    {
        Part bga = Vfbga169();
        Assert.Equal(2 + 169, bga.Bodies.Count);
        ComponentBodyTests.AssertBounds(bga, new Vec3(-3, -3, 0), new Vec3(3, 3, BgaHeight));

        Solid a1 = Body(bga, "A1"), n13 = Body(bga, "N13");
        Assert.True(a1.Bounds.Center.ApproximatelyEquals(new Vec3(-2.4, 2.4, BgaStandoff / 2), 1e-9), $"A1 at {a1.Bounds.Center}");
        Assert.True(n13.Bounds.Center.X > 2.3 && n13.Bounds.Center.Y < -2.3);

        // The ball keeps its full Ø0.26 (cut above its equator) and is a cap of height 0.20:
        // V = πh²(3R − h)/3.
        Assert.Equal(BgaBall, a1.Bounds.Size.X, 1e-9);
        Assert.Equal(BgaStandoff, a1.Bounds.Size.Z, 1e-9);
        const double r = BgaBall / 2, h = BgaStandoff;
        Assert.Equal(Math.PI * h * h * ((3 * r) - h) / 3, a1.MassProperties.Volume, 1e-12);
        Assert.Equal((36 * (BgaHeight - BgaSubstrateTop)) - DimpleVolume(0.50, 0.04), Body(bga, "cap").MassProperties.Volume, 1e-9);

        ComponentBodyTests.AssertExportsCleanly(bga);
    }
}
