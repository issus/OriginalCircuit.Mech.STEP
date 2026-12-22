# Component templates

`OriginalCircuit.Mech.STEP.Components` builds standard electronic packages from the dimensions
on their drawings. This folder documents each template: what it builds, every parameter it
takes, the presets it offers, and a complete example that sets every dimension.

Every manufacturer draws the same package with slightly different nominal dimensions. The
presets carry the JEDEC or EIA values, which are a good start. For a component library, enter
each manufacturer's drawing in full, as the examples here do.

## The templates

| Document | Template | Packages |
| --- | --- | --- |
| [Chip passives](chip-passive.md) | `ChipPassive` | Chip resistors, MLCCs, chip inductors and ferrite beads, 01005 to 2512 |
| [Metal-frame MLCCs](metal-frame-capacitor.md) | `MetalFrameCapacitor` | TDK CKG MegaCap, KEMET KPS, Murata KRM: one or two MLCC chips between J-lead metal frames |
| [Chip arrays](chip-array.md) | `ChipArray` | Resistor and capacitor arrays, convex and concave |
| [Moulded capacitors](moulded-capacitor.md) | `MouldedCapacitor` | Tantalum, niobium-oxide and polymer chip capacitors (EIA cases), wraparound, undertab, or leadframeless with plated caps or L-shaped plates |
| [Stacked capacitors](stacked-capacitor.md) | `StackedCapacitor` | Stacks of moulded chip capacitors in metal frames (Vishay T54 M2, E2–E6, 3E, 6E) |
| [Aluminium electrolytics](aluminium-electrolytic.md) | `AluminiumElectrolytic` | V-chip cans on a seat plate, with a cross, Y or K top vent |
| [Radial electrolytics](radial-capacitor.md) | `RadialCapacitor` | Through-hole radial electrolytics, standing or lying left or right of their holes |
| [Wire-wound inductors](wire-wound-inductor.md) | `WireWoundInductor` | Shielded and unshielded (drum-core) power inductors |
| [Wire-wound chip inductors](wire-wound-chip-inductor.md) | `WireWoundChipInductor` | RF chip coils: a ceramic former with flanges on the terminals, the winding round its barrel, an optional top coat |
| [Four-terminal wound chips](four-terminal-chip-coil.md) | `FourTerminalChipCoil` | Wound baluns and common-mode chokes on a drum core, two terminals per flange (TDK ATB/ACM, Murata DLW, Bourns SRF) |
| [Diodes](sod.md) | `Sod` | SOD-123/323/523, SOD-123F/323F, SMA/SMB/SMC |
| [Dual-row packages](dual-row-packages.md) | `DualRowPackage` | The parameters and lead placement shared by the six templates below |
| [SOIC](soic.md) | `Soic` | SOIC narrow (MS-012) and wide (MS-013), with or without an exposed pad |
| [SOP family](sop.md) | `Sop` | TSSOP, MSOP, SSOP, TSOP II, SOP |
| [SOT-23](sot23.md) | `Sot23` | SOT-23-3/5/6/8, SC-70, SC-88, any gull-wing SOT |
| [Flat-lead SOT](sot-flat-lead.md) | `SotFlatLead` | SOT-563, SOT-666, SOT-723, SOT-23F, SC-89; flat-lead power packages (PowerDI, CFP, TOLL, HSOF, TO-277A) |
| [SOT-143](sot143.md) | `Sot143` | SOT-143, SOT-343 (wide pin 1) |
| [SOT-223](sot223.md) | `Sot223` | SOT-223 with three or five leads and a tab lead |
| [SOJ](dual-row-packages.md#soj-j-lead-packages) | `Soj` | Small-outline J-lead packages, 300 and 400 mil |
| [SOT-89](sot89.md) | `Sot89` | SOT-89 (TO-243), SOT-89-5 |
| [Power tab packages](power-tab-package.md) | `PowerTabPackage` | DPAK (TO-252), D²PAK (TO-263), LFPAK |
| [Quad flat packs](quad-flat-pack.md) | `QuadFlatPack` | QFP, LQFP, TQFP, with or without an exposed pad |
| [Flat no-lead packages](flat-no-lead.md) | `FlatNoLead` | QFN, DFN, SON, power DFNs with placed terminals and pads |
| [Dual in-line packages](dip.md) | `Dip` | PDIP, 300 and 600 mil, through-hole, with omitted places |
| [TO-92](to-92.md) | `To92` | TO-92 (TO-226), two or three leads, straight or formed out to a wider pitch |
| [Flange-mount packages](to-220.md) | `To220` | TO-220 and many-lead kin: tab with mounting hole, straight, jogged (staggered) or horizontal leads |
| [Metal cans](to-can.md) | `ToCan` | TO-18, TO-46, TO-5, TO-39 and many-lead cans: header with key tab, can and rim, leads on a circle |
| [Pin headers](pin-header.md) | `PinHeader` | Male breakaway pin headers: through-hole or surface mount, vertical or right angle, mixed per row, with an optional pick-and-place cap |
| [Leadless ceramic chip carriers](lccc.md) | `Lccc` | LCCC (JEDEC MS-004, TI FK): castellated terminals on four sides, gold lid, index chamfer |
| [Land grid arrays](lga.md) | `Lga` | LGA grids, perimeter LGAs, explicit land lists |
| [Ball grid arrays](bga.md) | `Bga` | FBGA, PBGA, flip-chip BGA (lidded or bare die), WLCSP, on balls or copper pillars |
| [Bumped bare dies](bumped-die.md) | `BumpedDie` | Bare flip-chip dies (EPC eGaN) on round bumps and stadium solder bars placed one by one |
| [Crystals and oscillators](crystal.md) | `CrystalPackage` | Ceramic SMD crystals and oscillators, 2016 to 7050, two or four pads |
| [RF transformers](rf-transformer.md) | `RfTransformer` | Core-and-wire RF transformers, baluns and splitters (Mini-Circuits TC/TCP, MACOM MABA/MAPD): a ferrite core glued on a base, wound and wired to folded, castellated or gull-wing terminals |
| [Micro-X](micro-x.md) | `MicroX` | Micro-X ceramic RF packages (Qorvo NBB-300): an octagonal or round body, four flat leads in a cross |
| [Top-emitting LEDs](plcc-led.md) | `PlccLed` | EMC LEDs on flat pads (2835, 3030) and PLCC LEDs on J-leads (3528, 5050) |
| [DO-218 power diodes](do218.md) | `Do218` | DO-218AB and DO-218AC rectifiers and TVS diodes: heat sink underneath, J-bend lead, cathode band |
| [MELF parts](melf.md) | `Melf` | MELF, MiniMELF (SOD-80) and MicroMELF diodes and resistors: glass or plastic body, end caps, cathode band |
| [Chip diodes](chip-diode.md) | `ChipDiode` | Lens-less chip Schottky and switching diodes (0201 to 1206), wrap-round or underside terminations, cathode band |
| [Chip LEDs](chip-led.md) | `ChipLed` | Chip LEDs (0603, 0805, 1206, multi-colour 1010): top-emitting, reverse-mount and right-angle |
| [LED lens colours](led-lens-colours.md) | `LedLensBands` | Lenses tinted by their emitters' colours, striped for multi-colour parts, for the LED templates and hand-built bodies |

## Working with a template

A template is a C# record. Its properties are named after the symbols on the package drawing:
`D`, `E1`, `A1`, `b` (as `LeadWidth`), `L` and so on. Set them and call `Build()`:

```csharp
using OriginalCircuit.Mech.STEP.Components;

ComponentModel model = Soic.Narrow(8).Build();   // a preset
model.ToStep().Save("soic-8.step");
```

Every preset returns an ordinary template, so you can change any dimension with `with`:

<!-- example: PresetOverride -->
```csharp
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
```

### Dimensions

Every dimension is a `Dim`, in millimetres (degrees for drafts). There are four ways to write
one:

| Form | Meaning |
| --- | --- |
| `0.65` | A plain number: a value read off the drawing, with no tolerance |
| `Dim.Range(0.31, 0.51, 0.41)` | The drawing's minimum, maximum and nominal (the nominal defaults to the middle) |
| `Dim.Assumed(0.30, "why")` | A value the drawing does not give, with the reason |
| `Dim.Derived(1.20, "why")` | A value computed from other dimensions |

Normal builds use the nominal value. A maximum-material build uses each range's maximum, which
gives the largest body the drawing allows. Give ranges wherever the drawing has them, so that
build is possible.

Properties typed `Dim` are required. Properties typed `Dim?` are optional: leave one out and the
template picks a typical or proportional value and records it as an assumption. Each document's
parameter table gives the value used when a property is left out.

### Reading the build report

`model.Report` records everything the build used:

- `Dimensions`: every value, in the order the build used them. Each one carries its `Unit`:
  `DimensionUnit.Millimetre` for lengths (nearly all of them), `Degree` for drafts and angles
  such as a sleeve's stripe, and `Count` for plain numbers such as a coil's turns.
  `UnitSymbol` gives "mm", "°" or nothing.
- `Assumptions`: the values that did not come from the drawing. A **full parameter set**
  leaves this list empty, apart from values the template derives from others.
- `Warnings`: for example, a gull-wing foot shortened to fit, or the part falling short of its
  envelope.
- `Degradations`: cosmetic features (rounds, dimples, bands) that fell back to a simpler form
  or were skipped.

`model.Report.ToText()` prints all of it, marking angles with a degree sign. For library work, aim for a report with no
assumptions and no warnings. Every complete example in these documents meets that bar, and the
test suite keeps them that way.

### Build options

<!-- example: BuildOptions -->
```csharp
// The largest body the drawing allows, without cosmetic detail, in custom colours.
var options = new ComponentBuildOptions(
    Variant: BuildVariant.MaxMaterial,
    Detail: DetailLevel.Simplified,
    Palette: Palette.Default with { Epoxy = Appearance.FromHex("#202020", "epoxy") });
ComponentModel model = FlatNoLead.Qfn(32, 5, 0.5).Build(options);
```

- `Variant`: `Nominal` (the default) or `MaxMaterial`. Maximum material can produce warnings
  where the drawing's maxima contradict each other, such as the largest L not fitting beside
  the widest body.
- `Detail`: `Full` (the default) or `Simplified`, which skips rounds, dimples, pin-1 marks and
  printed bands for lighter models.
- `Palette`: the colours. Change any entry with `Palette.Default with { … }`. An entry can be
  translucent: `Appearance` has a `Transparency`, 0 (opaque) to 1.

### Conventions every template follows

- **Origin and axes.** The origin is at the body's centre, with Z = 0 on the seating plane and
  Z up. Through-hole parts put the origin midway between their holes, Z = 0 on the top of the
  board, and run their leads on below it.
- **Orientation.** Pin 1 is at the top left (IPC-7351 zero orientation). Dual-row packages have
  their rows along Y. Tab packages (SOT-89, DPAK) have their leads on the left and the tab on
  the right.
- **Rotation.** Every template has a `Rotation` property: degrees anticlockwise (seen from
  above) from the IPC orientation, in multiples of 90. Use it to match the part's orientation in
  its carrier tape. The envelope and terminals turn with the part.
- **Offset.** Every template also has an `Offset` property: a move in plan (X, Y in mm), made
  after the rotation. Use it to put the origin where a footprint has it, such as a through-hole
  part's body centre instead of its lead row. The envelope and terminals move with the part.
- **Pin numbering.** Pins are numbered from the top of the left side, down the left, along the
  bottom (quad packages), up the right, and back along the top. An exposed pad is numbered one
  past the last pin, with function `"pad"`. Grid arrays (LGA, BGA) name their terminals the
  JEDEC way instead: rows lettered from the top, columns numbered from the left, A1 at the top
  left.
- **Bodies.** Each piece is a named body in the part: `body`, `pin1`, `pin2`, …, `pad`, `tab`
  and so on. Each terminal's seating contact is found from its body's faces on Z = 0. A solder
  ball touches the plane at a point, so its contact is its outline in plan.
- **Envelope.** The build checks the part against its envelope. It fails if the part reaches
  outside the envelope, and records a warning if the part falls short of it.
- **Names.** `Name` sets the part name. Without it, the template builds a name from the family
  and size. Some families use IPC-7351 names, such as `RESC1608X50`.

### Gull-wing lead length L

For gull-wing leads, L is JEDEC's L: measured from the lead tip to where the lead's underside
crosses the 0.25 mm gauge plane. It therefore includes the bottom of the lower bend. The flat
part of the foot, which is the terminal's contact area, is L less that bend. Leads leave the
body level and bend only once clear of it. A short level run (the shoulder) takes up whatever
room is left in E − E1.

## The images

Each document shows its complete example from six views:

| | | |
| --- | --- | --- |
| Isometric, from above | Top | Front |
| Isometric, from below | Bottom (seen from below, so mirrored) | Right |
