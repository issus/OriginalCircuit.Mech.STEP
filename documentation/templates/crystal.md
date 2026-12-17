# Crystals and oscillators: `CrystalPackage`

Ceramic SMD crystals, oscillators, TCXOs and VCXOs, from 2.0 × 1.6 to 7.0 × 5.0, with two or
four pads. Each part is built the way these packages are made:

- a **ceramic base**, with gold **pads** on its underside;
- plated **castellations**: quarter-round notches in the base's corners, and optionally
  half-round or rectangular notches in its sides, lined with gold from the seating plane to
  the top of the base. Where a castellation meets a pad, the pad stops at the notch and the
  plating carries on up the side;
- a gold **seal ring** on the base, set in from its edge and clear of the castellations;
- a seam-welded metal **lid** on the ring, with rounded corners and a rounded top edge, and
  a dark pin-1 dot.

![A 5.0 × 3.2 TCXO from six views](images/crystal-5032-tcxo.png)

## Orientation and terminals

**Enter the dimensions as the drawing's top view shows them.** Datasheets draw these parts
with the length L across the page, pins 1 and 2 along the bottom edge, pin 1 at the bottom left
and the pads numbered anticlockwise. `L`, `W`, the pad sizes, `PitchX`, `PitchY` and the sides
of `Castellations` all refer to that view: X across it, Y up it.

**The part is built in IPC-7351 zero orientation**, like every other template:

- **Four pads:** the drawing is turned a quarter turn clockwise. Pin 1 is at the top left and
  the pads run anticlockwise: 1 top left, 2 bottom left, 3 bottom right, 4 top right. L runs
  along Y and W along X, and the drawing's bottom side is on the left.
- **Two pads:** the drawing is kept as it is. Pin 1 is on the left and pin 2 on the right, with
  L along X.

To match the part's orientation in its carrier tape, or any other, turn it with `Rotation`, in
quarter turns anticlockwise from the IPC orientation. `Rotation = 90` gives a four-pad part
back in its drawing's orientation:

<!-- example: CrystalInDrawingOrientation -->
```csharp
// A 3225 oscillator turned back to its datasheet view: pin 1 at the bottom left.
CrystalPackage oscillator = CrystalPackage.Oscillator("3225") with { Rotation = 90 };
ComponentModel model = oscillator.Build();
```

The envelope is centred on the origin, from the pads' undersides to the top of the lid, and turns
with the part.

| Body | Contents |
| --- | --- |
| `base` | The ceramic base |
| `seal ring` | The gold seal ring |
| `lid` | The metal lid, with the pin-1 dot |
| `castellation corner 1` … `corner 4` | The plating in the corner castellations, numbered by the pad at that corner |
| `castellation side 1`, `side 2`, … | The plating in each side castellation, in the order given |
| `pin1`, `pin2`, … | The pads |

Colours come from the palette: `CeramicPackage` for the base, `Gold` for the pads, plating and
seal ring, `Lid` for the lid and `LidMarking` for the pin-1 dot.

## Parameters

Drawings usually give each pad's size and the gaps between the pads. The template takes the
pad size and the centre-to-centre pitch, so the pitch is the gap plus the pad size. For
example, pads 1.1 long with a 2.6 gap between them are at a pitch of 3.7.

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Kind` | | The family name: `"OSC"`, `"XTAL"`, `"TCXO"`, `"VCXO"`, … | `"XTAL"` with two pads, `"OSC"` with four |
| `Pads` | | 2 or 4 | 4 |
| `L` | L | Body length, across the drawing (the side with pins 1 and 2) | Required |
| `W` | W | Body width, up the drawing | Required |
| `A` | A | Height, from the pads' undersides to the top of the lid. A drawing usually gives only a maximum: enter that. | Required |
| `A1` | A1 | How far the pads stand proud of the ceramic | 0.02 |
| `PadLength` | | Pad size across the drawing (along L) | Required |
| `PadWidth` | | Pad size up the drawing (along W) | Required |
| `PitchX` | | Pad centre distance across the drawing | Required |
| `PitchY` | | Pad centre distance up the drawing (four pads only) | Required with four pads |
| `Pin1Chamfer` | | Chamfer on the index pad's inner corner (the corner nearest the centre; on a two-pad part, its +Y inner corner), the index seen from below | A quarter of the smaller pad side with four pads; none with two |
| `ChamferedPad` | | The pad that carries the chamfer. Some makers index a ground pad, such as pad 4. | 1 |
| `CornerCastellation` | | Radius of the quarter-round castellations in the four corners; 0 for none | min(0.25, 0.07 × min(L, W)). If that would graze a pad, it grows to reach 0.05 into the pad. |
| `Castellations` | | Further castellations in the sides: `new Castellation(side, offset, width)` for a half-round notch `width` across, or `new Castellation(side, offset, width, Depth: d)` for a rectangular one. `offset` is the centre's position along the side (Y on the left and right, X on the top and bottom). | None |
| `PlatingThickness` | | Thickness of the castellations' plating | min(0.03, a third of the smallest castellation) |
| `PlatingHeight` | | How far up from the seating plane the plating runs. The notch always runs the full height of the base; above the plating its walls are bare ceramic. | The full height of the base (recorded as derived) |
| `SealRingThickness` | | Thickness of the seal ring | min(0.12, 0.1 A) |
| `SealRingInset` | | How far the seal ring stops short of the base's edge | 0.05 |
| `LidThickness` | | Thickness of the lid | min(0.10, 0.08 A) |
| `LidInset` | | How far the lid stops short of the base's edge, all round | 6 % of the smaller of L and W, from 0.12 to 0.35 |
| `LidCornerRadius` | | Radius of the lid's corners in plan | 8 % of the lid's smaller side, at most 0.30, or larger if needed to clear the corner castellations |
| `LidEdgeRound` | | Radius rounding the lid's top edge | min(0.04, 0.4 × the lid thickness) |
| `Pin1` | | `Pin1Mark.Dot` or `Pin1Mark.None` (a dimple, band or square is rejected) | `Dot` with four pads, `None` with two |
| `Pin1Diameter` | | Diameter of the pin-1 dot | min(0.40, 0.12 × the lid's smaller side) |
| `PinFunctions` | | What each pin is, in pin order, for example `["OE", "GND", "OUT", "VDD"]` | None |
| `Rotation` | | Quarter turns anticlockwise from the IPC orientation, in degrees (common to every template) | 0 |
| `Name` | | The part name | `{Kind}{L×100}X{W×100}X{A×100}-{Pads}`, for example `OSC320X250X100-4` |

The base's height is derived: A less the seal ring and the lid.

## Presets

| Call | Gives |
| --- | --- |
| `CrystalPackage.Oscillator(size)` | A four-pad oscillator: `"2016"`, `"2520"`, `"3225"`, `"5032"` or `"7050"` |
| `CrystalPackage.Crystal(size)` | The same packages as four-pad crystals, with no pin-1 dot |
| `CrystalPackage.Crystal(size, pads: 2)` | A two-pad crystal with a pad across each end: `"3215"`, `"5032"` or `"6035"` |

| Size | L × W | A (nominal, maximum) | Pads | Pitch X × Y |
| --- | --- | --- | --- | --- |
| 2016 | 2.0 × 1.6 | 0.70, 0.80 | 0.65 × 0.50 | 1.15 × 0.90 |
| 2520 | 2.5 × 2.0 | 0.80, 0.90 | 0.80 × 0.65 | 1.50 × 1.15 |
| 3225 | 3.2 × 2.5 | 1.00, 1.20 | 0.90 × 0.65 | 2.10 × 1.65 |
| 5032 | 5.0 × 3.2 | 1.20, 1.50 | 1.10 × 0.70 | 3.70 × 2.30 |
| 7050 | 7.0 × 5.0 | 1.60, 1.80 | 1.40 × 1.20 | 5.08 × 3.80 |
| 3215, two pads | 3.2 × 1.5 | 0.80, 0.90 | 0.65 × 1.30 | 2.35 |
| 5032, two pads | 5.0 × 3.2 | 1.00, 1.10 | 1.60 × 2.40 | 3.20 |
| 6035, two pads | 6.0 × 3.5 | 1.00, 1.20 | 1.80 × 2.60 | 4.00 |

No JEDEC or EIA standard covers these packages, and pad layouts differ between manufacturers.
The presets are typical values for a first model. For a component library, enter each
manufacturer's drawing in full, as in the examples below.

## Full parameter set: 5.0 × 3.2 TCXO

The example above. Two rectangular castellations sit in the middle of each long side.

<!-- example: Oscillator5032 -->
```csharp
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
```

## Full parameter set: 3.2 × 2.5 oscillator

![A 3.2 × 2.5 oscillator from six views](images/crystal-3225-osc.png)

<!-- example: Oscillator3225 -->
```csharp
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
```

## Full parameter set: 7.0 × 5.0 oscillator

![A 7.0 × 5.0 oscillator from six views](images/crystal-7050-osc.png)

The pads are flush with the long sides. A half-round castellation at each pad's centre cuts
into the pad.

<!-- example: Oscillator7050 -->
```csharp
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
```

## Full parameter sets: 3215 tuning-fork crystals

The 32.768 kHz crystals in the 3.2 × 1.5 size share a body but differ in detail. These three
drawings show the range: pads set in from the ends or flush with them, plating up the whole
castellation or only its foot, and an index chamfer or none.

![A 3215 crystal with R0.15 corner castellations from six views](images/crystal-3215-a.png)

<!-- example: CrystalAbs07 -->
```csharp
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
```

![A 3215 crystal with pads flush with its ends from six views](images/crystal-3215-b.png)

<!-- example: CrystalNx3215 -->
```csharp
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
```

![A 3215 crystal with small corner castellations from six views](images/crystal-3215-c.png)

<!-- example: CrystalSc32s -->
```csharp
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
```

## What the build rejects

- A pad count other than 2 or 4, four pads without `PitchY`, or `PinFunctions` with the wrong
  number of entries.
- Pads that overlap at the pitch or reach outside the body, or a pin-1 chamfer as large as the
  pad.
- A `ChamferedPad` that is not one of the pads.
- A seal ring and lid that leave no room for the base under A.
- A lid inset smaller than the seal ring inset, or a lid corner radius of half the lid or more.
- Castellations that overlap each other, do not fit their side, or reach more than half way to
  the body's centre line.
- A castellation that passes within 0.005 of a pad, or cuts less than 0.005 into it: either
  would leave a sliver. Move it clear of the pad or into it.
- A plating height at or below the pads' top, or above the base.
- A lid that overhangs a castellation's keep-out (the castellation grown by the seal ring
  inset). Increase `LidInset` or `LidCornerRadius`.
- `Pin1Mark.Dimple`: lids are marked with a dot.

## Not yet inputtable

- Pads are rectangles of one size. Packages with unequal pads, or six pads (VCXOs with a
  control pin pair), are not covered.
- One plating height serves every castellation.
- The lid is a flat plate. Drawn (domed or stepped) lids and glass-sealed ceramic lids are not
  modelled.
- No moulded plastic packages: crystals in an epoxy body are not covered.
