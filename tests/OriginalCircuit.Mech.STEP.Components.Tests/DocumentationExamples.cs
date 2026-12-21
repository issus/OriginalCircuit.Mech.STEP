using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

/// <summary>
/// The full-parameter examples quoted in documentation/templates. Each region between an
/// <c>// example: Name</c> and <c>// end example</c> marker appears word for word in a
/// document (checked by <see cref="DocumentationTests"/>), and each example must build clean
/// with nothing assumed: every dimension the template can use is given.
/// </summary>
internal static class DocumentationExamples
{
    public static ComponentModel ChipResistor()
    {
        // example: ChipResistor
        var resistor = new ChipPassive
        {
            Name = "RESC1608X50N",
            Kind = ChipKind.Resistor,
            L = Dim.Range(1.50, 1.70, 1.60),
            W = Dim.Range(0.70, 0.90, 0.80),
            T = Dim.Range(0.40, 0.60, 0.50),
            Band = Dim.Range(0.20, 0.40, 0.30),
            BandBottom = Dim.Range(0.20, 0.40, 0.30),
            CoatThickness = 0.03,
            EdgeRound = 0.02,
        };
        ComponentModel model = resistor.Build();
        // end example
        return model;
    }

    public static ComponentModel ChipCapacitor()
    {
        // example: ChipCapacitor
        var capacitor = new ChipPassive
        {
            Name = "CAPC2012X125N",
            Kind = ChipKind.Capacitor,
            L = Dim.Range(1.80, 2.20, 2.00),
            W = Dim.Range(1.05, 1.45, 1.25),
            T = Dim.Range(1.15, 1.35, 1.25),
            Band = Dim.Range(0.25, 0.75, 0.50),
            EdgeRound = 0.08,
        };
        ComponentModel model = capacitor.Build();
        // end example
        return model;
    }

    public static ComponentModel ChipArrayConcave()
    {
        // example: ChipArrayConcave
        var array = new ChipArray
        {
            Name = "RESCAV80P320X160X50-8N",
            Style = ChipArrayStyle.Concave,
            PinsPerSide = 4,
            D = Dim.Range(3.00, 3.40, 3.20),
            E = Dim.Range(1.45, 1.75, 1.60),
            A = Dim.Range(0.40, 0.60, 0.50),
            Pitch = 0.80,
            LeadWidth = Dim.Range(0.40, 0.60, 0.50),
            EndLeadWidth = Dim.Range(0.40, 0.60, 0.50),
            L = Dim.Range(0.20, 0.50, 0.35),
            TopLength = Dim.Range(0.20, 0.50, 0.35),
            CoatThickness = 0.03,
            NotchRadius = 0.15,
        };
        ComponentModel model = array.Build();
        // end example
        return model;
    }

    public static ComponentModel ChipDiode0805()
    {
        // example: ChipDiode0805
        var diode = new ChipDiode
        {
            L = Dim.Range(1.90, 2.10, 2.00),
            W = Dim.Range(1.15, 1.35, 1.25),
            A = Dim.Range(0.90, 1.10, 1.00),
            WrapRound = true,
            TerminalLength = Dim.Range(0.30, 0.50, 0.40),
            TopTerminalLength = Dim.Range(0.25, 0.45, 0.35),
            TerminalWidth = 1.25,
            NotchDiameter = 0.30,
            CoatThickness = 0.03,
            BandWidth = 0.30,
            BandOffset = 0.40,
            BottomMark = ChipLedBottomMark.None,
            AnodeFirst = false,
            PinFunctions = ["K", "A"],
        };
        ComponentModel model = diode.Build();
        // end example
        return model;
    }

    public static ComponentModel MiniMelf()
    {
        // example: MiniMelf
        var diode = new Melf
        {
            L = Dim.Range(3.30, 3.70, 3.50),
            D = Dim.Range(1.40, 1.60, 1.50),
            T = Dim.Range(0.30, 0.50, 0.40),
            BodyDiameter = 1.50,
            CapRound = 0.05,
            BandWidth = 0.50,
            Body = MelfBody.Glass,
            BodyColour = null,
            BandColour = null,
            AnodeFirst = false,
            PinFunctions = ["K", "A"],
        };
        ComponentModel model = diode.Build();
        // end example
        return model;
    }

    public static ComponentModel MetalFrameCkg45n()
    {
        // example: MetalFrameCkg45n
        var megacap = new MetalFrameCapacitor
        {
            Name = "CKG45N",
            L = Dim.Range(4.5, 5.5, 5.0),
            W = Dim.Range(3.0, 4.0, 3.5),
            T = Dim.Range(4.5, 5.5, 5.0),
            FootLength = Dim.Range(0.8, 1.4, 1.1),
            FootWidth = 3.5,
            FrameWidth = 3.5,
            FrameThickness = 0.10,
            Stack = 2,
            Standoff = 0.20,
            ChipGap = 0.10,
            ChipBand = 0.60,
            EdgeRound = 0.14,
        };
        ComponentModel model = megacap.Build();
        // end example
        return model;
    }

    public static ComponentModel PinHeaderDual()
    {
        // example: PinHeaderDual
        var header = new PinHeader
        {
            Name = "61300621121",
            Mount = HeaderMount.ThroughHole,
            Style = HeaderStyle.Vertical,
            Rows = 2,
            PinsPerRow = 3,
            Pitch = 2.54,
            RowPitch = 2.54,
            PinSize = Dim.Range(0.49, 0.79, 0.64),
            TipChamfer = 0.15,
            BodyLength = Dim.Range(7.32, 7.92, 7.62),
            BodyWidth = Dim.Range(4.93, 5.23, 5.08),
            BodyHeight = Dim.Range(2.39, 2.69, 2.54),
            BodyStandoff = 0,
            MatingLength = Dim.Range(5.8, 6.2, 6.0),
            TailLength = Dim.Range(2.8, 3.2, 3.0),
            NotchDepth = 0.25,
            Numbering = HeaderNumbering.AcrossRows,
        };
        ComponentModel model = header.Build();
        // end example
        return model;
    }

    public static ComponentModel Do218Ac()
    {
        // example: Do218Ac
        var tvs = new Do218
        {
            Name = "DO-218AC",
            E = Dim.Range(13.3, 13.7, 13.5),
            D = Dim.Range(8.3, 8.7, 8.5),
            A = Dim.Range(4.7, 5.0, 4.85),
            A1 = 0.10,
            H = Dim.Range(15.0, 16.0, 15.5),
            E2 = Dim.Range(8.7, 9.3, 9.0),
            E3 = Dim.Range(9.7, 10.3, 10.0),
            D2 = Dim.Range(9.5, 10.5, 10.0),
            HeatSinkThickness = 1.90,
            LeadWidth = Dim.Range(2.4, 3.0, 2.7),
            LeadThickness = Dim.Range(0.5, 0.7, 0.6),
            A2 = Dim.Range(2.5, 3.5, 3.0),
            L = Dim.Range(1.5, 2.5, 2.0),
            Draft = 5,
            TopRound = 0.20,
            Band = Do218Band.Lead,
            BandWidth = 1.20,
            BandOffset = 0.50,
        };
        ComponentModel model = tvs.Build();
        // end example
        return model;
    }

    public static ComponentModel TantalumCapacitor()
    {
        // example: TantalumCapacitor
        var tantalum = new MouldedCapacitor
        {
            Name = "CAPMP3528X210N",
            CaseCode = "3528-21",
            Dielectric = CapacitorDielectric.Tantalum,
            L = Dim.Range(3.30, 3.70, 3.50),
            W = Dim.Range(2.60, 3.00, 2.80),
            H = Dim.Range(1.70, 2.10, 1.90),
            F = Dim.Range(2.10, 2.30, 2.20),
            S = Dim.Range(0.50, 1.10, 0.80),
            TerminationThickness = 0.10,
            ExitHeight = 0.75,
            BandWidth = 0.50,
            TopRound = 0.10,
        };
        ComponentModel model = tantalum.Build();
        // end example
        return model;
    }

    public static ComponentModel PinHeaderCapped()
    {
        // example: PinHeaderCapped
        // Harwin M20-877 (10 way) with its pick-and-place cap: a T-section cap 10.00 × 5.08, its top
        // 6.90 above the insulator, on a stem standing on the insulator over the posts.
        var header = new PinHeader
        {
            Name = "M20-8771046P",
            Mount = HeaderMount.SurfaceMount,
            Style = HeaderStyle.Vertical,
            Rows = 1,
            PinsPerRow = 10,
            Pitch = 2.54,
            PinSize = 0.64,
            TipChamfer = 0.15,
            BodyLength = Dim.Range(25.05, 25.75, 25.4),
            BodyWidth = 2.50,
            BodyHeight = 2.54,
            BodyStandoff = 1.59,
            MatingLength = 5.80,
            FootLength = 2.54,
            NotchDepth = 0.25,
            Numbering = HeaderNumbering.AcrossRows,
            PinColour = Palette.Default.Gold,
            CapLength = 10.00,
            CapWidth = 5.08,
            CapHeight = 6.90,
            CapThickness = 1.20,
            CapStemWidth = 2.10,
        };
        ComponentModel model = header.Build();
        // end example
        return model;
    }

    public static ComponentModel WoundBalun()
    {
        // example: WoundBalun
        // TDK ATB2012: a wound balun, a ferrite drum core under a ferrite plate, two terminals per flange.
        var balun = new FourTerminalChipCoil
        {
            Name = "ATB2012",
            L = Dim.Range(1.8, 2.2, 2.0),
            W = Dim.Range(1.0, 1.4, 1.2),
            H = Dim.Range(1.1, 1.3, 1.2),
            F = 0.40,
            TerminalWidth = 0.35,
            TerminalGap = 0.50,
            TerminalLength = 0.40,
            TerminalHeight = 0.40,
            FlangeLift = 0.03,
            PlateThickness = 0.37,
            WindingWidth = 0.86,
            BarrelBottom = 0.20,
            BarrelRound = 0.07,
            WireDiameter = 0.07,
            Turns = 11,
        };
        ComponentModel model = balun.Build();
        // end example
        return model;
    }

    public static ComponentModel LShapeCapacitor()
    {
        // example: LShapeCapacitor
        // Vishay T54 case EL: leadframeless, an L-shaped plate up each end and under it, notched.
        var polymer = new MouldedCapacitor
        {
            Name = "T54-EL",
            CaseCode = "7343-43",
            Dielectric = CapacitorDielectric.Polymer,
            Terminations = CapacitorTerminations.LShape,
            L = Dim.Range(7.0, 7.6, 7.3),
            W = Dim.Range(4.0, 4.6, 4.3),
            H = 4.3,
            F = Dim.Range(2.2, 2.6, 2.4),
            S = Dim.Range(1.1, 1.5, 1.3),
            TerminationThickness = 0.10,
            NotchWidth = 1.10,
            NotchDepth = 0.35,
            BandWidth = 1.00,
            TopRound = 0.05,
        };
        ComponentModel model = polymer.Build();
        // end example
        return model;
    }

    public static ComponentModel StackedE6()
    {
        // example: StackedE6
        // Vishay T54 E6 (8089-133): 3 × 2 EE chips between two frames.
        var stack = new StackedCapacitor
        {
            Name = "T54-E6",
            Dielectric = CapacitorDielectric.Polymer,
            L = Dim.Range(7.62, 8.38, 8.0),
            W = Dim.Range(8.6, 9.2, 8.9),
            H = Dim.Range(12.92, 13.68, 13.3),
            F = Dim.Range(7.1, 7.7, 7.4),
            S = Dim.Range(1.52, 2.28, 1.9),
            Rows = 3,
            Columns = 2,
            Chips = StackedChip.PlatedCap,
            FrameThickness = 0.15,
            EndGap = 0.20,
            RowGap = 0.10,
            ColumnGap = 0.20,
            ChipCapLength = 1.30,
            ChipCapThickness = 0.05,
            DimpleDiameter = 1.50,
            DimpleDepth = 0.05,
            TopRound = 0.05,
            BandWidth = 0.70,
        };
        ComponentModel model = stack.Build();
        // end example
        return model;
    }

    public static ComponentModel UndertabCapacitor()
    {
        // example: UndertabCapacitor
        // A 2012-size polymer capacitor with undertab terminations: plates under the body only,
        // flush with its ends and set flush into its underside.
        var polymer = new MouldedCapacitor
        {
            Name = "CAPMP2012X90N-UT",
            CaseCode = "2012-09",
            Dielectric = CapacitorDielectric.Polymer,
            Terminations = CapacitorTerminations.BottomOnly,
            L = Dim.Range(1.90, 2.10, 2.00),
            W = Dim.Range(1.15, 1.35, 1.25),
            H = Dim.Range(0.80, 1.00, 0.90),
            F = Dim.Range(0.80, 1.00, 0.90),
            S = Dim.Range(0.40, 0.60, 0.50),
            TerminationThickness = 0.05,
            Standoff = 0,
            ExitHeight = 0,
            BandWidth = 0.30,
            TopRound = 0.05,
        };
        ComponentModel model = polymer.Build();
        // end example
        return model;
    }

    public static ComponentModel Electrolytic()
    {
        // example: Electrolytic
        var electrolytic = new AluminiumElectrolytic
        {
            Name = "CAPAE660X540N",
            D = Dim.Range(5.80, 6.80, 6.30),
            H = Dim.Range(5.10, 5.70, 5.40),
            A = Dim.Range(6.40, 6.80, 6.60),
            C = Dim.Range(7.20, 7.60, 7.40),
            W = Dim.Range(0.50, 0.80, 0.65),
            P = 1.80,
            TerminalThickness = 0.15,
            PlateHeight = 0.65,
            PlateChamfer = 0.80,
            TopRound = 0.38,
            GrooveRadius = 0.25,
        };
        ComponentModel model = electrolytic.Build();
        // end example
        return model;
    }

    public static ComponentModel ShieldedInductor()
    {
        // example: ShieldedInductor
        var inductor = new WireWoundInductor
        {
            Name = "INDM4040X190N",
            Style = InductorStyle.Shielded,
            L = Dim.Range(3.80, 4.20, 4.00),
            W = Dim.Range(3.80, 4.20, 4.00),
            H = Dim.Range(1.80, 2.00, 1.90),
            TerminalWidth = 1.50,
            TerminalLength = 0.90,
            TerminalThickness = 0.10,
            TerminalHeight = 0.70,
            CornerChamfer = 0.40,
            TopRound = 0.08,
        };
        ComponentModel model = inductor.Build();
        // end example
        return model;
    }

    public static ComponentModel UnshieldedInductor()
    {
        // example: UnshieldedInductor
        var drum = new WireWoundInductor
        {
            Name = "INDM5852X450N",
            Style = InductorStyle.Unshielded,
            L = Dim.Range(5.50, 6.10, 5.80),
            W = Dim.Range(4.90, 5.50, 5.20),
            H = Dim.Range(4.20, 4.50, 4.35),
            TerminalWidth = 2.00,
            TerminalLength = 1.40,
            TerminalThickness = 0.10,
            CornerChamfer = 0.50,
            BaseHeight = 0.90,
            FlangeDiameter = 4.90,
            WindingDiameter = 4.00,
            TopRound = 0.15,
        };
        ComponentModel model = drum.Build();
        // end example
        return model;
    }

    public static ComponentModel ChipCoil()
    {
        // example: ChipCoil
        // Murata JELF243A, 1.5 to 23 nH: the winding stands out to W* = 0.6 over a 0.5 former.
        var coil = new WireWoundChipInductor
        {
            Name = "INDC1005X50N",
            L = Dim.Range(0.90, 1.10, 1.00),
            W = Dim.Range(0.40, 0.60, 0.50),
            H = Dim.Range(0.40, 0.60, 0.50),
            TerminalLength = Dim.Range(0.10, 0.30, 0.20),
            TerminalThickness = Dim.Range(0.05, 0.15, 0.10),
            WindingWidth = Dim.Range(0.50, 0.70, 0.60),
            WireDiameter = 0.05,
            FlangeLength = 0.20,
            BarrelBottom = 0.18,
            BarrelRound = 0.035,
            CoatThickness = 0.12,
            Turns = 6,
        };
        ComponentModel model = coil.Build();
        // end example
        return model;
    }

    public static ComponentModel Sod123()
    {
        // example: Sod123
        var diode = new Sod
        {
            Name = "SOD-123",
            Kind = "SOD-123",
            Form = LeadForm.GullWing,
            E1 = Dim.Range(2.55, 2.85, 2.70),
            D = Dim.Range(1.40, 1.80, 1.60),
            E = Dim.Range(3.55, 3.85, 3.70),
            A = Dim.Range(0.95, 1.35, 1.15),
            A1 = Dim.Range(0.00, 0.10, 0.05),
            LeadWidth = Dim.Range(0.45, 0.65, 0.55),
            LeadThickness = Dim.Range(0.10, 0.20, 0.15),
            L = Dim.Range(0.25, 0.50, 0.35),
            Draft = 8,
            ExitHeight = 0.50,
            TopRound = 0.08,
            BandWidth = 0.40,
        };
        ComponentModel model = diode.Build();
        // end example
        return model;
    }

    public static ComponentModel Smb()
    {
        // example: Smb
        var diode = new Sod
        {
            Name = "SMB",
            Kind = "SMB",
            Form = LeadForm.JBend,
            E1 = Dim.Range(4.06, 4.57, 4.30),
            D = Dim.Range(3.30, 3.94, 3.60),
            E = Dim.Range(5.21, 5.59, 5.40),
            A = Dim.Range(1.96, 2.44, 2.30),
            A1 = 0.20,
            LeadWidth = Dim.Range(1.96, 2.21, 2.00),
            LeadThickness = Dim.Range(0.15, 0.31, 0.20),
            L = Dim.Range(0.76, 1.52, 1.00),
            Draft = 8,
            ExitHeight = 0.95,
            TopRound = 0.10,
            BandWidth = 0.65,
        };
        ComponentModel model = diode.Build();
        // end example
        return model;
    }

    public static ComponentModel Soic8()
    {
        // example: Soic8
        var soic = new Soic
        {
            Name = "SOIC-8",
            PinsPerSide = 4,
            D = Dim.Range(4.80, 5.00, 4.90),
            E1 = Dim.Range(3.80, 4.00, 3.90),
            E = Dim.Range(5.80, 6.20, 6.00),
            A = Dim.Range(1.35, 1.75, 1.65),
            A1 = Dim.Range(0.10, 0.25, 0.175),
            Pitch = 1.27,
            LeadWidth = Dim.Range(0.31, 0.51, 0.41),
            LeadThickness = Dim.Range(0.17, 0.25, 0.20),
            L = Dim.Range(0.40, 1.27, 0.635),
            Form = LeadForm.GullWing,
            Draft = 7,
            ExitHeight = 0.78,
            TopRound = 0.10,
            BottomRound = 0.05,
            CornerRadius = 0,
            BendRadius = 0.20,
            Pin1 = Pin1Mark.Dimple,
            Pin1Diameter = 0.70,
        };
        ComponentModel model = soic.Build();
        // end example
        return model;
    }

    public static ComponentModel Tssop20()
    {
        // example: Tssop20
        var tssop = new Sop
        {
            Name = "TSSOP-20",
            Kind = "TSSOP",
            PinsPerSide = 10,
            D = Dim.Range(6.40, 6.60, 6.50),
            E1 = Dim.Range(4.30, 4.50, 4.40),
            E = Dim.Range(6.20, 6.60, 6.40),
            A = Dim.Range(1.00, 1.20, 1.10),
            A1 = Dim.Range(0.05, 0.15, 0.10),
            Pitch = 0.65,
            LeadWidth = Dim.Range(0.19, 0.30, 0.245),
            LeadThickness = Dim.Range(0.09, 0.20, 0.15),
            L = Dim.Range(0.45, 0.75, 0.60),
            Form = LeadForm.GullWing,
            Draft = 12,
            ExitHeight = 0.50,
            TopRound = 0.08,
            BottomRound = 0.04,
            CornerRadius = 0,
            BendRadius = 0.15,
            Pin1 = Pin1Mark.Dimple,
            Pin1Diameter = 0.60,
        };
        ComponentModel model = tssop.Build();
        // end example
        return model;
    }

    public static ComponentModel Sot23Six()
    {
        // example: Sot23Six
        var sot = new Sot23
        {
            Name = "SOT-23-6",
            Kind = "SOT-23",
            PinsPerSide = 3,
            D = Dim.Range(2.75, 3.05, 2.90),
            E1 = Dim.Range(1.45, 1.75, 1.60),
            E = Dim.Range(2.60, 3.00, 2.80),
            A = Dim.Range(0.90, 1.45, 1.10),
            A1 = Dim.Range(0.00, 0.15, 0.05),
            Pitch = 0.95,
            LeadWidth = Dim.Range(0.30, 0.50, 0.40),
            LeadThickness = Dim.Range(0.08, 0.22, 0.15),
            L = Dim.Range(0.30, 0.60, 0.45),
            Form = LeadForm.GullWing,
            Draft = 10,
            ExitHeight = 0.45,
            TopRound = 0.06,
            BottomRound = 0.03,
            CornerRadius = 0,
            BendRadius = 0.12,
            Pin1 = Pin1Mark.Dot,
            Pin1Diameter = 0.30,
        };
        ComponentModel model = sot.Build();
        // end example
        return model;
    }

    public static ComponentModel Sot563()
    {
        // example: Sot563
        var sot = new SotFlatLead
        {
            Name = "SOT-563",
            Kind = "SOT-563",
            PinsPerSide = 3,
            D = Dim.Range(1.50, 1.70, 1.60),
            E1 = Dim.Range(1.10, 1.30, 1.20),
            E = Dim.Range(1.50, 1.70, 1.60),
            A = Dim.Range(0.50, 0.60, 0.55),
            A1 = 0,
            Pitch = 0.50,
            LeadWidth = Dim.Range(0.17, 0.27, 0.22),
            LeadThickness = Dim.Range(0.08, 0.18, 0.12),
            L = Dim.Range(0.10, 0.30, 0.20),
            Draft = 8,
            TopRound = 0.03,
            BottomRound = 0,
            CornerRadius = 0,
            Pin1 = Pin1Mark.Dot,
            Pin1Diameter = 0.25,
        };
        ComponentModel model = sot.Build();
        // end example
        return model;
    }

    public static ComponentModel Sot143B()
    {
        // example: Sot143B
        var sot = new Sot143
        {
            Name = "SOT-143B",
            Kind = "SOT-143",
            D = Dim.Range(2.80, 3.00, 2.90),
            E1 = Dim.Range(1.20, 1.40, 1.30),
            E = Dim.Range(2.10, 2.64, 2.40),
            A = Dim.Range(0.90, 1.10, 1.00),
            A1 = Dim.Range(0.01, 0.10, 0.05),
            Pitch = 1.90,
            Pitch1 = 1.70,
            LeadWidth = Dim.Range(0.38, 0.48, 0.43),
            LeadWidth1 = Dim.Range(0.78, 0.89, 0.835),
            LeadThickness = Dim.Range(0.09, 0.15, 0.12),
            L = Dim.Range(0.25, 0.55, 0.40),
            Draft = 10,
            ExitHeight = 0.42,
            TopRound = 0.06,
            BottomRound = 0.03,
            CornerRadius = 0,
            BendRadius = 0.12,
            Pin1 = Pin1Mark.None,
        };
        ComponentModel model = sot.Build();
        // end example
        return model;
    }

    public static ComponentModel Sot223()
    {
        // example: Sot223
        var sot = new Sot223
        {
            Name = "SOT-223",
            PinsPerSide = 3,
            D = Dim.Range(6.30, 6.70, 6.50),
            E1 = Dim.Range(3.30, 3.70, 3.50),
            E = Dim.Range(6.70, 7.30, 7.00),
            A = Dim.Range(1.50, 1.80, 1.65),
            A1 = Dim.Range(0.02, 0.10, 0.06),
            Pitch = 2.30,
            LeadWidth = Dim.Range(0.60, 0.84, 0.72),
            TabWidth = Dim.Range(2.90, 3.10, 3.00),
            LeadThickness = Dim.Range(0.24, 0.32, 0.28),
            L = Dim.Range(0.75, 1.10, 0.90),
            Draft = 10,
            ExitHeight = 0.70,
            TopRound = 0.10,
            BottomRound = 0.05,
            CornerRadius = 0,
            BendRadius = 0.28,
            Pin1 = Pin1Mark.None,
        };
        ComponentModel model = sot.Build();
        // end example
        return model;
    }

    public static ComponentModel Sot89()
    {
        // example: Sot89
        var sot = new Sot89
        {
            Name = "SOT-89",
            Leads = 3,
            D = Dim.Range(4.40, 4.60, 4.50),
            E1 = Dim.Range(2.40, 2.60, 2.50),
            E = Dim.Range(3.94, 4.25, 4.10),
            A = Dim.Range(1.40, 1.60, 1.50),
            Pitch = 1.50,
            LeadWidth = Dim.Range(0.36, 0.48, 0.42),
            CentreLeadWidth = Dim.Range(0.44, 0.56, 0.50),
            TabWidth = Dim.Range(1.62, 1.83, 1.73),
            LeadThickness = Dim.Range(0.35, 0.44, 0.40),
            L = Dim.Range(0.89, 1.20, 1.00),
            LeadDepth = 0.65,
            Draft = 8,
            TopRound = 0.07,
        };
        ComponentModel model = sot.Build();
        // end example
        return model;
    }

    public static ComponentModel Sot89Five()
    {
        // example: Sot89Five
        // A SOT-89-5 at its drawing's typical sizes: leads 1-3 on the left, 4 and 5 either side
        // of a narrower tab cut to a 0.59 stub with R0.2 corners.
        var sot = new Sot89
        {
            Name = "SOT-89-5",
            Leads = 3,
            TabSideLeads = 2,
            D = 4.50,
            E1 = 2.50,
            E = 4.10,
            A = 1.50,
            Pitch = 1.50,
            LeadWidth = 0.48,
            CentreLeadWidth = 0.56,
            TabWidth = 1.733,
            TabProtrusion = 0.59,
            TabCornerRadius = 0.20,
            LeadThickness = 0.38,
            L = 0.80,
            LeadDepth = 0.65,
            Draft = 8,
            TopRound = 0.07,
        };
        ComponentModel model = sot.Build();
        // end example
        return model;
    }

    public static ComponentModel Dpak()
    {
        // example: Dpak
        var dpak = new PowerTabPackage
        {
            Name = "TO-252-3",
            Kind = "TO-252",
            Leads = 3,
            CutLead = 2,
            TabPin = "2",
            D = Dim.Range(5.97, 6.22, 6.10),
            E = Dim.Range(6.35, 6.73, 6.54),
            H = Dim.Range(9.40, 10.41, 9.91),
            A = Dim.Range(2.18, 2.39, 2.29),
            Pitch = 2.29,
            LeadWidth = Dim.Range(0.64, 0.89, 0.76),
            LeadThickness = Dim.Range(0.46, 0.61, 0.51),
            L = Dim.Range(1.40, 1.78, 1.59),
            TabWidth = Dim.Range(4.95, 5.46, 5.21),
            TabThickness = Dim.Range(0.46, 0.61, 0.51),
            TabProtrusion = Dim.Range(0.89, 1.27, 1.02),
            TabLength = 5.30,
            StubLength = 0.80,
            ExitHeight = 1.02,
            BendRadius = 0.51,
            Draft = 7,
            TopRound = 0.11,
        };
        ComponentModel model = dpak.Build();
        // end example
        return model;
    }

    public static ComponentModel Lqfp48()
    {
        // example: Lqfp48
        var qfp = new QuadFlatPack
        {
            Name = "LQFP-48-EP",
            Kind = "LQFP",
            ND = 12,
            NE = 12,
            D = Dim.Range(8.80, 9.20, 9.00),
            D1 = Dim.Range(6.90, 7.10, 7.00),
            E = Dim.Range(8.80, 9.20, 9.00),
            E1 = Dim.Range(6.90, 7.10, 7.00),
            A = Dim.Range(1.40, 1.60, 1.50),
            A1 = Dim.Range(0.05, 0.15, 0.10),
            Pitch = 0.50,
            LeadWidth = Dim.Range(0.17, 0.27, 0.22),
            LeadThickness = Dim.Range(0.09, 0.20, 0.15),
            L = Dim.Range(0.45, 0.75, 0.60),
            D2 = Dim.Range(4.35, 4.65, 4.50),
            E2 = Dim.Range(4.35, 4.65, 4.50),
            IndexChamfer = 0.30,
            ExitHeight = 0.65,
            BendRadius = 0.15,
            Draft = 12,
            TopRound = 0.08,
            Pin1 = Pin1Mark.Dimple,
            Pin1Diameter = 0.60,
        };
        ComponentModel model = qfp.Build();
        // end example
        return model;
    }

    public static ComponentModel Qfn32()
    {
        // example: Qfn32
        var qfn = new FlatNoLead
        {
            Name = "QFN-32-EP",
            Kind = "QFN",
            ND = 8,
            NE = 8,
            D = Dim.Range(4.90, 5.10, 5.00),
            E = Dim.Range(4.90, 5.10, 5.00),
            A = Dim.Range(0.80, 1.00, 0.90),
            A1 = Dim.Range(0.00, 0.05, 0.02),
            A3 = 0.20,
            Pitch = 0.50,
            LeadWidth = Dim.Range(0.18, 0.30, 0.25),
            L = Dim.Range(0.30, 0.50, 0.40),
            D2 = Dim.Range(3.30, 3.60, 3.45),
            E2 = Dim.Range(3.30, 3.60, 3.45),
            PadChamfer = 0.30,
            PullBack = 0,
            RoundedTerminals = false,
            Pin1 = Pin1Mark.Dot,
            Pin1Diameter = 0.50,
        };
        ComponentModel model = qfn.Build();
        // end example
        return model;
    }

    public static ComponentModel Dfn8()
    {
        // example: Dfn8
        var dfn = new FlatNoLead
        {
            Name = "DFN-8-EP",
            Kind = "DFN",
            ND = 4,
            NE = 0,
            D = Dim.Range(2.90, 3.10, 3.00),
            E = Dim.Range(2.90, 3.10, 3.00),
            A = Dim.Range(0.70, 0.80, 0.75),
            A1 = Dim.Range(0.00, 0.05, 0.02),
            A3 = 0.20,
            Pitch = 0.65,
            LeadWidth = Dim.Range(0.25, 0.35, 0.30),
            L = Dim.Range(0.30, 0.50, 0.40),
            D2 = Dim.Range(2.25, 2.55, 2.40),
            E2 = Dim.Range(1.45, 1.75, 1.60),
            PadChamfer = 0.20,
            PullBack = 0.05,
            RoundedTerminals = true,
            Pin1 = Pin1Mark.Dot,
            Pin1Diameter = 0.40,
        };
        ComponentModel model = dfn.Build();
        // end example
        return model;
    }

    public static ComponentModel LgaGrid()
    {
        // example: LgaGrid
        var lga = new Lga
        {
            Name = "LGA-35",
            D = Dim.Range(4.90, 5.10, 5.00),
            E = Dim.Range(4.90, 5.10, 5.00),
            A = Dim.Range(0.80, 1.00, 0.90),
            A1 = 0.02,
            SubstrateThickness = 0.30,
            Pitch = 0.80,
            Rows = 6,
            Columns = 6,
            Rings = 3,
            Omit = ["A1"],
            LandSize = 0.40,
            RoundLands = true,
            Pin1 = Pin1Mark.Dot,
            Pin1Diameter = 0.50,
        };
        ComponentModel model = lga.Build();
        // end example
        return model;
    }

    public static ComponentModel LgaPerimeter()
    {
        // example: LgaPerimeter
        var lga = new Lga
        {
            Name = "LGA-16",
            D = Dim.Range(2.90, 3.10, 3.00),
            E = Dim.Range(2.90, 3.10, 3.00),
            A = Dim.Range(0.90, 1.10, 1.00),
            A1 = 0.02,
            Pitch = 0.50,
            ND = 4,
            NE = 4,
            LeadWidth = 0.25,
            L = 0.35,
            EdgeInset = 0.10,
            D2 = 1.20,
            E2 = 1.20,
            Pin1 = Pin1Mark.Dot,
            Pin1Diameter = 0.30,
        };
        ComponentModel model = lga.Build();
        // end example
        return model;
    }

    public static ComponentModel LgaExplicit()
    {
        // example: LgaExplicit
        var lga = new Lga
        {
            Name = "LGA-3",
            D = Dim.Range(1.90, 2.10, 2.00),
            E = Dim.Range(2.40, 2.60, 2.50),
            A = Dim.Range(0.70, 0.90, 0.80),
            A1 = 0.02,
            Lands =
            [
                new LgaLand("1", -0.60, 0.50, 0.40, 0.60),
                new LgaLand("2", 0.60, 0.50, 0.40, 0.60),
                new LgaLand("GND", 0, -0.45, 0.70, 0.70, Round: true),
            ],
            Pin1 = Pin1Mark.Dot,
            Pin1Diameter = 0.25,
        };
        ComponentModel model = lga.Build();
        // end example
        return model;
    }

    public static ComponentModel Oscillator5032()
    {
        // example: Oscillator5032
        // A 5.0 x 3.2 TCXO. The drawing gives the pads (1.1 x 0.7) and the gaps between them
        // (2.6 across the drawing, 1.6 up it): the pitch is the gap plus the pad.
        var tcxo = new CrystalPackage
        {
            Name = "TCXO500X320X150-4",
            Kind = "TCXO",
            Pads = 4,
            L = Dim.Range(4.85, 5.15, 5.00),
            W = Dim.Range(3.05, 3.35, 3.20),
            A = 1.50,
            A1 = 0.02,
            PadLength = 1.10,
            PadWidth = 0.70,
            PitchX = 3.70,
            PitchY = 2.30,
            Pin1Chamfer = 0.20,
            CornerCastellation = 0.20,
            Castellations =
            [
                new Castellation(PackageSide.Bottom, -0.35, 0.35, Depth: 0.12),
                new Castellation(PackageSide.Bottom, 0.35, 0.35, Depth: 0.12),
                new Castellation(PackageSide.Top, -0.35, 0.35, Depth: 0.12),
                new Castellation(PackageSide.Top, 0.35, 0.35, Depth: 0.12),
            ],
            PlatingThickness = 0.03,
            SealRingThickness = 0.15,
            SealRingInset = 0.05,
            LidThickness = 0.10,
            LidInset = 0.25,
            LidCornerRadius = 0.25,
            LidEdgeRound = 0.04,
            Pin1 = Pin1Mark.Dot,
            Pin1Diameter = 0.30,
            PinFunctions = ["GND", "GND", "OUT", "VDD"],
        };
        ComponentModel model = tcxo.Build();
        // end example
        return model;
    }

    public static ComponentModel Oscillator3225()
    {
        // example: Oscillator3225
        // A 3.2 x 2.5 oscillator: pads 0.9 x 0.65 with gaps of 1.2 and 1.0, a castellation in the
        // middle of each long side.
        var oscillator = new CrystalPackage
        {
            Name = "OSC320X250X120-4",
            Kind = "OSC",
            Pads = 4,
            L = Dim.Range(3.00, 3.40, 3.20),
            W = Dim.Range(2.30, 2.70, 2.50),
            A = 1.20,
            A1 = 0.02,
            PadLength = 0.90,
            PadWidth = 0.65,
            PitchX = 2.10,
            PitchY = 1.65,
            Pin1Chamfer = 0.15,
            CornerCastellation = 0.20,
            Castellations =
            [
                new Castellation(PackageSide.Bottom, 0, 0.30, Depth: 0.10),
                new Castellation(PackageSide.Top, 0, 0.30, Depth: 0.10),
            ],
            PlatingThickness = 0.03,
            SealRingThickness = 0.10,
            SealRingInset = 0.05,
            LidThickness = 0.08,
            LidInset = 0.18,
            LidCornerRadius = 0.20,
            LidEdgeRound = 0.03,
            Pin1 = Pin1Mark.Dot,
            Pin1Diameter = 0.25,
            PinFunctions = ["ST", "GND", "OUT", "VDD"],
        };
        ComponentModel model = oscillator.Build();
        // end example
        return model;
    }

    public static ComponentModel Oscillator7050()
    {
        // example: Oscillator7050
        // A 7.0 x 5.0 clock oscillator: pads 1.40 x 1.20 at 5.08 pitch, flush with the long sides
        // (the 2.60 gap plus a pad gives the 3.80 Y pitch), half-round castellations at the pads'
        // centres and on the short sides.
        var oscillator = new CrystalPackage
        {
            Name = "OSC700X500X180-4",
            Kind = "OSC",
            Pads = 4,
            L = Dim.Range(6.80, 7.20, 7.00),
            W = Dim.Range(4.80, 5.20, 5.00),
            A = 1.80,
            A1 = 0.02,
            PadLength = 1.40,
            PadWidth = 1.20,
            PitchX = 5.08,
            PitchY = 3.80,
            Pin1Chamfer = 0.30,
            CornerCastellation = 0.20,
            Castellations =
            [
                new Castellation(PackageSide.Bottom, -2.54, 0.30),
                new Castellation(PackageSide.Bottom, 2.54, 0.30),
                new Castellation(PackageSide.Top, -2.54, 0.30),
                new Castellation(PackageSide.Top, 2.54, 0.30),
                new Castellation(PackageSide.Left, -1.30, 0.30),
                new Castellation(PackageSide.Left, 1.30, 0.30),
                new Castellation(PackageSide.Right, -1.30, 0.30),
                new Castellation(PackageSide.Right, 1.30, 0.30),
            ],
            PlatingThickness = 0.03,
            SealRingThickness = 0.15,
            SealRingInset = 0.05,
            LidThickness = 0.12,
            LidInset = 0.25,
            LidCornerRadius = 0.30,
            LidEdgeRound = 0.05,
            Pin1 = Pin1Mark.Dot,
            Pin1Diameter = 0.40,
            PinFunctions = ["OE", "GND", "OUT", "VCC"],
        };
        ComponentModel model = oscillator.Build();
        // end example
        return model;
    }

    public static ComponentModel CrystalAbs07()
    {
        // example: CrystalAbs07
        // A 3.2 x 1.5 tuning-fork crystal: pads 0.6 x 1.3 with a 1.8 gap (pitch 2.4), R0.15 corner
        // castellations, and a lid and seal ring 0.25 tall set 0.1 in from the edge.
        var crystal = new CrystalPackage
        {
            Name = "XTAL320X150X90-2",
            Kind = "XTAL",
            Pads = 2,
            L = Dim.Range(3.10, 3.30, 3.20),
            W = Dim.Range(1.40, 1.60, 1.50),
            A = 0.90,
            A1 = 0.02,
            PadLength = 0.60,
            PadWidth = Dim.Range(1.20, 1.40, 1.30),
            PitchX = 2.40,
            Pin1Chamfer = 0.30,
            CornerCastellation = 0.15,
            PlatingThickness = 0.03,
            SealRingThickness = 0.15,
            SealRingInset = 0.10,
            LidThickness = 0.10,
            LidInset = 0.10,
            LidCornerRadius = 0.30,
            LidEdgeRound = 0.03,
            Pin1 = Pin1Mark.None,
        };
        ComponentModel model = crystal.Build();
        // end example
        return model;
    }

    public static ComponentModel CrystalNx3215()
    {
        // example: CrystalNx3215
        // A 3.2 x 1.5 tuning-fork crystal: pads 0.75 x 1.3 flush with the ends (the 1.7 gap plus a
        // pad gives a 2.45 pitch). The corner castellations run the full height but are plated only
        // at the bottom. The pin-1 chamfer and the castellation and lid sizes are scaled off the
        // drawing, which does not dimension them.
        var crystal = new CrystalPackage
        {
            Name = "XTAL320X150X80-2",
            Kind = "XTAL",
            Pads = 2,
            L = Dim.Range(3.10, 3.30, 3.20),
            W = Dim.Range(1.40, 1.60, 1.50),
            A = Dim.Range(0.70, 0.90, 0.80),
            A1 = 0.02,
            PadLength = 0.75,
            PadWidth = 1.30,
            PitchX = 2.45,
            Pin1Chamfer = 0.15,
            CornerCastellation = 0.15,
            PlatingThickness = 0.03,
            PlatingHeight = 0.30,
            SealRingThickness = 0.05,
            SealRingInset = 0.05,
            LidThickness = 0.07,
            LidInset = 0.12,
            LidCornerRadius = 0.20,
            LidEdgeRound = 0.03,
            Pin1 = Pin1Mark.None,
        };
        ComponentModel model = crystal.Build();
        // end example
        return model;
    }

    public static ComponentModel CrystalSc32s()
    {
        // example: CrystalSc32s
        // A 3.2 x 1.5 tuning-fork crystal: pads 0.65 x 1.3 with a 1.7 gap (pitch 2.35) and a C0.2
        // index. The drawing puts the index on pad #2; the pads of a crystal are interchangeable,
        // so it is built on pad 1, which is the drawing turned 180 degrees.
        var crystal = new CrystalPackage
        {
            Name = "XTAL320X150X85-2",
            Kind = "XTAL",
            Pads = 2,
            L = Dim.Range(3.10, 3.30, 3.20),
            W = Dim.Range(1.40, 1.60, 1.50),
            A = 0.85,
            A1 = 0.02,
            PadLength = 0.65,
            PadWidth = 1.30,
            PitchX = 2.35,
            Pin1Chamfer = 0.20,
            CornerCastellation = 0.10,
            PlatingThickness = 0.03,
            SealRingThickness = 0.06,
            SealRingInset = 0.05,
            LidThickness = 0.07,
            LidInset = 0.12,
            LidCornerRadius = 0.20,
            LidEdgeRound = 0.03,
            Pin1 = Pin1Mark.None,
        };
        ComponentModel model = crystal.Build();
        // end example
        return model;
    }

    public static ComponentModel Vfbga169()
    {
        // example: Vfbga169
        // A 169-ball VFBGA, 6 x 6 at 0.4 pitch, from its drawing. The drawing bounds A (at most
        // 1.00) and A1 (at least 0.11) without nominals: the nominal stack is a 0.20 ball height
        // under the drawing's 0.62 body. The substrate's thickness is not in its table.
        var bga = new Bga
        {
            Name = "VFBGA-169",
            Construction = BgaConstruction.Moulded,
            D = 6.00,
            E = 6.00,
            A = new Dim(0.82, Max: 1.00),
            A1 = new Dim(0.20, Min: 0.11),
            A2 = 0.62,
            BallDiameter = Dim.Range(0.22, 0.30, 0.26),
            Pitch = 0.40,
            Rows = 13,
            Columns = 13,
            D1 = 4.80,
            E1 = 4.80,
            SubstrateThickness = 0.21,
            Pin1 = Pin1Mark.Dot,
            Pin1Diameter = 0.50,
        };
        ComponentModel model = bga.Build();
        // end example
        return model;
    }

    public static ComponentModel Tfbga96()
    {
        // example: Tfbga96
        // A x16 DDR3-style memory FBGA: 16 rows of 9 at 0.8 pitch, the middle three columns empty.
        var bga = new Bga
        {
            Name = "TFBGA-96",
            Construction = BgaConstruction.Moulded,
            D = Dim.Range(12.90, 13.10, 13.00),
            E = Dim.Range(7.40, 7.60, 7.50),
            A = Dim.Range(1.00, 1.20, 1.10),
            A1 = Dim.Range(0.27, 0.37, 0.32),
            A2 = 0.78,
            BallDiameter = Dim.Range(0.40, 0.50, 0.45),
            Pitch = 0.80,
            RowPitch = 0.80,
            Rows = 16,
            Columns = 9,
            D1 = 12.00,
            E1 = 6.40,
            Omit = ["A4:T6"],
            SubstrateThickness = 0.26,
            Pin1 = Pin1Mark.Dot,
            Pin1Diameter = 0.60,
        };
        ComponentModel model = bga.Build();
        // end example
        return model;
    }

    public static ComponentModel Pbga272()
    {
        // example: Pbga272
        // A 27 x 27 overmoulded PBGA at 1.27 pitch: four outer rings of a 20 x 20 grid and a 4 x 4
        // thermal array in the middle, under a drafted cap that stops 1.5 short of the substrate.
        var bga = new Bga
        {
            Name = "PBGA-272",
            Kind = "PBGA",
            Construction = BgaConstruction.Moulded,
            D = Dim.Range(26.80, 27.20, 27.00),
            E = Dim.Range(26.80, 27.20, 27.00),
            A = Dim.Range(2.13, 2.53, 2.33),
            A1 = Dim.Range(0.50, 0.70, 0.60),
            A2 = 1.73,
            BallDiameter = Dim.Range(0.60, 0.90, 0.75),
            Pitch = 1.27,
            Rows = 20,
            Columns = 20,
            D1 = 24.13,
            E1 = 24.13,
            Rings = 4,
            Populate = ["J9:M12"],
            SubstrateThickness = 0.56,
            CapD = 24.00,
            CapE = 24.00,
            CapDraft = 10,
            CapCornerRadius = 1.00,
            CapTopRound = 0.20,
            CornerChamfer = 1.00,
            Pin1 = Pin1Mark.Dimple,
            Pin1Diameter = 1.00,
        };
        ComponentModel model = bga.Build();
        // end example
        return model;
    }

    public static ComponentModel Fcbga324()
    {
        // example: Fcbga324
        // A 19 x 19 flip-chip BGA at 1.0 pitch under a 16 x 16 nickel-plated lid.
        var bga = new Bga
        {
            Name = "FCBGA-324",
            Construction = BgaConstruction.Lidded,
            D = Dim.Range(18.80, 19.20, 19.00),
            E = Dim.Range(18.80, 19.20, 19.00),
            A = Dim.Range(2.70, 3.10, 2.90),
            A1 = Dim.Range(0.40, 0.60, 0.50),
            A2 = 2.40,
            BallDiameter = Dim.Range(0.50, 0.70, 0.60),
            Pitch = 1.00,
            Rows = 18,
            Columns = 18,
            D1 = 17.00,
            E1 = 17.00,
            SubstrateThickness = 1.10,
            CapD = 16.00,
            CapE = 16.00,
            CapCornerRadius = 1.00,
            CapTopRound = 0.20,
            CornerChamfer = 1.00,
            Pin1 = Pin1Mark.Dot,
            Pin1Diameter = 1.00,
        };
        ComponentModel model = bga.Build();
        // end example
        return model;
    }

    public static ComponentModel Wlcsp13()
    {
        // example: Wlcsp13
        // A 2.1 x 2.1 wafer-level CSP with 13 bumps staggered on a 0.4 grid (0.8 along each row).
        var bga = new Bga
        {
            Name = "WLCSP-13",
            Construction = BgaConstruction.WaferLevel,
            D = Dim.Range(2.07, 2.13, 2.10),
            E = Dim.Range(2.07, 2.13, 2.10),
            A = Dim.Range(0.475, 0.575, 0.525),
            A1 = Dim.Range(0.15, 0.21, 0.18),
            A2 = 0.345,
            BallDiameter = Dim.Range(0.22, 0.28, 0.25),
            Pitch = 0.40,
            Rows = 5,
            Columns = 5,
            D1 = 1.60,
            E1 = 1.60,
            Staggered = true,
            CoatingThickness = 0.025,
            Pin1 = Pin1Mark.Dot,
            Pin1Diameter = 0.20,
        };
        ComponentModel model = bga.Build();
        // end example
        return model;
    }

    public static ComponentModel PillarWlcsp()
    {
        // example: PillarWlcsp
        // A four-terminal wafer-level part on copper pillars: 0.165 square, 0.085 high, 0.35 apart,
        // under the bare die.
        var bga = new Bga
        {
            Name = "WCSP-4-PILLAR",
            Kind = "WCSP",
            Construction = BgaConstruction.WaferLevel,
            D = Dim.Range(0.68, 0.72, 0.70),
            E = Dim.Range(0.68, 0.72, 0.70),
            A = Dim.Range(0.36, 0.44, 0.40),
            A1 = Dim.Range(0.07, 0.10, 0.085),
            A2 = 0.315,
            TerminalShape = BgaTerminalShape.Pillar,
            BallDiameter = Dim.Range(0.155, 0.175, 0.165),
            PillarCornerRadius = 0.025,
            Pitch = 0.35,
            Rows = 2,
            Columns = 2,
            Pin1 = Pin1Mark.None,
        };
        ComponentModel model = bga.Build();
        // end example
        return model;
    }

    public static ComponentModel Pdip8()
    {
        // example: Pdip8
        // A JEDEC MS-001 PDIP-8 (300 mil), every dimension from the drawing.
        var dip = new Dip
        {
            Name = "PDIP-8",
            Kind = "PDIP",
            PinsPerSide = 4,
            D = Dim.Range(9.02, 10.16, 9.27),
            E1 = Dim.Range(6.10, 7.11, 6.35),
            A2 = Dim.Range(2.92, 4.95, 3.30),
            A1 = 0.38,
            A = 5.33,
            Pitch = 2.54,
            RowSpacing = 7.62,
            LeadWidth = Dim.Range(0.36, 0.56, 0.46),
            ShoulderWidth = Dim.Range(1.14, 1.78, 1.52),
            LeadThickness = Dim.Range(0.20, 0.36, 0.25),
            L = Dim.Range(2.92, 3.81, 3.30),
            ExitHeight = 1.70,
            BendRadius = 0.25,
            Draft = 8,
            TopRound = 0.16,
            BottomRound = 0.08,
            NotchDiameter = 1.60,
            NotchDepth = 0.50,
            Pin1 = Pin1Mark.Dimple,
            Pin1Diameter = 1.00,
        };
        ComponentModel model = dip.Build();
        // end example
        return model;
    }

    public static ComponentModel RadialVertical()
    {
        // example: RadialVertical
        // A 10 x 20 radial electrolytic standing on the board, from its drawing.
        var capacitor = new RadialCapacitor
        {
            Name = "CAPPRD500W60D1000H2000",
            Mounting = RadialMounting.Vertical,
            D = Dim.Range(10.0, 10.5, 10.0),
            L = Dim.Range(20.0, 22.0, 20.0),
            F = 5.0,
            LeadDiameter = Dim.Range(0.55, 0.65, 0.60),
            LeadProtrusion = 3.0,
            Standoff = 0,
            StripeAngle = 70,
            TopRound = 0.40,
            TopRim = 0.80,
            TopRecess = 0.30,
            BottomRound = 0.30,
            BottomRim = 0.60,
            SealRecess = 0.30,
            GrooveRadius = 0.30,
            GrooveHeight = 1.50,
            Vent = VentShape.Cross,
            VentWidth = 0.30,
        };
        ComponentModel model = capacitor.Build();
        // end example
        return model;
    }

    public static ComponentModel RadialRight()
    {
        // example: RadialRight
        // An 8 x 11.5 radial electrolytic lying to the right of its holes, the anode to the north,
        // its leads bent down 2.0 from the base.
        var capacitor = new RadialCapacitor
        {
            Name = "CAPPRD350W60D800H1150-R",
            Mounting = RadialMounting.Right,
            D = Dim.Range(8.0, 8.5, 8.0),
            L = Dim.Range(11.5, 13.0, 11.5),
            F = 3.5,
            LeadDiameter = Dim.Range(0.55, 0.65, 0.60),
            LeadProtrusion = 3.0,
            Standoff = 0,
            BendOffset = 2.0,
            BendRadius = 0.60,
            StripeAngle = 70,
            TopRound = 0.40,
            TopRim = 0.80,
            TopRecess = 0.30,
            BottomRound = 0.30,
            BottomRim = 0.60,
            SealRecess = 0.30,
            GrooveRadius = 0.30,
            GrooveHeight = 1.50,
            Vent = VentShape.Cross,
            VentWidth = 0.25,
        };
        ComponentModel model = capacitor.Build();
        // end example
        return model;
    }

    public static ComponentModel Led2835()
    {
        // example: Led2835
        // A 2835 white LED on two flat pads, from its drawing. The pads are entered as seen from
        // above (the drawing's bottom view mirrored), pin 1 the cathode on the left.
        var led = new PlccLed
        {
            Name = "LED350X280X70-2",
            Terminals = LedTerminals.Pads,
            L = Dim.Range(3.4, 3.6, 3.5),
            W = Dim.Range(2.7, 2.9, 2.8),
            A = Dim.Range(0.6, 0.8, 0.7),
            Housing = LedHousing.White,
            TopRound = 0.05,
            Pads =
            [
                LedPad.FromCorners(-1.75, -0.95, 0.27, 0.95),  // pin 1, cathode
                LedPad.FromCorners(0.79, -0.95, 1.75, 0.95),   // pin 2, anode
            ],
            PadThickness = 0.20,
            Cavity = LedCavity.ChamferedRect,
            CavityLength = 2.85,
            CavityWidth = 2.33,
            CavityCorner = 0.46,
            CavityDepth = 0.40,
            CavityDraft = 20,
            Fill = LedFill.Phosphor,
            FillRecess = 0,
            Mark = LedMark.Corner,
            MarkCorner = PackageCorner.TopLeft,
            MarkSize = 0.70,
            MarkDepth = 0.20,
            PinFunctions = ["K", "A"],
        };
        ComponentModel model = led.Build();
        // end example
        return model;
    }

    public static ComponentModel Led5050()
    {
        // example: Led5050
        // A 5050 RGB LED (PLCC-6): three J-leads each end, a black face and a diffused fill.
        var led = new PlccLed
        {
            Name = "LED500X500X160-6",
            Terminals = LedTerminals.JLeads,
            L = Dim.Range(4.8, 5.2, 5.0),
            W = Dim.Range(4.8, 5.2, 5.0),
            A = Dim.Range(1.4, 1.8, 1.6),
            Housing = LedHousing.Black,
            TopRound = 0.05,
            LeadsPerSide = 3,
            LeadPitch = 1.60,
            LeadWidth = Dim.Range(0.8, 1.0, 0.9),
            LeadThickness = 0.10,
            LeadExit = 0.50,
            FootLength = 0.80,
            Cavity = LedCavity.Round,
            CavityLength = 4.20,
            CavityDepth = 0.80,
            CavityDraft = 20,
            Fill = LedFill.Diffused,
            FillRecess = 0.05,
            Mark = LedMark.Corner,
            MarkCorner = PackageCorner.TopLeft,
            MarkSize = 0.60,
            MarkDepth = 1.00,
            PinFunctions = ["R-", "G-", "B-", "B+", "G+", "R+"],
        };
        ComponentModel model = led.Build();
        // end example
        return model;
    }

    public static ComponentModel ChipLed0603()
    {
        // example: ChipLed0603
        // A 0603 chip LED from its drawing: castellated ends, a clear lens 1.10 long at its base,
        // and the cathode's underside termination drawn with a tab toward the middle.
        var led = new ChipLed
        {
            Name = "LEDC1608X80",
            Mounting = ChipLedMounting.Top,
            L = Dim.Range(1.50, 1.70, 1.60),
            W = Dim.Range(0.70, 0.90, 0.80),
            A = Dim.Range(0.70, 0.90, 0.80),
            SubstrateThickness = 0.28,
            TerminalLength = Dim.Range(0.30, 0.50, 0.40),
            TopTerminalLength = 0.40,
            NotchDiameter = 0.30,
            CoatThickness = 0.03,
            Lens = ChipLedLens.Block,
            LensLength = 1.10,
            LensTopLength = 0.95,
            LensWidth = 0.80,
            LensRound = 0.10,
            Fill = LedFill.Clear,
            BottomMark = ChipLedBottomMark.Tab,
            BottomMarkSize = 0.25,
            AnodeFirst = false,
        };
        ComponentModel model = led.Build();
        // end example
        return model;
    }

    public static ComponentModel ChipLed0805()
    {
        // example: ChipLed0805
        // A 2.0 x 1.25 chip LED from its drawing, numbered as its maker numbers it: pin 1 the
        // anode. Plain ends, a clear lens 1.3 long at its base and 1.2 at its top, and a triangle
        // underneath pointing to the cathode.
        var led = new ChipLed
        {
            Name = "LEDC2012X75",
            Mounting = ChipLedMounting.Top,
            L = Dim.Range(1.90, 2.10, 2.00),
            W = Dim.Range(1.15, 1.35, 1.25),
            A = Dim.Range(0.65, 0.85, 0.75),
            SubstrateThickness = 0.25,
            TerminalLength = Dim.Range(0.30, 0.50, 0.40),
            TopTerminalLength = 0.40,
            NotchDiameter = 0,
            CoatThickness = 0.03,
            Lens = ChipLedLens.Block,
            LensLength = 1.30,
            LensTopLength = 1.20,
            LensWidth = 1.25,
            LensRound = 0.03,
            Fill = LedFill.Clear,
            BottomMark = ChipLedBottomMark.Triangle,
            BottomMarkSize = 0.50,
            AnodeFirst = true,
        };
        ComponentModel model = led.Build();
        // end example
        return model;
    }

    public static ComponentModel ChipLedReverse()
    {
        // example: ChipLedReverse
        // A reverse-mount chip LED from its drawing: the lens goes down through a hole in the
        // board, and the part solders by the terminations on its lens face.
        var led = new ChipLed
        {
            Name = "LEDC3412X110-RV",
            Mounting = ChipLedMounting.Reverse,
            L = Dim.Range(3.30, 3.50, 3.40),
            W = Dim.Range(1.15, 1.35, 1.25),
            A = Dim.Range(1.00, 1.20, 1.10),
            SubstrateThickness = 0.30,
            TerminalLength = Dim.Range(0.35, 0.65, 0.50),
            TopTerminalLength = Dim.Range(0.35, 0.65, 0.50),
            NotchDiameter = 0,
            CoatThickness = 0.03,
            Lens = ChipLedLens.Block,
            LensLength = 1.20,
            LensTopLength = 1.10,
            LensWidth = 1.25,
            LensRound = 0.05,
            Fill = LedFill.Clear,
            BottomMark = ChipLedBottomMark.Bar,
            BottomMarkSize = 0.20,
            AnodeFirst = false,
        };
        ComponentModel model = led.Build();
        // end example
        return model;
    }

    public static ComponentModel ChipLedRightAngle()
    {
        // example: ChipLedRightAngle
        // A right-angle chip LED from its drawing: a 3.2 x 1.0 substrate standing on its edge,
        // a clear domed lens 2.6 long on its face, shining along the board.
        var led = new ChipLed
        {
            Name = "LEDC3210X150-RA",
            Mounting = ChipLedMounting.RightAngle,
            L = Dim.Range(3.10, 3.30, 3.20),
            W = Dim.Range(0.90, 1.10, 1.00),
            A = Dim.Range(1.40, 1.60, 1.50),
            SubstrateThickness = 0.50,
            TerminalLength = 0.30,
            TopTerminalLength = 0.30,
            NotchDiameter = 0,
            CoatThickness = 0.03,
            Lens = ChipLedLens.Dome,
            LensLength = 2.60,
            LensWidth = 1.00,
            Fill = LedFill.Clear,
            BottomMark = ChipLedBottomMark.Bar,
            BottomMarkSize = 0.15,
            AnodeFirst = false,
        };
        ComponentModel model = led.Build();
        // end example
        return model;
    }

    public static ComponentModel ChipLedBicolour()
    {
        // example: ChipLedBicolour
        // A 3.0 x 3.0 red/green chip LED from its drawing, made to replace a SOT-23: three
        // castellated terminations 1.10 wide, the two anodes on the right end and the common
        // cathode in the middle of the left.
        var led = new ChipLed
        {
            Name = "LEDC3030X100-3",
            Mounting = ChipLedMounting.Top,
            L = Dim.Range(2.75, 3.25, 3.00),
            W = Dim.Range(2.75, 3.25, 3.00),
            A = Dim.Range(0.75, 1.25, 1.00),
            SubstrateThickness = 0.40,
            Terminals =
            [
                new(PackageSide.Right, 0.95, 1.10),   // pin 1, red anode
                new(PackageSide.Right, -0.95, 1.10),  // pin 2, green anode
                new(PackageSide.Left, 0, 1.10),       // pin 3, common cathode
            ],
            WrapRound = true,
            TerminalLength = 0.50,
            TopTerminalLength = 0.50,
            NotchDiameter = 0.60,
            CoatThickness = 0.03,
            Lens = ChipLedLens.Block,
            LensLength = 2.00,
            LensTopLength = 2.00,
            LensWidth = 3.00,
            LensRound = 0.05,
            Fill = LedFill.Clear,
            BottomMark = ChipLedBottomMark.None,
            PinFunctions = ["R+", "G+", "K"],
        };
        ComponentModel model = led.Build();
        // end example
        return model;
    }

    public static ComponentModel ChipLedRgbCastellated()
    {
        // example: ChipLedRgbCastellated
        // A 1.0 x 1.0 RGB chip LED from its drawing, entered as drawn from above: a termination in
        // each corner with a quarter-round castellation, pin 1 (the common anode) at the top right,
        // and the resin covering the whole top.
        var led = new ChipLed
        {
            Name = "LEDC1010X65-4",
            Mounting = ChipLedMounting.Top,
            L = Dim.Range(0.90, 1.10, 1.00),
            W = Dim.Range(0.90, 1.10, 1.00),
            A = 0.65,
            SubstrateThickness = 0.30,
            Terminals =
            [
                new(PackageSide.Right, 0.355, 0.29) { Castellation = ChipLedCastellation.Corner },   // pin 1
                new(PackageSide.Right, -0.355, 0.29) { Castellation = ChipLedCastellation.Corner },  // pin 2
                new(PackageSide.Left, -0.355, 0.29) { Castellation = ChipLedCastellation.Corner },   // pin 3
                new(PackageSide.Left, 0.355, 0.29) { Castellation = ChipLedCastellation.Corner },    // pin 4
            ],
            WrapRound = true,
            TerminalLength = 0.29,
            TopTerminalLength = 0.29,
            NotchDiameter = 0.20,
            CoatThickness = 0.03,
            Lens = ChipLedLens.Block,
            LensLength = 1.00,
            LensTopLength = 1.00,
            LensWidth = 1.00,
            LensRound = 0,
            Fill = LedFill.Diffused,
            BottomMark = ChipLedBottomMark.None,
            PinFunctions = ["A", "R", "G", "B"],
        };
        ComponentModel model = led.Build();
        // end example
        return model;
    }

    public static ComponentModel ChipLedRgbPads()
    {
        // example: ChipLedRgbPads
        // A 1.0 x 1.0 x 0.26 RGB chip LED from its drawing: four pads 0.35 square on the
        // underside only, the common anode pin 4 at the bottom right.
        var led = new ChipLed
        {
            Name = "LEDC1010X26-4",
            Mounting = ChipLedMounting.Top,
            L = 1.00,
            W = 1.00,
            A = 0.26,
            SubstrateThickness = 0.09,
            Terminals =
            [
                new(PackageSide.Left, -0.325, 0.35),   // pin 1
                new(PackageSide.Left, 0.325, 0.35),    // pin 2
                new(PackageSide.Right, 0.325, 0.35),   // pin 3
                new(PackageSide.Right, -0.325, 0.35),  // pin 4
            ],
            WrapRound = false,
            TerminalLength = 0.35,
            CoatThickness = 0.02,
            Lens = ChipLedLens.Block,
            LensLength = 1.00,
            LensTopLength = 1.00,
            LensWidth = 1.00,
            LensRound = 0,
            Fill = LedFill.Clear,
            BottomMark = ChipLedBottomMark.None,
            PinFunctions = ["B", "R", "G", "A"],
        };
        ComponentModel model = led.Build();
        // end example
        return model;
    }

    public static ComponentModel PowerDfnPads()
    {
        // example: PowerDfnPads
        // A 2 x 2 power MOSFET (PQFN 2x2) from its drawing: six terminals, an off-centre drain pad
        // with a pin-1 chamfer, and a source strip between pins 3 and 4. The pads are entered as
        // seen from above and numbered after the terminals: 7 the drain, 8 the source strip.
        var dfn = new FlatNoLead
        {
            Name = "PQFN-6-2X2",
            Kind = "PQFN",
            ND = 3,
            NE = 0,
            D = Dim.Range(1.90, 2.10, 2.00),
            E = Dim.Range(1.90, 2.10, 2.00),
            A = Dim.Range(0.80, 1.00, 0.90),
            A1 = Dim.Range(0.00, 0.05, 0.02),
            A3 = 0.203,
            Pitch = 0.65,
            LeadWidth = Dim.Range(0.25, 0.35, 0.30),
            L = Dim.Range(0.20, 0.30, 0.25),
            Pads =
            [
                new FlatNoLeadPad(0, 0.28, 1.20, 1.00)
                {
                    Corners = [new LandCorner(PackageCorner.TopLeft, LandCornerShape.Chamfer, 0.15)],
                },
                new FlatNoLeadPad(0, -0.735, 0.785, 0.23),
            ],
            PullBack = 0,
            RoundedTerminals = false,
            Pin1 = Pin1Mark.Dot,
            Pin1Diameter = 0.30,
        };
        ComponentModel model = dfn.Build();
        // end example
        return model;
    }

    public static ComponentModel JoinedPadDfn()
    {
        // example: JoinedPadDfn
        // A 2 x 2 MOSFET (U-DFN2020-6 Type E) from its drawing: a drain band one piece with
        // terminals 1, 2, 5 and 6, notched between them at each end, and a source strip beside the
        // gate (3) and source (4) terminals. Terminals 1, 2, 5 and 6 are shorter than 3 and 4, so
        // every terminal is placed.
        var dfn = new FlatNoLead
        {
            Name = "U-DFN2020-6-E",
            Kind = "DFN",
            D = Dim.Range(1.95, 2.05, 2.00),
            E = Dim.Range(1.95, 2.05, 2.00),
            A = Dim.Range(0.57, 0.63, 0.60),
            A1 = Dim.Range(0.00, 0.05, 0.03),
            A3 = 0.15,
            Terminals =
            [
                new FlatNoLeadTerminal(PackageSide.Left, -0.875, 0.65, 0.25, 0.30),   // 1, drain
                new FlatNoLeadTerminal(PackageSide.Left, -0.875, 0, 0.25, 0.30),      // 2, drain
                new FlatNoLeadTerminal(PackageSide.Left, -0.85, -0.65, 0.30, 0.30),   // 3, gate
                new FlatNoLeadTerminal(PackageSide.Right, 0.85, -0.65, 0.30, 0.30),   // 4, source
                new FlatNoLeadTerminal(PackageSide.Right, 0.875, 0, 0.25, 0.30),      // 5, drain
                new FlatNoLeadTerminal(PackageSide.Right, 0.875, 0.65, 0.25, 0.30),   // 6, drain
            ],
            Pads =
            [
                new FlatNoLeadPad(0, 0.325, 1.50, 0.95) { Joins = [1, 2, 5, 6] },   // 7, the drain band
                new FlatNoLeadPad(0.04, -0.65, 0.87, 0.235),                        // 8, the source strip
            ],
            PullBack = 0,
            Pin1 = Pin1Mark.Dot,
            Pin1Diameter = 0.25,
        };
        ComponentModel model = dfn.Build();
        // end example
        return model;
    }

    public static ComponentModel TurnedPadSon()
    {
        // example: TurnedPadSon
        // A 1 x 1 four-terminal X2SON whose thermal pad is a 0.48 square turned 45 degrees. Each
        // terminal is bevelled on the corner that faces the pad.
        var son = new FlatNoLead
        {
            Name = "X2SON-4",
            Kind = "X2SON",
            D = Dim.Range(0.95, 1.05, 1.00),
            E = Dim.Range(0.95, 1.05, 1.00),
            A = Dim.Range(0.32, 0.40, 0.36),
            A1 = Dim.Range(0.00, 0.05, 0.02),
            A3 = 0.10,
            Terminals =
            [
                new FlatNoLeadTerminal(PackageSide.Left, -0.365, 0.325, 0.27, 0.25)
                {
                    Corners = [new LandCorner(PackageCorner.BottomRight, LandCornerShape.Chamfer, 0.20)],
                },
                new FlatNoLeadTerminal(PackageSide.Left, -0.365, -0.325, 0.27, 0.25)
                {
                    Corners = [new LandCorner(PackageCorner.TopRight, LandCornerShape.Chamfer, 0.20)],
                },
                new FlatNoLeadTerminal(PackageSide.Right, 0.365, -0.325, 0.27, 0.25)
                {
                    Corners = [new LandCorner(PackageCorner.TopLeft, LandCornerShape.Chamfer, 0.20)],
                },
                new FlatNoLeadTerminal(PackageSide.Right, 0.365, 0.325, 0.27, 0.25)
                {
                    Corners = [new LandCorner(PackageCorner.BottomLeft, LandCornerShape.Chamfer, 0.20)],
                },
            ],
            Pads = [new FlatNoLeadPad(0, 0, 0.48, 0.48) { Rotation = 45 }],
            PullBack = 0,
            Pin1 = Pin1Mark.Dot,
            Pin1Diameter = 0.12,
        };
        ComponentModel model = son.Build();
        // end example
        return model;
    }

    public static ComponentModel PlacedTerminalsDfn()
    {
        // example: PlacedTerminalsDfn
        // A 2 x 3 synchronous buck (V-DFN3020-13) from its drawing, seen from above: a large VIN
        // terminal (1, notched R0.15 at its inner top corner) and a GND terminal (8) at the top of
        // each side, three small terminals below each, and the switch-node strip (9) running out to
        // the top end between them.
        var dfn = new FlatNoLead
        {
            Name = "V-DFN3020-13",
            Kind = "DFN",
            D = 3.00,
            E = 2.00,
            A = Dim.Range(0.80, 0.90, 0.85),
            A1 = Dim.Range(0.00, 0.05, 0.02),
            A3 = 0.203,
            Terminals =
            [
                new FlatNoLeadTerminal(PackageSide.Left, -0.70, 0.6625, 0.60, 1.375)
                {
                    Corners = [new LandCorner(PackageCorner.TopRight, LandCornerShape.Notch, 0.15)],
                },
                new FlatNoLeadTerminal(PackageSide.Left, -0.80, -0.375, 0.40, 0.20),
                new FlatNoLeadTerminal(PackageSide.Left, -0.80, -0.825, 0.40, 0.20),
                new FlatNoLeadTerminal(PackageSide.Left, -0.80, -1.275, 0.40, 0.20),
                new FlatNoLeadTerminal(PackageSide.Right, 0.80, -1.275, 0.40, 0.20),
                new FlatNoLeadTerminal(PackageSide.Right, 0.80, -0.825, 0.40, 0.20),
                new FlatNoLeadTerminal(PackageSide.Right, 0.80, -0.375, 0.40, 0.20),
                new FlatNoLeadTerminal(PackageSide.Right, 0.70, 0.6625, 0.60, 1.375),
                new FlatNoLeadTerminal(PackageSide.Top, 0, 0.7375, 0.20, 1.525),
            ],
            PullBack = 0,
            Pin1 = Pin1Mark.Dot,
            Pin1Diameter = 0.23,
        };
        ComponentModel model = dfn.Build();
        // end example
        return model;
    }

    public static ComponentModel To92Formed()
    {
        // example: To92Formed
        // TI's LP package (drawing 4215214) with its leads formed out to 2.54 at the board: the
        // centre lead straight, the outer two splaying out at 45 degrees on the way down.
        var to92 = new To92
        {
            Name = "TO-92-3-F254",
            Kind = "TO-92",
            Leads = 3,
            E = Dim.Range(4.44, 5.21, 4.83),
            D = Dim.Range(3.17, 4.19, 3.68),
            A = Dim.Range(4.32, 5.34, 4.83),
            A1 = 3.00,
            E1 = 4.20,
            D1 = Dim.Range(2.03, 2.67, 2.35),
            Pitch = 1.27,
            FormedPitch = 2.54,
            LeadWidth = Dim.Range(0.38, 0.55, 0.46),
            LeadThickness = Dim.Range(0.35, 0.43, 0.39),
            L = 12.70,
            FormHeight = 0.70,
            SplayAngle = 45,
            BendRadius = 0.46,
            TopRound = 0.20,
        };
        ComponentModel model = to92.Build();
        // end example
        return model;
    }

    public static ComponentModel SemiShieldedInductor()
    {
        // example: SemiShieldedInductor
        var srn = new WireWoundInductor
        {
            Name = "INDM6060X450N",
            Style = InductorStyle.SemiShielded,
            L = Dim.Range(5.8, 6.2, 6.0),
            W = Dim.Range(5.8, 6.2, 6.0),
            H = 4.50,
            TerminalWidth = 6.00,
            TerminalLength = 1.75,
            TerminalThickness = 0.10,
            BaseHeight = 1.35,
            TopFlangeHeight = 0.99,
            TopFlangeLength = 6.00,
            TopFlangeWidth = 6.00,
            FlangeRadius = 3.40,
            TopFlangeRadius = 3.40,
            WaistInset = 0.35,
            WireNotchWidth = 1.40,
            WireNotchDepth = 0.30,
            TopRound = 0.15,
        };
        ComponentModel model = srn.Build();
        // end example
        return model;
    }

    public static ComponentModel BumpedDie()
    {
        // example: BumpedDie
        // An eGaN-style flip-chip FET: a 2.10 x 1.60 die 0.68 thick on low flat bumps 0.12 tall,
        // a round gate bump and three solder bars.
        var die = new BumpedDie
        {
            Name = "DIE210X160-4",
            Kind = "DIE",
            E = 2.10,
            D = 1.60,
            DieThickness = 0.68,
            BumpHeight = 0.12,
            BumpShape = DieBumpShape.Flat,
            Terminals =
            [
                DieTerminal.Bump("G", -0.75, 0.55, 0.25),
                DieTerminal.Bar("S1", 0.20, 0.55, 1.40, 0.25),
                DieTerminal.Bar("D", 0, 0, 1.90, 0.25),
                DieTerminal.Bar("S2", 0, -0.55, 1.90, 0.25),
            ],
        };
        ComponentModel model = die.Build();
        // end example
        return model;
    }

    public static ComponentModel Toll()
    {
        // example: Toll
        // A TOLL-style power MOSFET: a 9.90 x 10.38 body, the gate (pin 1) and seven source leads
        // on the left at 1.20 pitch, the sources joined by a comb along the body's edge, and on the
        // right the drain tab, one piece with a long exposed drain pad (6.95 of underside from its tip).
        var toll = new SotFlatLead
        {
            Name = "TOLL-8",
            Kind = "TOLL",
            Leads =
            [
                new(PackageSide.Left, 4.20), new(PackageSide.Left, 3.00), new(PackageSide.Left, 1.80), new(PackageSide.Left, 0.60),
                new(PackageSide.Left, -0.60), new(PackageSide.Left, -1.80), new(PackageSide.Left, -3.00), new(PackageSide.Left, -4.20),
                new(PackageSide.Right, 0, 8.00),
            ],
            D = Dim.Range(10.28, 10.48, 10.38),
            E1 = Dim.Range(9.80, 10.00, 9.90),
            E = Dim.Range(11.48, 11.88, 11.68),
            A = Dim.Range(2.20, 2.40, 2.30),
            A1 = 0,
            Pitch = 1.20,
            LeadWidth = 0.80,
            LeadThickness = 0.50,
            L = 0.30,
            Draft = 8,
            TopRound = 0.10,
            BottomRound = 0,
            CornerRadius = 0,
            LeadCombs = [new LeadComb([2, 3, 4, 5, 6, 7, 8], 0.45)],
            E2 = 5.76,
            D2 = 8.00,
            PadX = 1.77,
            PadY = 0,
            PadJoins = [9],
            Pin1 = Pin1Mark.Dot,
            Pin1Diameter = 0.80,
        };
        ComponentModel model = toll.Build();
        // end example
        return model;
    }

    public static ComponentModel Lfpak56()
    {
        // example: Lfpak56
        // Nexperia's LFPAK56 (SOT669): a 4.60 x 5.10 body 1.00 tall, four gull-wing leads at 1.27
        // on the left, and the mounting base flush with the underside, 3.60 of it exposed and 4.015
        // wide out of the body, slotted three times across the body's edge. A dimple marks pin 1.
        var lfpak = new PowerTabPackage
        {
            Name = "LFPAK56",
            Kind = "LFPAK56",
            Leads = 4,
            D = 4.60,
            E = 5.10,
            H = 6.05,
            A = Dim.Range(0.95, 1.10, 1.00),
            Pitch = 1.27,
            LeadWidth = 0.425,
            LeadThickness = 0.22,
            L = 0.60,
            ExitHeight = 0.61,
            BendRadius = 0.15,
            TabWidth = 3.60,
            TabPlateWidth = 4.015,
            TabThickness = 0.27,
            TabProtrusion = 0.40,
            TabLength = 3.70,
            TabSlots =
            [
                new TabSlot(2.12, 1.27, 0.56, 0.85) { CornerRadius = 0.15 },
                new TabSlot(2.12, 0, 0.56, 0.85) { CornerRadius = 0.15 },
                new TabSlot(2.12, -1.27, 0.56, 0.85) { CornerRadius = 0.15 },
            ],
            Draft = 5,
            TopRound = 0.10,
            Pin1 = Pin1Mark.Dimple,
            Pin1Diameter = 0.80,
        };
        ComponentModel model = lfpak.Build();
        // end example
        return model;
    }

    public static ComponentModel Soic8ExposedPad()
    {
        // example: Soic8ExposedPad
        // A PowerPAD SOIC-8 (HSOIC-8) from its drawing: an ordinary gull-wing SOIC-8 with the lead
        // frame's paddle showing through the underside, flush with the moulding. The pad is pin 9.
        var soic = new Soic
        {
            Name = "HSOIC-8-EP",
            PinsPerSide = 4,
            D = Dim.Range(4.80, 5.00, 4.90),
            E1 = Dim.Range(3.80, 4.00, 3.90),
            E = Dim.Range(5.80, 6.20, 6.00),
            A = 1.70,
            A1 = Dim.Range(0.00, 0.15, 0.075),
            Pitch = 1.27,
            LeadWidth = Dim.Range(0.31, 0.51, 0.41),
            LeadThickness = Dim.Range(0.10, 0.25, 0.175),
            L = Dim.Range(0.40, 1.27, 0.635),
            D2 = Dim.Range(2.50, 3.10, 2.80),
            E2 = Dim.Range(2.00, 2.60, 2.30),
            PadStandoff = Dim.Range(0.00, 0.15, 0.075),   // flush with the moulding: the same as A1
            Form = LeadForm.GullWing,
            Draft = 7,
            ExitHeight = 0.75,
            TopRound = 0.10,
            BottomRound = 0.05,
            CornerRadius = 0,
            BendRadius = 0.20,
            Pin1 = Pin1Mark.Dimple,
            Pin1Diameter = 0.70,
        };
        ComponentModel model = soic.Build();
        // end example
        return model;
    }

    public static ComponentModel MicroXAmplifier()
    {
        // example: MicroXAmplifier
        // Qorvo (RFMD) NBB-300: an octagonal ceramic body 1.78 across the flats, 5.08 over the
        // leads, the RF leads (1 and 3) 0.51 wide and the ground leads 1.02; a dark lid on a white base.
        var amp = new MicroX
        {
            Name = "NBB-300",
            BodyShape = MicroXBody.Octagon,
            BodyAcross = 1.78,
            A = 1.40,
            LeadSpan = 5.08,
            LeadSpanY = 5.08,
            LeadWidth = 1.02,
            PinWidths = new Dictionary<int, Dim> { [1] = 0.51, [3] = 0.51 },
            LeadThickness = 0.13,
            LeadReach = 0.60,
            Pin1Chamfer = 0.20,
            LidHeight = 0.65,
            BodyColour = Appearance.FromHex("#F1EFE8", "white ceramic"),
            LidColour = Appearance.FromHex("#242424", "black lid"),
        };
        ComponentModel model = amp.Build();
        // end example
        return model;
    }

    public static ComponentModel MiniCircuitsTransformer()
    {
        // example: MiniCircuitsTransformer
        // Mini-Circuits TC1-1-13MG2+ (case AT224-3): a binocular core on a white plastic base with
        // folded leads. Pin 5's place is empty and pin 2 is not connected. The drawing has the rows
        // at the top and bottom, numbered clockwise: Clockwise numbers them so here, on the left
        // and right.
        var transformer = new RfTransformer
        {
            Name = "TC1-1-13MG2+",
            D = 3.81,
            E = 3.81,
            E1 = 3.61,
            A = 3.81,
            TerminalStyle = RfTerminalStyle.Wrapped,
            PinsPerSide = 3,
            Pitch = 1.27,
            Omit = [5],
            NumberByPlace = true,
            Clockwise = true,
            TerminalWidth = 0.64,
            TerminalLength = 0.76,
            TopLength = 0.76,
            TerminalThickness = 0.10,
            BaseThickness = 0.64,
            Core = RfCoreShape.Binocular,
            CoreAxis = RfCoreAxis.AcrossRows,
            CoreLength = 1.80,
            CoreWidth = 3.20,
            CoreRound = 0.80,
            HoleDiameter = 0.84,
            HoleSpacing = 1.60,
            GlueThickness = 0.05,
            GlueSpread = 0.10,
            WireDiameter = 0.09,
            Turns = 5,
            Unwired = ["2"],
        };
        ComponentModel model = transformer.Build();
        // end example
        return model;
    }

    public static ComponentModel MacomPowerDivider()
    {
        // example: MacomPowerDivider
        // MACOM MAPD-011002: a two-way power divider, a ring core on a green laminate base with
        // castellated terminals, numbered clockwise as the datasheet draws them.
        var divider = new RfTransformer
        {
            Name = "MAPD-011002",
            D = 4.35,
            E = 4.21,
            A = 2.95,
            TerminalStyle = RfTerminalStyle.Castellated,
            PinsPerSide = 3,
            Pitch = 1.27,
            Clockwise = true,
            TerminalWidth = 0.76,
            TerminalLength = 0.90,
            TopLength = 0.90,
            TerminalThickness = 0.035,
            CastellationDiameter = 0.50,
            TerminalColour = Appearance.FromHex("#D4AF37", "gold"),
            BaseThickness = 0.50,
            BaseColour = Appearance.FromHex("#3E8E3A", "green laminate"),
            Core = RfCoreShape.Ring,
            CoreAxis = RfCoreAxis.AcrossRows,
            CoreLength = 1.90,
            CoreWidth = 3.00,
            CoreRound = 0.90,
            RingWall = 0.70,
            GlueThickness = 0.06,
            GlueSpread = 0.10,
            WireDiameter = 0.10,
            Turns = 5,
            WireColours = [Appearance.FromHex("#B87333", "copper wire")],
        };
        ComponentModel model = divider.Build();
        // end example
        return model;
    }
}
