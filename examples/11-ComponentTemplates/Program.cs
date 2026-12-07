// Component templates: standard packages from their drawing dimensions
// ======================================================================
// OriginalCircuit.Mech.STEP.Components has a template for each common package family. A template
// is a record of the drawing's dimensions under their JEDEC/IPC names; Build() makes an exact
// multi-body part in the component convention (origin at the body centre, Z = 0 on the seating
// plane, pin 1 at the top left), checks it against its envelope, finds each terminal's contact
// on the seating plane, and reports every value it had to assume.
//
// This example builds one of each, writes them as STEP files with their build reports, and
// renders a contact sheet of the lot.
//
//   OriginalCircuit.Mech.STEP.Components — templates, ComponentModel, BuildReport, Terminal
//   OriginalCircuit.Mech.STEP.Render     — the gallery

using OriginalCircuit.Mech.STEP.Components;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Render;
using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Tessellation;
using OriginalCircuit.Mech.STEP.Topology;
using Path = System.IO.Path;

string outDir = Path.Combine(Directory.GetCurrentDirectory(), "output");
Directory.CreateDirectory(outDir);

// ---------------------------------------------------------------------------
// 1. Presets: the common sizes, with the drawing's tolerances
// ---------------------------------------------------------------------------
var parts = new List<PackageTemplate>
{
    ChipPassive.Resistor("0603"),
    ChipPassive.Capacitor("0805"),
    ChipPassive.Inductor("0402"),
    ChipArray.Quad("0603"),
    ChipArray.Quad("0603", ChipArrayStyle.Concave),
    MouldedCapacitor.Case("B"),
    AluminiumElectrolytic.Can(6.3, 5.4),
    AluminiumElectrolytic.Can(10, 10.2),
    RadialCapacitor.Electrolytic(6.3, 11),
    RadialCapacitor.Electrolytic(8, 11.5, RadialMounting.Right),
    WireWoundInductor.Shielded(6, 3),
    WireWoundInductor.Unshielded(5.8, 5.2, 4.5),
    MouldedCapacitor.Case("D", CapacitorDielectric.Polymer),
    Sod.Sod123(),
    Sod.Sod123F(),
    Sod.Sma(),
    Sod.Smc(),
    Sot23.Standard(3),
    Sot23.Standard(6),
    SotFlatLead.Sot563(),
    Sot143.Sot143B(),
    Sot223.Standard(),
    Sot89.Standard(),
    PowerTabPackage.Dpak(),
    PowerTabPackage.D2pak(7),
    Soic.Narrow(8),
    Sop.Tssop(20),
    Sop.Msop(10),
    QuadFlatPack.Lqfp(48, 7, 0.5),
    FlatNoLead.Qfn(32, 5, 0.5),
    FlatNoLead.Dfn(8, 3, 3, 0.65),
    Bga.Fbga(8, 8, 0.8, 7, 7),
    Bga.Wlcsp(4, 4, 0.4, 1.9, 1.9),
    CrystalPackage.Oscillator("3225"),
    PlccLed.Standard("2835"),
    PlccLed.Standard("5050"),
    ChipLed.Standard("0603"),
    ChipLed.Standard("1206") with { Mounting = ChipLedMounting.RightAngle, Lens = ChipLedLens.Dome },
};

// ---------------------------------------------------------------------------
// 2. Your own dimensions: every value is a Dim, so a plain number, a range or an assumption
// ---------------------------------------------------------------------------
// A SOT-23 with four leads (the middle place on each side empty), from its drawing.
parts.Add(Sot23.Standard(6) with { Name = "SOT-23-4", Omit = [2, 5] });

// A QFN whose terminals stop 0.1 short of the sawn edge, with half-round inner ends.
parts.Add(FlatNoLead.Qfn(24, 4, 0.5) with { Name = "QFN-24-PULLBACK", PullBack = 0.1, RoundedTerminals = true });

// A land grid array: a 6 x 6 grid at 0.8 pitch on a laminate substrate under a moulded cap, the
// corner land left off. The lands take BGA names (A1 at the top left).
parts.Add(new Lga { D = 5, E = 5, A = 0.9, SubstrateThickness = 0.3, Pitch = 0.8, Rows = 6, Columns = 6, LandSize = 0.4, Omit = ["A1"] });

// A perimeter LGA: QFN-like lands inset from the edge, with a central pad.
parts.Add(new Lga { Name = "LGA-16-PERIMETER", D = 3, E = 3, A = 1.0, Pitch = 0.5, ND = 4, NE = 4, LeadWidth = 0.25, L = 0.35, D2 = 1.2, E2 = 1.2 });

// A memory-style BGA: 16 rows of 9 balls at 0.8 pitch with the middle three columns left out.
// Blocks of the grid are named by their corners; rows run A to T, skipping I, O, Q and S.
parts.Add(Bga.Fbga(16, 9, 0.8, 13, 7.5) with { Omit = ["A4:T6"] });

// A 5.0 x 3.2 TCXO from its drawing: pads 1.1 x 0.7 with gaps of 2.6 and 1.6 (pitch = gap + pad),
// and a pair of rectangular castellations in the middle of each long side.
parts.Add(CrystalPackage.Oscillator("5032") with
{
    Name = "TCXO-5032",
    Kind = "TCXO",
    A = 1.5,
    PadLength = 1.1, PadWidth = 0.7, PitchX = 3.7, PitchY = 2.3,
    LidInset = 0.25,
    Castellations =
    [
        new Castellation(PackageSide.Bottom, -0.35, 0.35, Depth: 0.12), new Castellation(PackageSide.Bottom, 0.35, 0.35, Depth: 0.12),
        new Castellation(PackageSide.Top, -0.35, 0.35, Depth: 0.12), new Castellation(PackageSide.Top, 0.35, 0.35, Depth: 0.12),
    ],
});

var images = new List<Image>();
foreach (PackageTemplate template in parts)
{
    ComponentModel model = template.Build();
    string name = model.Part.Name;
    File.WriteAllText(Path.Combine(outDir, $"{name}.step"), model.ToStep().ToText());
    File.WriteAllText(Path.Combine(outDir, $"{name}.txt"), model.Report.ToText());
    Console.WriteLine($"{name,-24} {model.Terminals.Count,3} terminals  {model.Envelope.Length:0.00} x {model.Envelope.Width:0.00} x {model.Envelope.Height:0.00}  {model.Report.Assumptions.Count,2} assumed");

    // ---------------------------------------------------------------------------
    // 3. Render: through STEP, exactly as another tool would read it
    // ---------------------------------------------------------------------------
    var step = new StepModel(model.ToStep());
    images.Add(Renderer.RenderModel(step, new RenderOptions
    {
        Width = 360,
        Height = 300,
        Background = new Rgba(0.93, 0.94, 0.95),
        Ambient = 0.35,
        ViewDirection = new Vec3(0.9, 1.1, -0.9), // from the front left, above: pin 1 in view
    }, new TessellationOptions { ChordTolerance = 0.002 }));
}

Image sheet = ContactSheet(images, columns: 5);
sheet.SavePng(Path.Combine(outDir, "gallery.png"));
Console.WriteLine($"\n{parts.Count} parts, their reports and gallery.png written to {outDir}");

static Image ContactSheet(IReadOnlyList<Image> tiles, int columns)
{
    int w = tiles[0].Width, h = tiles[0].Height, rows = (tiles.Count + columns - 1) / columns;
    var sheet = new Image(columns * w, rows * h, new Rgba(1, 1, 1));

    // Fill the sheet with the tiles' background (their corner pixel), so a short last row matches.
    for (int p = 0; p < sheet.Width * sheet.Height; p++)
    {
        Array.Copy(tiles[0].Pixels, 0, sheet.Pixels, p * 4, 4);
    }

    for (int i = 0; i < tiles.Count; i++)
    {
        int ox = (i % columns) * w, oy = i / columns * h;
        for (int y = 0; y < h; y++)
        {
            Array.Copy(tiles[i].Pixels, y * w * 4, sheet.Pixels, (((oy + y) * sheet.Width) + ox) * 4, w * 4);
        }
    }

    return sheet;
}
