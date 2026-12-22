using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

/// <summary>
/// Shorter examples quoted in documentation/templates: a preset adjusted to one manufacturer's
/// drawing, and the ways of placing dual-row leads. Like <see cref="DocumentationExamples"/>,
/// each region appears word for word in a document and must build clean, but these may leave
/// values to the template's defaults.
/// </summary>
internal static class DocumentationSnippets
{
    public static ComponentModel PresetOverride()
    {
        // example: PresetOverride
        // A JEDEC MS-012 SOIC-8, adjusted to one manufacturer's drawing.
        Soic soic = Soic.Narrow(8) with
        {
            Name = "SOIC-8-ACME",
            D = Dim.Range(4.80, 5.00, 4.90),
            A = Dim.Range(1.45, 1.75, 1.55),
            L = Dim.Range(0.50, 0.90, 0.70),
        };
        ComponentModel model = soic.Build();
        Console.WriteLine(model.Report.ToText());
        // end example
        return model;
    }

    public static ComponentModel OmittedPlaces()
    {
        // example: OmittedPlaces
        // A four-lead SOT-23: six places, the middle one on each side left empty.
        // Places count 1-3 down the left and 4-6 up the right; the leads left are pins 1-4.
        Sot23 sot = Sot23.Standard(6) with { Name = "SOT-23-4", Omit = [2, 5] };
        ComponentModel model = sot.Build();
        // end example
        return model;
    }

    public static ComponentModel WiderPins()
    {
        // example: WiderPins
        // An SOIC-8 whose pins 4 and 5 are wider (a fused ground lead), by pin number.
        Soic soic = Soic.Narrow(8) with { PinWidths = new Dictionary<int, Dim> { [4] = 0.60, [5] = 0.60 } };
        ComponentModel model = soic.Build();
        // end example
        return model;
    }

    public static ComponentModel ExplicitLeads()
    {
        // example: ExplicitLeads
        // SOT-723: pins 1 and 2 on the left, 0.80 apart; pin 3 opposite them, 0.32 wide.
        // Offsets are along Y from the body's centre line; a width overrides LeadWidth.
        SotFlatLead sot = SotFlatLead.Sot723() with
        {
            Leads =
            [
                new LeadPlacement(PackageSide.Left, 0.40),
                new LeadPlacement(PackageSide.Left, -0.40),
                new LeadPlacement(PackageSide.Right, 0, 0.32),
            ],
        };
        ComponentModel model = sot.Build();
        // end example
        return model;
    }

    public static ComponentModel BuildOptions()
    {
        // example: BuildOptions
        // The largest body the drawing allows, without cosmetic detail, in custom colours.
        var options = new ComponentBuildOptions(
            Variant: BuildVariant.MaxMaterial,
            Detail: DetailLevel.Simplified,
            Palette: Palette.Default with { Epoxy = Appearance.FromHex("#202020", "epoxy") });
        ComponentModel model = FlatNoLead.Qfn(32, 5, 0.5).Build(options);
        // end example
        return model;
    }

    public static ComponentModel CrystalInDrawingOrientation()
    {
        // example: CrystalInDrawingOrientation
        // A 3225 oscillator turned back to its datasheet view: pin 1 at the bottom left.
        CrystalPackage oscillator = CrystalPackage.Oscillator("3225") with { Rotation = 90 };
        ComponentModel model = oscillator.Build();
        // end example
        return model;
    }

    public static ComponentModel FormedLeadElectrolytic()
    {
        // example: FormedLeadElectrolytic
        // A ϕ5 can (bulk pitch 2.0) with its leads formed out to holes 5.0 apart, Rubycon TA style:
        // the can rests on the kinks, 2.5 above the board.
        RadialCapacitor formed = RadialCapacitor.Electrolytic(5, 11) with { FormedPitch = 5.0, Standoff = 2.5 };
        ComponentModel model = formed.Build();
        // end example
        return model;
    }

    public static ComponentModel VentedElectrolytic()
    {
        // example: VentedElectrolytic
        // A 10 × 10.2 V-chip whose drawing shows a Y-shaped vent rather than the default cross.
        AluminiumElectrolytic can = AluminiumElectrolytic.Can(10, 10.2) with { Vent = VentShape.Y, VentWidth = 0.3 };
        ComponentModel model = can.Build();
        // end example
        return model;
    }

    public static ComponentModel AntiVibrationElectrolytic()
    {
        // example: AntiVibrationElectrolytic
        // KEMET A783 MN, anti-vibration (V): a 10.3 × 10.8 plate, 10.4 high, the dummies 3.2 across (J).
        AluminiumElectrolytic can = AluminiumElectrolytic.Can(10, 10.2) with
        {
            AntiVibration = true,
            B = Dim.Range(10.6, 11.0, 10.8),
            H = Dim.Range(10.2, 10.6, 10.4),
            C = Dim.Range(11.0, 11.4, 11.2),
            DummySpan = 3.2,
        };
        ComponentModel model = can.Build();
        // end example
        return model;
    }

    public static ComponentModel WettableFlankQfn()
    {
        // example: WettableFlankQfn
        // An 8 x 8 QFN-56 with wettable flanks: each terminal's outer end step-cut 0.10 in and
        // 0.10 up, and each row's end terminals chamfered 0.17 at the inner corner.
        FlatNoLead qfn = FlatNoLead.Qfn(56, 8, 0.50) with
        {
            WettableFlankDepth = 0.10,
            WettableFlankHeight = 0.10,
            CornerChamfer = 0.17,
        };
        ComponentModel model = qfn.Build();
        // end example
        return model;
    }

    public static ComponentModel TabbedPadDfn()
    {
        // example: TabbedPadDfn
        // A 3.5 x 3.5 DFN-14 whose 2.05 pad has a tie-bar tab out to the top and bottom edges:
        // solid and 0.75 wide to 1.35 from the centre, then two 0.20 prongs to the edge with a
        // 0.35 notch between them.
        var dfn = new FlatNoLead
        {
            Kind = "DFN", D = 3.50, E = 3.50, A = 0.75,
            ND = 7, Pitch = 0.50, LeadWidth = 0.25, L = 0.40,
            Pads =
            [
                new FlatNoLeadPad(0, 0, 2.05, 2.05)
                {
                    Tabs =
                    [
                        new FlatNoLeadTab(0, 1.1875, 0.75, 0.325),
                        new FlatNoLeadTab(-0.275, 1.55, 0.20, 0.40),
                        new FlatNoLeadTab(0.275, 1.55, 0.20, 0.40),
                        new FlatNoLeadTab(0, -1.1875, 0.75, 0.325),
                        new FlatNoLeadTab(-0.275, -1.55, 0.20, 0.40),
                        new FlatNoLeadTab(0.275, -1.55, 0.20, 0.40),
                    ],
                },
            ],
        };
        ComponentModel model = dfn.Build();
        // end example
        return model;
    }

    public static ComponentModel NarrowStubSot89Five()
    {
        // example: NarrowStubSot89Five
        // A SOT-89-5 whose tab-side leads stand out 0.85 to the lead side's 1.0, and whose
        // 1.6 wide tab steps down at the body's edge to a 0.42 stub with R0.1 corners.
        Sot89 sot = Sot89.Standard() with
        {
            Name = "SOT-89-5",
            TabSideLeads = 2,
            E = 4.35,
            TabSideLeadLength = 0.85,
            TabWidth = 1.60,
            TabStubWidth = 0.42,
            TabProtrusion = 0.50,
            TabCornerRadius = 0.10,
            LeadDepth = 0.65,
        };
        ComponentModel model = sot.Build();
        // end example
        return model;
    }

    public static ComponentModel ChamferedTabD2pak()
    {
        // example: ChamferedTabD2pak
        // A five-lead D2PAK whose 8.0 wide tab narrows at 15 degrees to a 6.50 end, as on LTC's
        // DD-Pak drawings.
        PowerTabPackage ddpak = PowerTabPackage.D2pak(5) with
        {
            TabEndWidth = 6.50,
            TabChamferAngle = 15,
        };
        ComponentModel model = ddpak.Build();
        // end example
        return model;
    }

    public static ComponentModel To92Straight()
    {
        // example: To92Straight
        // A TO-92 regulator (a UA78L05 in TI's LP package) with straight leads, resting on the board.
        To92 to92 = To92.Standard();
        ComponentModel model = to92.Build();
        // end example
        return model;
    }

    public static ComponentModel OffsetGridWlcsp()
    {
        // example: OffsetGridWlcsp
        // A 2.0 x 2.0 WLCSP whose 4 x 4 grid sits off the die's centre, placed as ST draws it:
        // column 1 is 0.43 in from the left edge (F) and row A 0.37 down from the top (G).
        Bga wlcsp = Bga.Wlcsp(4, 4, 0.40, 2.0, 2.0) with
        {
            FirstColumnOffset = 0.43,
            FirstRowOffset = 0.37,
        };
        ComponentModel model = wlcsp.Build();
        // end example
        return model;
    }

    public static ComponentModel WidePlateD2pak()
    {
        // example: WidePlateD2pak
        // A five-lead D2PAK whose tab plate is 9.80 wide out of the body, as on TI's KTT, but whose
        // underside shows only 6.22 wide under it: the moulding covers the rest.
        PowerTabPackage ktt = PowerTabPackage.D2pak(5) with
        {
            TabWidth = 6.22,
            TabPlateWidth = 9.80,
            TabLength = 7.00,
        };
        ComponentModel model = ktt.Build();
        // end example
        return model;
    }

    public static ComponentModel CentreTerminalCapacitor()
    {
        // example: CentreTerminalCapacitor
        // A V-case (7343-20) polymer chip with a second cathode plate in the middle of its underside
        // (the three-terminal layout of Panasonic's SP-Cap GX-L).
        var polymer = MouldedCapacitor.Case("V", CapacitorDielectric.Polymer) with
        {
            Terminations = CapacitorTerminations.BottomOnly,
            CentreTerminalLength = 1.6,
            CentreTerminalWidth = 2.4,
        };
        ComponentModel model = polymer.Build();
        // end example
        return model;
    }

    public static ComponentModel UncoatedChipCoil()
    {
        // example: UncoatedChipCoil
        // A 1608 coil with no top coat: the flanges stand proud of four open turns.
        var coil = new WireWoundChipInductor
        {
            L = Dim.Range(1.45, 1.75, 1.60),
            W = Dim.Range(0.65, 0.95, 0.80),
            H = Dim.Range(0.65, 0.95, 0.80),
            TerminalLength = 0.30,
            CoatThickness = 0,
            Turns = 4,
        };
        ComponentModel model = coil.Build();
        // end example
        return model;
    }

    public static ComponentModel BgaBareDie()
    {
        // example: BgaBareDie
        // A flip-chip BGA with its die exposed, from the preset: 18 x 18 balls at 1.0 pitch on a
        // 19 x 19 substrate, with the die made 8 x 8.
        Bga bga = Bga.FlipChip(18, 18, 19, lid: false) with { CapD = 8.0, CapE = 8.0 };
        ComponentModel model = bga.Build();
        // end example
        return model;
    }

    public static ComponentModel BgaExplicitBalls()
    {
        // example: BgaExplicitBalls
        // A sensor with five balls where its designers put them, named by function.
        var bga = new Bga
        {
            D = 2.0, E = 2.5, A = 0.90, A1 = 0.20, BallDiameter = 0.30,
            Balls =
            [
                new BgaBall("VDD", -0.80, 0.60), new BgaBall("SDA", 0, 0.60), new BgaBall("SCL", 0.80, 0.60),
                new BgaBall("GND", -0.80, -0.60), new BgaBall("INT", 0.80, -0.60),
            ],
        };
        ComponentModel model = bga.Build();
        // end example
        return model;
    }

    public static ComponentModel RadialLeft()
    {
        // example: RadialLeft
        // A tall 10 x 20 capacitor laid down to the left of its holes to clear an enclosure lid.
        RadialCapacitor capacitor = RadialCapacitor.Electrolytic(10, 20, RadialMounting.Left);
        ComponentModel model = capacitor.Build();
        // end example
        return model;
    }

    public static ComponentModel Led3528()
    {
        // example: Led3528
        // A PLCC-2 3528 with a clear fill: a coloured indicator LED.
        PlccLed led = PlccLed.Standard("3528") with { Fill = LedFill.Clear };
        ComponentModel model = led.Build();
        // end example
        return model;
    }

    public static ComponentModel ChipLedPreset()
    {
        // example: ChipLedPreset
        // A diffused 0805 chip LED.
        ChipLed led = ChipLed.Standard("0805") with { Fill = LedFill.Diffused };
        ComponentModel model = led.Build();
        // end example
        return model;
    }

    public static ComponentModel ProudPadSop()
    {
        // example: ProudPadSop
        // A TSSOP-20 with a 4.2 x 3.0 exposed pad that stands proud of the moulding, down on the
        // seating plane.
        Sop sop = Sop.Tssop(20) with { Kind = "HTSSOP", D2 = 4.2, E2 = 3.0, PadStandoff = 0 };
        ComponentModel model = sop.Build();
        // end example
        return model;
    }

    public static ComponentModel BevelledSo8()
    {
        // example: BevelledSo8
        // NXP's SO8 (SOT96-1): pin 1 marked by a 0.25 bevel along the top edge over pins 1-4,
        // with no dot.
        Soic soic = Soic.Narrow(8) with { Pin1Bevel = 0.25, Pin1 = Pin1Mark.None };
        ComponentModel model = soic.Build();
        // end example
        return model;
    }

    public static ComponentModel NotchedSoic16W()
    {
        // example: NotchedSoic16W
        // Allegro's SOIC-16W (MA/LA package): pin 1 marked by an R0.76 half-round notch in the
        // end over pin 1, with no dot.
        Soic soic = Soic.Wide(16) with { NotchDiameter = 1.52, Pin1 = Pin1Mark.None };
        ComponentModel model = soic.Build();
        // end example
        return model;
    }

    public static ComponentModel CotoRelay()
    {
        // example: CotoRelay
        // A Coto-style reed relay: leads 1.2 wide where they leave the body, narrowing to a 0.5
        // foot; the moulding drafted 10° above the leads and 2° below.
        Soic relay = Soic.Narrow(8) with
        {
            D = 9.6, E1 = 6.4, E = 9.4, A = 3.6, A1 = 0.2,
            Pitch = 2.54, LeadWidth = 0.5, ShoulderWidth = 1.2, LeadThickness = 0.25, L = 0.8,
            ExitHeight = 1.3, Draft = 10, DraftBelow = 2,
        };
        ComponentModel model = relay.Build();
        // end example
        return model;
    }

    public static ComponentModel SlopedLeadCoupler()
    {
        // example: SlopedLeadCoupler
        // A four-pin photocoupler with Toshiba's LF4 lead form: the leads drop at 45° from the
        // body's side to the foot, rather than bending straight down.
        Soic coupler = Soic.Narrow(8) with
        {
            PinsPerSide = 2, D = 4.58, E1 = 6.4, E = 11.0, A = 3.8, A1 = 0.2,
            Pitch = 2.54, LeadWidth = 0.5, ShoulderWidth = 1.2, LeadThickness = 0.25, L = 0.6,
            ExitHeight = 1.9, LeadAngle = 45,
        };
        ComponentModel model = coupler.Build();
        // end example
        return model;
    }

    public static ComponentModel SplayedDip4()
    {
        // example: SplayedDip4
        // A four-pin photocoupler with Toshiba's wide lead form: the leads bend down 7.62 apart and
        // splay out to rows 10.16 apart at the board.
        Dip coupler = Dip.Standard(8) with { PinsPerSide = 2, D = 4.58, SplayedRowSpacing = 10.16 };
        ComponentModel model = coupler.Build();
        // end example
        return model;
    }

    public static ComponentModel BevelledDip4()
    {
        // example: BevelledDip4
        // A four-pin DIP marked by a 0.4 bevel along the top edge over pins 1 and 2, with no notch.
        Dip dip = Dip.Standard(8) with { PinsPerSide = 2, D = 4.58, Pin1Bevel = 0.4, NotchDiameter = 0 };
        ComponentModel model = dip.Build();
        // end example
        return model;
    }

    public static ComponentModel WindowFbga96()
    {
        // example: WindowFbga96
        // A x16 DRAM in a window (board-on-chip) FBGA: 16 rows of 9 at 0.8 pitch with the middle
        // three columns empty, and a 1.8-wide encapsulant strip 0.155 proud under the substrate's slot.
        Bga dram = new()
        {
            Name = "FBGA-96",
            D = 13.0, E = 7.5, A = 1.2, A1 = 0.35, BallDiameter = 0.45,
            Pitch = 0.8, Rows = 16, Columns = 9, Omit = ["A4:T6"],
            UndersideStripWidth = 1.8, UndersideStripHeight = 0.155,
        };
        ComponentModel model = dram.Build();
        // end example
        return model;
    }

    public static ComponentModel FlangedLidFcbga()
    {
        // example: FlangedLidFcbga
        // A 19 x 19 flip-chip BGA whose heat spreader has a stepped flange: 20 x 20 with 1.5
        // corners, 0.5 thick, under a raised 15 x 15 top.
        Bga fcbga = Bga.FlipChip(19, 19, 21) with
        {
            CapD = 20.0, CapE = 20.0, CapCornerRadius = 1.5,
            LidFlangeThickness = 0.5, LidTopD = 15.0, LidTopE = 15.0,
        };
        ComponentModel model = fcbga.Build();
        // end example
        return model;
    }

    public static ComponentModel AllianceSoj28()
    {
        // example: AllianceSoj28
        // Alliance's 28-pin SOJ (300 mil) from its drawing, in inches converted: E2 over the leads
        // is the template's E, and the drawing's E (between the J's inner legs) its JSpan.
        Soj soj = Soj.Standard(28) with
        {
            D = Dim.Range(18.29, 18.54), E1 = Dim.Range(7.49, 7.75), E = Dim.Range(8.38, 8.64), JSpan = Dim.Range(6.48, 6.99),
            A = Dim.Range(3.25, 3.76), A1 = 0.97, LeadWidth = Dim.Range(0.41, 0.51), ShoulderWidth = Dim.Range(0.66, 0.81),
            LeadThickness = Dim.Range(0.18, 0.25),
        };
        ComponentModel model = soj.Build();
        // end example
        return model;
    }

    public static ComponentModel TiNdv0003H()
    {
        // example: TiNdv0003H
        // TI's NDV0003H (TO-46) for the LM134H. The drawing's bottom view has pin 2 above pins 1
        // and 3; seen from above it is below them, where the template puts it.
        ToCan can = ToCan.To46() with
        {
            Name = "NDV0003H",
            CanDiameter = Dim.Range(4.55, 4.95), FlangeDiameter = Dim.Range(5.32, 5.56), A = Dim.Range(2.41, 2.67, 2.54),
            LeadDiameter = Dim.Range(0.407, 0.483), L = 12.7, TabWidth = Dim.Range(0.92, 1.16), TabLength = Dim.Range(0.72, 1.22),
        };
        ComponentModel model = can.Build();
        // end example
        return model;
    }

    public static ComponentModel BelFuse2410()
    {
        // example: BelFuse2410
        // Bel 0680L (2410): a square ceramic block, its ends plated back 1.50 along every side.
        ChipPassive fuse = ChipPassive.SquareFuse("2410") with { Name = "BEL 0680L" };
        ComponentModel model = fuse.Build();
        // end example
        return model;
    }

    public static ComponentModel TiFk20()
    {
        // example: TiFk20
        // TI's 20-terminal "FK" leadless ceramic chip carrier (JEDEC MS-004): 8.89 square, 2.03
        // high at most, five castellated terminals a side at 1.27, under a gold lid.
        Lccc fk = Lccc.Standard(20) with { Name = "FK0020A" };
        ComponentModel model = fk.Build();
        // end example
        return model;
    }

    public static ComponentModel TiCfpW14()
    {
        // example: TiCfpW14
        // TI's 14-lead ceramic flatpack "W" (4040180) as supplied: the leads straight out of the
        // sides in the air, 1.27 apart, the pin-1 end marked by a notch in the cap.
        Cfp cfp = Cfp.W14();
        ComponentModel model = cfp.Build();
        // end example
        return model;
    }

    public static ComponentModel FormedCfpW14()
    {
        // example: FormedCfpW14
        // The same flatpack with its leads formed down to the board: a 10.0 span and 0.8 feet.
        Cfp cfp = Cfp.W14() with { Form = LeadForm.GullWing, E = 10.0, L = 0.8 };
        ComponentModel model = cfp.Build();
        // end example
        return model;
    }

    public static ComponentModel TiNfgPdip16()
    {
        // example: TiNfgPdip16
        // TI's NFG0016E PDIP-16 (National N16E), inches converted: shoulders .060 wide, but the
        // four end leads' .039 (a vendor option on the drawing).
        Dip dip = Dip.Standard(16) with
        {
            D = Dim.Range(18.92, 19.18, 19.05), E1 = Dim.Range(6.10, 6.60, 6.35), A2 = 3.30, A1 = 0.38,
            LeadWidth = Dim.Range(0.38, 0.56, 0.46), ShoulderWidth = 1.52, EndShoulderWidth = 0.99,
            LeadThickness = Dim.Range(0.20, 0.30, 0.25), L = Dim.Range(3.18, 3.43, 3.30),
        };
        ComponentModel model = dip.Build();
        // end example
        return model;
    }

    public static ComponentModel MaximTsoc6()
    {
        // example: MaximTsoc6
        // ADI (Maxim) 6L TSOC, 21-0382 Rev E variation A: the leads leave the sides level, bend
        // down at the 4.29 span and in under the body to 0.81 feet. The lead's top leaves the
        // body 1.016 up (0.889-1.143), so its centre line 0.09 lower.
        Soj tsoc = new Soj
        {
            Form = LeadForm.FormedUnder, PinsPerSide = 3, Pitch = 1.27,
            D = 3.94, E1 = 3.76, A = 1.40, E = 4.29, L = 0.81, LeadWidth = 0.43, LeadThickness = 0.18,
            A1 = 0.192, ExitHeight = 0.926, BendRadius = 0.20, CornerRadius = 0.25,
        };
        ComponentModel model = tsoc.Build();
        // end example
        return model;
    }

    public static ComponentModel PowerDi5()
    {
        // example: PowerDi5
        // Diodes' PowerDI5: two leads on the left, a wide tab on the right, and an off-centre
        // exposed pad that is one piece with the tab. The drawing's L (0.85) is measured from the
        // lead's tip; 0.57 of that stands out, so each lead runs 0.28 in under the moulding.
        var pdi = new SotFlatLead
        {
            Kind = "PowerDI5",
            Leads = [new(PackageSide.Left, 0.92), new(PackageSide.Left, -0.92), new(PackageSide.Right, 0, 1.78)],
            D = 3.966, E1 = 5.37, E = 6.51, A = 1.10, Draft = 10,
            Pitch = 1.84, LeadWidth = 0.89, LeadThickness = 0.381, L = 0.28,
            E2 = 3.55, D2 = 3.05, PadX = 0.63, PadJoins = [3],
        };
        ComponentModel model = pdi.Build();
        // end example
        return model;
    }

    public static ComponentModel RgbPlccLens()
    {
        // example: RgbPlccLens
        // A 5050 RGB LED: a diffused lens striped red, green and blue from left to right.
        PlccLed led = PlccLed.Standard("5050") with
        {
            Fill = LedFill.Diffused,
            Emitters = [LedColour.Red, LedColour.Green, LedColour.Blue],
        };
        ComponentModel model = led.Build();
        // end example
        return model;
    }

    public static ComponentModel AmberChipLed()
    {
        // example: AmberChipLed
        // An amber 0603 chip LED: its clear lens takes a translucent amber tint.
        ChipLed led = ChipLed.Standard("0603") with { Emitters = [LedColour.Amber] };
        ComponentModel model = led.Build();
        // end example
        return model;
    }

    public static Part HandBuiltLens()
    {
        // example: HandBuiltLens
        // A hand-built body's lens, banded by the same rule as the templates': a red and green
        // dome 3.0 long, with a white body under it.
        Solid dome = Feature.Extrude(
            Profile.Begin(new Vec2(1.5, 0)).ArcThrough(new Vec2(0, 1.0), new Vec2(-1.5, 0)).Close(),
            Workplane.XZ, 2.0, new ExtrudeOptions(Name: "lens")).Translated(new Vec3(0, 1.0, 0));
        Part part = new Part("BICOLOUR-DOME")
            .Add("body", Primitives.Box(new Vec3(-1.5, -1.0, -0.5), new Vec3(1.5, 1.0, 0)), Palette.Default.LedHousing);
        foreach (LensBand band in LedLensBands.Split(dome, [LedColour.Red, LedColour.Green], LedFill.Clear))
        {
            part = part.Add(band.Name, band.Solid, band.Appearance);
        }
        // end example
        return part;
    }

    public static ComponentModel CappedPillarWlcsp()
    {
        // example: CappedPillarWlcsp
        // A four-pillar wafer-level part whose 0.165 pillars stand on solder caps 0.03 high and
        // 0.18 across, the caps on the board and the pillars rising from them to A1.
        var bga = new Bga
        {
            Construction = BgaConstruction.WaferLevel,
            D = 0.70, E = 0.70, A = 0.40, A1 = 0.085,
            TerminalShape = BgaTerminalShape.Pillar, BallDiameter = 0.165, PillarCornerRadius = 0.025,
            PillarCapHeight = 0.03, PillarCapDiameter = 0.18,
            Pitch = 0.35, Rows = 2, Columns = 2,
        };
        ComponentModel model = bga.Build();
        // end example
        return model;
    }

    public static ComponentModel BaseMarkedDivider()
    {
        // example: BaseMarkedDivider
        // A castellated splitter marked, as MACOM draws the MAPD-011007, by a dot on the laminate's
        // underside beside pin 6.
        var divider = new RfTransformer
        {
            D = 4.35, E = 4.21, A = 2.95,
            TerminalStyle = RfTerminalStyle.Castellated,
            Pitch = 1.27, Clockwise = true,
            TerminalWidth = 0.76, TerminalLength = 0.90,
            BaseColour = new Appearance(0.24, 0.56, 0.23, "laminate"),
            Core = RfCoreShape.Ring,
            Pin1 = Pin1Mark.Dot,
            Pin1Surface = RfPin1Surface.BaseUnderside,
            Pin1At = new Vec2(0.95, -1.27),
        };
        ComponentModel model = divider.Build();
        // end example
        return model;
    }

    public static ComponentModel PunchedVqfn20()
    {
        // example: PunchedVqfn20
        // A punched VQFN-20, 4 × 4 at 0.5 pitch, its body's corners chamfered 0.3 in plan, as TI
        // draws its RTK package.
        FlatNoLead qfn = FlatNoLead.Qfn(20, 4.0, 0.5) with { Kind = "VQFN", BodyChamfer = 0.3 };
        ComponentModel model = qfn.Build();
        // end example
        return model;
    }

    public static ComponentModel RoundedEndUdfn6()
    {
        // example: RoundedEndUdfn6
        // A 2 × 2 UDFN-6 whose terminals 2 to 6 have rounded inner ends and pin 1, square, marks
        // the pin-1 end, as on ST's drawings.
        FlatNoLeadTerminal Left(double y) => new(PackageSide.Left, -0.8, y, 0.4, 0.3);
        FlatNoLeadTerminal Right(double y) => new(PackageSide.Right, 0.8, y, 0.4, 0.3) { RoundedEnd = true };
        var udfn = new FlatNoLead
        {
            Kind = "UDFN",
            D = 2.0, E = 2.0, A = 0.55, A3 = 0.15,
            Terminals =
            [
                Left(0.65),
                Left(0) with { RoundedEnd = true },
                Left(-0.65) with { RoundedEnd = true },
                Right(-0.65), Right(0), Right(0.65),
            ],
            D2 = 1.4, E2 = 0.8,
        };
        ComponentModel model = udfn.Build();
        // end example
        return model;
    }

    public static ComponentModel SideMarkWlcsp()
    {
        // example: SideMarkWlcsp
        // An eight-ball wafer-level part whose dot sits on the left edge, level with row C, rather
        // than in the A1 corner.
        var bga = new Bga
        {
            Construction = BgaConstruction.WaferLevel,
            D = 1.55, E = 0.95, A = 0.50, A1 = 0.17, BallDiameter = 0.25,
            Pitch = 0.40, Rows = 4, Columns = 2,
            Pin1Diameter = 0.12,
            Pin1At = new Vec2(-0.33, -0.20),
        };
        ComponentModel model = bga.Build();
        // end example
        return model;
    }

    public static ComponentModel RoundedChipArray()
    {
        // example: RoundedChipArray
        // A ceramic array with the fired ceramic's edge break, as on TDK's multilayer HHM parts:
        // every edge rounded 0.08, the terminations' plating following the round.
        var array = new ChipArray
        {
            PinsPerSide = 4,
            D = 2.0, E = 1.25, A = 0.6,
            Pitch = 0.50, LeadWidth = 0.30, L = 0.30,
            EdgeRound = 0.08,
        };
        ComponentModel model = array.Build();
        // end example
        return model;
    }

    public static ComponentModel ChipArrayWideEnds()
    {
        // example: ChipArrayWideEnds
        var array = new ChipArray
        {
            Style = ChipArrayStyle.Convex,
            PinsPerSide = 4,
            D = Dim.Range(1.90, 2.10, 2.00),
            E = Dim.Range(0.90, 1.10, 1.00),
            A = Dim.Range(0.35, 0.45, 0.40),
            Pitch = 0.50,
            LeadWidth = 0.30,
            EndLeadWidth = 0.40,
            L = 0.30,
            TopLength = 0.20,
        };
        ComponentModel model = array.Build();
        // end example
        return model;
    }

    public static ComponentModel ChipArrayFlushEnds()
    {
        // example: ChipArrayFlushEnds
        var array = new ChipArray
        {
            PinsPerSide = 2,
            D = 1.00,
            E = 1.00,
            A = 0.35,
            Pitch = 0.65,
            LeadWidth = 0.40,
            L = 0.25,
        };
        ComponentModel model = array.Build();
        // end example
        return model;
    }

    public static ComponentModel BandedDfn()
    {
        // example: BandedDfn
        // A 1.0 x 0.6 two-terminal DFN diode, cathode (pin 1) on the left, marked with a band.
        var diode = new FlatNoLead
        {
            Kind = "DFN",
            E = 1.0,
            D = 0.6,
            A = 0.4,
            ND = 1,
            Pitch = 0.5,
            LeadWidth = 0.4,
            L = 0.3,
            Pin1 = Pin1Mark.Band,
            Pin1BandWidth = 0.15,
        };
        ComponentModel model = diode.Build();
        // end example
        return model;
    }

    public static ComponentModel SmallTopFlangeDrum()
    {
        // example: SmallTopFlangeDrum
        // An ASPI-0315FS-style drum: a 2.6 square top flange on a 3.0 square bottom one, its
        // corners notched 0.4 for the wire.
        var aspi = new WireWoundInductor
        {
            Style = InductorStyle.SemiShielded,
            L = 3.0, W = 3.0, H = 1.5,
            TerminalWidth = 1.0, TerminalLength = 0.7,
            BaseHeight = 0.45, TopFlangeHeight = 0.33,
            TopFlangeLength = 2.6, TopFlangeWidth = 2.6,
            CornerNotchWidth = 0.4, CornerNotchFlanges = CornerNotchFlanges.Top,
        };
        ComponentModel model = aspi.Build();
        // end example
        return model;
    }

    public static ComponentModel Smpc()
    {
        // example: Smpc
        // A TO-277A (SMPC) style rectifier: two anode leads on the left, the cathode lead on the
        // right. The cathode pad joins it; a tie bar along the far end is one piece with the pad,
        // and its ears run out through the long sides past the moulding.
        var smpc = new SotFlatLead
        {
            Name = "TO-277A",
            Kind = "SMPC",
            Leads = [new(PackageSide.Left, 1.0), new(PackageSide.Left, -1.0), new(PackageSide.Right, 0, 3.0)],
            D = 6.0,
            E1 = 4.4,
            E = 4.8,
            A = 1.1,
            Pitch = 2.0,
            LeadWidth = 0.8,
            LeadThickness = 0.25,
            L = 0.6,
            Pads =
            [
                new FlatLeadPad(0.6, 0, 2.8, 4.6) { Joins = [3] },
                new FlatLeadPad(1.2, 0, 0.4, 5.6)
                {
                    Tabs = [new FlatNoLeadTab(1.2, 2.95, 0.4, 0.3), new FlatNoLeadTab(1.2, -2.95, 0.4, 0.3)],
                },
            ],
        };
        ComponentModel model = smpc.Build();
        // end example
        return model;
    }

    public static ComponentModel TopCooledDfn()
    {
        // example: TopCooledDfn
        // A top-cooled 8-lead 6 x 5 DFN (onsemi Dual Cool style): a 3.8 x 4.2 drain clip exposed on the
        // top, flush with the moulding, its corners rounded 0.2.
        FlatNoLead dfn = FlatNoLead.Dfn(8, 5.0, 6.0, 0.95) with
        {
            TopPads = [new TopPad(0, 0.2, 3.8, 4.2) { CornerRadius = 0.2 }],
            Pin1 = Pin1Mark.None,
        };
        ComponentModel model = dfn.Build();
        // end example
        return model;
    }

    public static ComponentModel HsofComb()
    {
        // example: HsofComb
        // An HSOF-style power MOSFET: the seven source leads stand out only 0.60, each 1.80 long
        // from its tip, and stay apart for 1.15 from the tips. Beyond the slots the comb joins them
        // under the moulding, exposed only on the underside. The drain pad joins the right tab.
        var hsof = new SotFlatLead
        {
            Name = "HSOF-8",
            Kind = "HSOF",
            Leads =
            [
                .. new[] { 4.20, 3.00, 1.80, 0.60, -0.60, -1.80, -3.00, -4.20 }.Select(y => new LeadPlacement(PackageSide.Left, y)),
                new(PackageSide.Right, 0, 8.00),
            ],
            D = 10.38,
            E1 = 9.90,
            E = 11.10,
            A = 2.30,
            Pitch = 1.20,
            LeadWidth = 0.80,
            LeadThickness = 0.50,
            L = 1.20,
            LeadCombs = [new LeadComb([2, 3, 4, 5, 6, 7, 8]) { SlotLength = 1.15 }],
            E2 = 6.75,
            D2 = 8.00,
            PadX = 0.375,
            PadY = 0,
            PadJoins = [9],
        };
        ComponentModel model = hsof.Build();
        // end example
        return model;
    }

    public static ComponentModel DipPreset()
    {
        // example: DipPreset
        // A 16-lead 300-mil PDIP (a CD4046BE, say), from the JEDEC preset.
        Dip dip = Dip.Standard(16) with { Name = "PDIP-16" };
        ComponentModel model = dip.Build();
        // end example
        return model;
    }

    public static ComponentModel DipOmitted()
    {
        // example: DipOmitted
        // A DIP-8 with place 6 empty, as offline switchers keep their drain clear: the leads keep
        // their place numbers, 1-5, 7 and 8.
        Dip dip = Dip.Standard(8) with { Name = "PDIP-8B", Omit = [6] };
        ComponentModel model = dip.Build();
        // end example
        return model;
    }

    public static ComponentModel PinHeaderSingle()
    {
        // example: PinHeaderSingle
        // A 1 × 10 vertical through-hole header, everything else the 2.54 mm defaults.
        var header = new PinHeader { PinsPerRow = 10 };
        ComponentModel model = header.Build();
        // end example
        return model;
    }

    public static ComponentModel PinHeaderRightAngle()
    {
        // example: PinHeaderRightAngle
        // A 2 × 4 right-angle header, as Würth's 61300821021.
        var header = new PinHeader { Style = HeaderStyle.RightAngle, Rows = 2, PinsPerRow = 4 };
        ComponentModel model = header.Build();
        // end example
        return model;
    }

    public static ComponentModel PinHeaderSmd()
    {
        // example: PinHeaderSmd
        // A 1 × 8 surface-mount header: the feet alternate sides, pin 1's toward +Y.
        var header = new PinHeader { Mount = HeaderMount.SurfaceMount, PinsPerRow = 8 };
        ComponentModel model = header.Build();
        // end example
        return model;
    }

    public static ComponentModel PinHeaderSmdDual()
    {
        // example: PinHeaderSmdDual
        // A 2 × 5 surface-mount header: each row's feet run outward.
        var header = new PinHeader { Mount = HeaderMount.SurfaceMount, Rows = 2, PinsPerRow = 5 };
        ComponentModel model = header.Build();
        // end example
        return model;
    }

    public static ComponentModel PlatedCapCapacitor()
    {
        // example: PlatedCapCapacitor
        // Vishay T54 case EE: a moulded block between two MLCC-style plated caps.
        var polymer = new MouldedCapacitor
        {
            Dielectric = CapacitorDielectric.Polymer,
            Terminations = CapacitorTerminations.PlatedCap,
            CaseCode = "7343-43",
            L = 7.3, W = 4.3, H = 4.3, S = 1.3,
        };
        ComponentModel model = polymer.Build();
        // end example
        return model;
    }

    public static ComponentModel StackedM2()
    {
        // example: StackedM2
        // Vishay T54 M2 (8060-45): two plain M1 chips stacked between the frames.
        var stack = new StackedCapacitor
        {
            L = 8.0, W = 6.0, H = 4.5, F = 4.5, S = 2.2,
            Rows = 2, Chips = StackedChip.Plain,
        };
        ComponentModel model = stack.Build();
        // end example
        return model;
    }

    public static ComponentModel CommonModeChoke()
    {
        // example: CommonModeChoke
        // A 2012 (0805) common-mode choke with a top plate; the terminals flush with the sides.
        var choke = new FourTerminalChipCoil
        {
            L = 2.0, W = 1.2, H = 1.2, F = 0.45, TerminalWidth = 0.3, PlateThickness = 0.3,
        };
        ComponentModel model = choke.Build();
        // end example
        return model;
    }

    public static ComponentModel PinHeaderSmdRightAngle()
    {
        // example: PinHeaderSmdRightAngle
        // A 2 × 5 surface-mount right-angle header (as Samtec TSM -DH): the posts level, the
        // insulator on the board, each leg bent down onto a foot.
        var header = new PinHeader
        {
            Mount = HeaderMount.SurfaceMount, Style = HeaderStyle.RightAngle, Rows = 2, PinsPerRow = 5,
        };
        ComponentModel model = header.Build();
        // end example
        return model;
    }

    public static ComponentModel PinHeaderTwoFinish()
    {
        // example: PinHeaderTwoFinish
        // A 2 × 5 header plated gold where it mates and tin on its tails, as Harwin's are.
        var header = new PinHeader
        {
            Rows = 2, PinsPerRow = 5,
            MatingColour = Palette.Default.Gold, TailColour = Palette.Default.Tin,
        };
        ComponentModel model = header.Build();
        // end example
        return model;
    }

    public static ComponentModel PinHeaderFeetAway()
    {
        // example: PinHeaderFeetAway
        // A 2 × 5 2.00 mm right-angle surface-mount header with both rows' feet running away from
        // the insulator (as Harwin M22-543).
        var header = new PinHeader
        {
            Mount = HeaderMount.SurfaceMount, Style = HeaderStyle.RightAngle, Rows = 2, PinsPerRow = 5,
            Pitch = 2.0, PinSize = 0.5, FootLength = 1.0,
            FootDirections = [HeaderFootDirection.NegativeY, HeaderFootDirection.NegativeY],
        };
        ComponentModel model = header.Build();
        // end example
        return model;
    }

    public static ComponentModel PinHeaderOneSidedFeet()
    {
        // example: PinHeaderOneSidedFeet
        // A 1 × 6 vertical surface-mount header with all its feet on one side.
        var header = new PinHeader
        {
            Mount = HeaderMount.SurfaceMount, PinsPerRow = 6,
            FootDirections = [HeaderFootDirection.NegativeY],
        };
        ComponentModel model = header.Build();
        // end example
        return model;
    }

    public static ComponentModel PinHeaderSmdRightAngleSingle()
    {
        // example: PinHeaderSmdRightAngleSingle
        // A 1 × 4 right-angle surface-mount header: its feet run away from the insulator.
        var header = new PinHeader { Mount = HeaderMount.SurfaceMount, Style = HeaderStyle.RightAngle, PinsPerRow = 4 };
        ComponentModel model = header.Build();
        // end example
        return model;
    }

    public static ComponentModel PinHeaderPegs()
    {
        // example: PinHeaderPegs
        // A 2 × 6 2.00 mm surface-mount header located by two pegs between its rows, each ø1.0,
        // reaching 1.5 below the insulator, their ends chamfered 0.2.
        var header = new PinHeader
        {
            Mount = HeaderMount.SurfaceMount, Rows = 2, PinsPerRow = 6, Pitch = 2.0, PinSize = 0.5,
            Pegs = [new HeaderPeg(-4.0, 0, 1.0, 1.5, 0.2), new HeaderPeg(4.0, 0, 1.0, 1.5, 0.2)],
        };
        ComponentModel model = header.Build();
        // end example
        return model;
    }

    public static ComponentModel PinHeaderBentFeet()
    {
        // example: PinHeaderBentFeet
        // A 1 × 6 surface-mount header whose posts turn into their feet round a 0.6 radius, the
        // insulator standing above the bends.
        var header = new PinHeader { Mount = HeaderMount.SurfaceMount, PinsPerRow = 6, FootBendRadius = 0.6 };
        ComponentModel model = header.Build();
        // end example
        return model;
    }

    public static ComponentModel To220Standard()
    {
        // example: To220Standard
        // A plain three-lead TO-220 (JEDEC TO-220AB) at typical sizes, its leads straight down.
        To220 to220 = To220.Standard();
        ComponentModel model = to220.Build();
        // end example
        return model;
    }

    public static ComponentModel TiNdhTo220()
    {
        // example: TiNdhTo220
        // TI's NDH0005D (LM2596T): pins 1, 3 and 5 jogged forward to a row 8.24–8.70 from the
        // tab's back, pins 2 and 4 to one 4.47 from it.
        To220 to220 = To220.TiNdh();
        ComponentModel model = to220.Build();
        // end example
        return model;
    }

    public static ComponentModel StaggeredTo220()
    {
        // example: StaggeredTo220
        // A five-lead TO-220 at 1.70: the odd pins jogged 5.0 forward over a 2.0 drop starting
        // 3.0 below the body, the even pins straight down.
        var to220 = new To220
        {
            Places = 5, Pitch = 1.70, LeadOffset = 2.5, JogStart = 3.0, JogLength = 2.0, BendRadius = 0.5,
            Rows = [new TabLeadRow { Offset = 7.5 }, new TabLeadRow()],
        };
        ComponentModel model = to220.Build();
        // end example
        return model;
    }

    public static ComponentModel TiNebTo220()
    {
        // example: TiNebTo220
        // TI's NEB0005E lying on its tab: pins 1, 3 and 5 bent down 2.36 from the body, pins 2
        // and 4 6.48 from it, 4.70–5.46 through the board.
        To220 to220 = To220.TiNebE();
        ComponentModel model = to220.Build();
        // end example
        return model;
    }

    public static ComponentModel PinHeaderMixed()
    {
        // example: PinHeaderMixed
        // A 3 × 5 header (as Samtec TSM -TM): the outer rows surface mount, the middle row through-hole.
        var header = new PinHeader
        {
            Rows = 3, PinsPerRow = 5,
            RowMounts = [HeaderMount.SurfaceMount, HeaderMount.ThroughHole, HeaderMount.SurfaceMount],
        };
        ComponentModel model = header.Build();
        // end example
        return model;
    }

    public static ComponentModel LiddedQfn()
    {
        // example: LiddedQfn
        // A stepped 3 × 3 QFN-12 (as MACOM's AQFN-12): a base 0.52 thick, the full 3.00 square,
        // under a drafted lid 2.70 square at its top, 1.10 overall.
        FlatNoLead qfn = FlatNoLead.Qfn(12, 3.0, 0.5, pad: 1.5) with
        {
            A = 1.10, BaseHeight = 0.52, LidD = 2.70, LidE = 2.70,
        };
        ComponentModel model = qfn.Build();
        // end example
        return model;
    }

    public static ComponentModel ChamferedLidQfn()
    {
        // example: ChamferedLidQfn
        // A punched 3 × 3 QFN-12 with its corners chamfered 0.3, under a drafted lid 2.70 square
        // at its top: the lid's corners are chamfered to keep clear of the base's.
        FlatNoLead qfn = FlatNoLead.Qfn(12, 3.0, 0.5, pad: 1.5) with
        {
            A = 1.10, BaseHeight = 0.52, LidD = 2.70, LidE = 2.70, LidDraft = 10, BodyChamfer = 0.3,
        };
        ComponentModel model = qfn.Build();
        // end example
        return model;
    }

    public static ComponentModel MarkedChipArray()
    {
        // example: MarkedChipArray
        // A four-element 0603 convex array, a square printed at pin 1's corner of the overcoat.
        ChipArray array = ChipArray.Quad("0603") with { Pin1 = Pin1Mark.Square, Pin1Size = 0.3 };
        ComponentModel model = array.Build();
        // end example
        return model;
    }

    public static ComponentModel RoundedDfn()
    {
        // example: RoundedDfn
        // An 8-lead 3 × 2 LFCSP (as ADI's ADL5350), its moulding's top perimeter rounded 0.1.
        FlatNoLead dfn = FlatNoLead.Dfn(8, 3.0, 2.0, 0.5) with { A = 0.85, TopRound = 0.1 };
        ComponentModel model = dfn.Build();
        // end example
        return model;
    }

    public static ComponentModel UnequalStandOuts()
    {
        // example: UnequalStandOuts
        // A TO-277-style power diode (E1 5.91, E 6.50, as onsemi's CASE 340BQ): the two anodes stand
        // out 0.35, the wide cathode tab 0.25 and runs 1.4 in under the body. Its other sizes are illustrative.
        var diode = new SotFlatLead
        {
            Kind = "TO-277",
            D = 4.6, E1 = 5.91, E = 6.50, A = 1.1, LeadThickness = 0.25, L = 0.5, LeadWidth = 0.9,
            Leads =
            [
                new(PackageSide.Left, 1.0) { StandOut = 0.35 },
                new(PackageSide.Left, -1.0) { StandOut = 0.35 },
                new(PackageSide.Right, 0, 3.4) { StandOut = 0.25, L = 1.4 },
            ],
        };
        ComponentModel model = diode.Build();
        // end example
        return model;
    }

    public static ComponentModel RoundedHolderElectrolytic()
    {
        // example: RoundedHolderElectrolytic
        // A 10 × 10.2 anti-vibration can (as Nichicon UCM -AV), its holder posts' outer corners and
        // top edges rounded 0.2 (the corners 0.6).
        AluminiumElectrolytic can = AluminiumElectrolytic.Can(10, 10.2) with { AntiVibration = true, HolderRound = 0.2 };
        ComponentModel model = can.Build();
        // end example
        return model;
    }

    public static ComponentModel NumberedByPlace()
    {
        // example: NumberedByPlace
        // An SO-16 with places 11 to 14 empty (as Broadcom's ASSR-601J): the twelve leads keep their
        // places' numbers, 1 to 10, 15 and 16, and pin 15 is wider.
        Soic so = Soic.Wide(16) with
        {
            Omit = [11, 12, 13, 14],
            NumberByPlace = true,
            PinWidths = new Dictionary<int, Dim> { [15] = 0.60 },
        };
        ComponentModel model = so.Build();
        // end example
        return model;
    }

    public static ComponentModel RoundMicroX()
    {
        // example: RoundMicroX
        // A round Micro-X body 2.0 across, its four leads 0.5 wide and 5.0 over the tips.
        var part = new MicroX
        {
            BodyShape = MicroXBody.Round,
            BodyAcross = 2.0, A = 1.2, LeadSpan = 5.0, LeadWidth = 0.5, LeadThickness = 0.1,
        };
        ComponentModel model = part.Build();
        // end example
        return model;
    }

    public static ComponentModel MidSideMarkLga()
    {
        // example: MidSideMarkLga
        // A 4.0 × 2.0 LGA whose pin-1 dot sits in the middle of its left (short) side, as on a
        // Xinger coupler, rather than in the corner.
        var lga = new Lga
        {
            E = 4.0, D = 2.0, A = 0.9,
            Lands =
            [
                new LgaLand("1", -1.4, 0.6, 0.5, 0.5),
                new LgaLand("2", -1.4, -0.6, 0.5, 0.5),
                new LgaLand("3", 1.4, -0.6, 0.5, 0.5),
                new LgaLand("4", 1.4, 0.6, 0.5, 0.5),
            ],
            Pin1At = new Vec2(-1.7, 0),
        };
        ComponentModel model = lga.Build();
        // end example
        return model;
    }

    public static ComponentModel RfTransformerOutline()
    {
        // example: RfTransformerOutline
        // A 3.81 × 3.81 × 3.81 core-and-wire transformer from its outline alone: six folded leads
        // at 1.27 pitch, a binocular core, the rest left to the template.
        var part = new RfTransformer { D = 3.81, E = 3.81, A = 3.81, Pitch = 1.27, TerminalWidth = 0.64 };
        ComponentModel model = part.Build();
        // end example
        return model;
    }

    public static ComponentModel TopHatTransformer()
    {
        // example: TopHatTransformer
        // Mini-Circuits TC4-1WX+ (case AT1521): a flat "top hat" 0.33 thick on the core for
        // pick-and-place, with an orientation dot over pin 1.
        var part = new RfTransformer
        {
            Name = "TC4-1WX+",
            D = 3.81, E = 3.81, A = 4.06, Pitch = 1.27, TerminalWidth = 0.64, TerminalLength = 0.76,
            Clockwise = true,
            TopHatThickness = 0.33, TopHatLength = 3.2, TopHatWidth = 3.4,
            Pin1 = Pin1Mark.Dot,
        };
        ComponentModel model = part.Build();
        // end example
        return model;
    }

    public static ComponentModel AlongRowsBalun()
    {
        // example: AlongRowsBalun
        // MACOM MABA-011094: a binocular core lying along the rows, its wires out of its ends to
        // the four corner lands; pin 2 is not connected and the place opposite it is empty.
        // Turned half a turn, pin 1 is at the top right, as the datasheet draws it.
        var part = new RfTransformer
        {
            Name = "MABA-011094",
            D = 3.81, E = 3.81, A = 2.79, Pitch = 1.27, TerminalWidth = 0.76, TerminalLength = 0.64,
            TerminalStyle = RfTerminalStyle.Castellated,
            Clockwise = true, Omit = [5], Unwired = ["2"],
            CoreAxis = RfCoreAxis.AlongRows,
            Rotation = 180,
        };
        ComponentModel model = part.Build();
        // end example
        return model;
    }

    public static ComponentModel GullWingBalun()
    {
        // example: GullWingBalun
        // MACOM MABA-011056: a ring core on a black moulded base with gull-wing leads, 5.39 over
        // the tips; place 2 is empty and the others keep their numbers.
        var part = new RfTransformer
        {
            Name = "MABA-011056",
            D = 4.22, E = 5.39, E1 = 3.60, A = 3.63, Pitch = 1.50, TerminalWidth = 0.50,
            TerminalStyle = RfTerminalStyle.GullWing, TerminalLength = 0.50,
            Omit = [2], NumberByPlace = true,
            Core = RfCoreShape.Ring,
            BaseColour = Appearance.FromHex("#1C1C1C", "black moulding"),
        };
        ComponentModel model = part.Build();
        // end example
        return model;
    }
}
