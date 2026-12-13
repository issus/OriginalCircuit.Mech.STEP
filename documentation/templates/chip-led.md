# Chip LEDs: `ChipLed`

Chip LEDs (EIA 0603, 0805, 1206, multi-colour 1010 and their kind): a thin laminate substrate
with terminations at its ends, under a moulded lens. One template covers single-colour parts
with a termination at each end, multi-colour parts with three or four, and the three ways they
are mounted:

- **top-emitting**: flat on the board, the lens up;
- **reverse-mount**: upside down, the lens down through a hole in the board so the light comes out
  of its far side;
- **right-angle** (side-view): standing on one long edge, the light along the board.

Each part is built the way these LEDs are made:

- a laminate **substrate** (the drawing's "PC board"), with plated **castellations** in its ends
  (half rounds in the middle of a termination, or quarter rounds at the corners), or plain ends;
- the **terminations**: plating wrapped round the end, along the underside, up the end and round
  the castellation, and along the top; or flat pads on the underside only;
- a moulded **lens** on top: a block with drafted ends, sawn flush with the substrate's sides (or
  drafted all round where it is narrower), or a cylindrical dome; clear, diffused or phosphor;
- a **polarity mark** underneath: a printed bar or triangle, or a tab of plating on the first
  termination. Lenses carry no marks.

![A 0603 chip LED from six views](images/chip-led-0603.png)

## Mounting and orientation

The template builds the part flat, as it is drawn, then mounts it. Built flat, the origin is the
body's centre and Z = 0 the substrate's underside. `L` runs along X and `W` along Y.

By default there are two terminations as wide as the part: pin 1 the cathode (`"K"`) on the left
(−X), and pin 2 the anode (`"A"`). Some makers number the anode 1: with `AnodeFirst = true` the
part is turned end for end, so pin 1 is the anode on the left and the mark is at the right-hand
end.

| `Mounting` | On the board | Seating contact | Envelope |
| --- | --- | --- | --- |
| `Top` (the default) | Flat, the lens up | Each termination's band (or pad) on the underside | L × W × A, from Z = 0 up |
| `Reverse` | Turned over about X: the substrate's lens face on the board, the lens below Z = 0 through a hole | Each termination's band on the lens face (`TopTerminalLength`) | Z from −(A − substrate) to the substrate's thickness |
| `RightAngle` | Stood on the substrate's −Y edge, the lens facing −Y (the front); centred on its overall plan | The plating's C-shaped section at the edge | L × A × W, W standing up |

A reverse-mount part needs a hole in the board under its lens. Its drawing gives the hole's size.
It solders by its lens face, so its terminations must wrap round. A right-angle part touches
the board only with terminations that reach its −Y side; the build warns of any that do not.

| Body | Contents |
| --- | --- |
| `substrate` | The laminate, with its castellations and any printed mark |
| `lens` | The moulded lens; with several `Emitters` colours, its bands `lens1`, `lens2`, … |
| `pin1`, `pin2`, … | The terminations, in pin order |

Colours come from the palette: `LedSubstrate`, `ClearLens`, `DiffusedLens` or `Phosphor` for the
lens, `CathodeMark` for printed marks, and `Gold` for the terminations. With `Emitters`, the lens
takes its emitters' colours instead, striped for a multi-colour part: see
[LED lens colours](led-lens-colours.md).

## Multi-colour parts

Give `Terminals`, in pin order, as seen from above, each on the left or right end:

```csharp
new ChipLedTerminal(PackageSide.Right, Offset: 0.355, Width: 0.29) { Castellation = ChipLedCastellation.Corner }
```

`Offset` is the centre of its width along Y. Each termination's castellation is `Middle` (a half
round in the middle of its width, the default), `Corner` (a quarter round at the substrate's
corner, for a termination that reaches a side) or `None`. `NotchDiameter` sets the size of all of
them. Give `PinFunctions` too, such as `["A", "R", "G", "B"]` for a common-anode RGB part; there
is no default with your own terminations, and `AnodeFirst` does not apply.

Enter the terminations as the drawing's top view shows them. If that puts pin 1 somewhere other
than the top left, turn the part with `Rotation` for IPC-7351 zero orientation.

## Parameters

| Property | Meaning | If omitted |
| --- | --- | --- |
| `Mounting` | `Top`, `Reverse` or `RightAngle` | `Top` |
| `L`, `W` | Length over the terminations (X) and width (Y) | Required |
| `A` | Height built flat: the substrate and the lens | Required |
| `SubstrateThickness` | The substrate's thickness | min(0.5, 0.4A) |
| `Terminals` | The terminations, in pin order, seen from above | Two as wide as the part, one on each end, castellated in the middle |
| `WrapRound` | Whether the terminations wrap round the ends; otherwise they are pads on the underside only | `true` |
| `TerminalLength` | How far each termination reaches along the underside from its end | Required |
| `TopTerminalLength` | How far each wrap-round termination reaches along the top (under the lens where they overlap) | `TerminalLength` |
| `NotchDiameter` | The castellations' diameter (0 for plain ends; wrap-round terminations only) | min(0.3, 0.35W), less where a termination is too small for it |
| `CoatThickness` | The plating's thickness, and an underside pad's | min(0.03, 0.1 × the substrate) |
| `Lens` | `ChipLedLens.Block` or `ChipLedLens.Dome` | `Block` |
| `LensLength` | The lens's length along X where it meets the substrate | max(0.6L, L − 2 × `TerminalLength`) |
| `LensTopLength` | A block lens's length at its top | The base length less 0.2 × the lens's height (a draft of about 6°) |
| `LensWidth` | The lens's width along Y | W: sawn flush with the substrate |
| `LensRound` | Radius rounding a block lens's top edges (0 for sharp) | min(0.05, 0.1 × the lens's height) |
| `Fill` | `LedFill.Clear`, `Diffused` or `Phosphor` | `Clear` |
| `Emitters` | The emitters' colours (`LedColour`), in order across the lens: see [LED lens colours](led-lens-colours.md) | None: the lens is coloured by `Fill` alone |
| `EmitterAxis` | `LedEmitterAxis.X` or `Y`: the axis the emitters sit along | The lens's longer side, X when they are equal |
| `BottomMark` | `ChipLedBottomMark.None`, `Bar`, `Triangle` or `Tab` | `Bar` |
| `BottomMarkSize` | The bar's width along X, the triangle's length, or the tab's side | A bar min(0.15, a quarter of the half-gap); a triangle min(0.6, the half-gap, 0.6W); a tab min(0.3, 0.4 × the termination's width, half the half-gap) |
| `AnodeFirst` | With the default terminations: whether pin 1 is the anode | `false` |
| `PinFunctions` | What each pin is, in pin order | `"K"`, `"A"` with the default terminations, else none |
| `Name` | The part name | `LEDC{L}{W}X{A}` in the IPC-7351 style, with `-{pins}` for other than two terminations, `-RV` for reverse-mount and `-RA` for right-angle parts, for example `LEDC1608X80` |

The bottom marks:

- A **bar** runs across the underside in the middle of the left half of the gap: the cathode's
  side, with the default terminations.
- A **triangle** sits in the middle of the gap, pointing left, to the cathode, as in the diode
  symbol.
- A **tab** is a square of plating on the first termination's underside band (the cathode's,
  with the default terminations), reaching toward the middle. It is part of the terminal, and of
  its contact.

With `AnodeFirst` the whole part is turned, so the mark is at the cathode's end, on the right.

A block lens as wide as the substrate is drafted at its ends only, as these lenses are moulded in
a strip and sawn. A narrower block lens is drafted all round by the same amount. A dome is a
circular arc `LensLength` across and A − substrate high, carried across the lens's width.

## Presets

`ChipLed.Standard(eia, height)` gives a top-emitting part with castellated ends, a clear block
lens and a bottom bar. `height` is the overall height, and defaults to the usual one. A thinner
part gets a thinner substrate, 0.4 × the height.

| EIA | L × W | Height | Substrate | Terminal length | Lens at its base | Castellation |
| --- | --- | --- | --- | --- | --- | --- |
| `"0603"` | 1.6 × 0.8 | 0.8 | 0.3 | 0.35 | 1.1 | ϕ0.3 |
| `"0805"` | 2.0 × 1.25 | 0.8 | 0.3 | 0.40 | 1.5 | ϕ0.3 |
| `"1206"` | 3.2 × 1.6 | 1.1 | 0.5 | 0.50 | 2.2 | ϕ0.4 |

These are representative values from the makers' drawings, not a standard. Makers differ in
lens size, termination lengths and marks, and in which end is pin 1. For a library, enter the
maker's drawing, as the examples below do.

<!-- example: ChipLedPreset -->
```csharp
// A diffused 0805 chip LED.
ChipLed led = ChipLed.Standard("0805") with { Fill = LedFill.Diffused };
ComponentModel model = led.Build();
```

## Full parameter set: top-emitting, castellated

This is the 0603 shown at the top of the page.

<!-- example: ChipLed0603 -->
```csharp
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
```

## Full parameter set: anode first

![A 0805 chip LED numbered anode first, from six views](images/chip-led-0805.png)

This maker marks the cathode end on top with green solder mask on the substrate, under the clear
lens. The model leaves it out, since the lens is drawn opaque; the triangle underneath marks the
polarity.

<!-- example: ChipLed0805 -->
```csharp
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
```

## Full parameter set: reverse-mount

![A reverse-mount chip LED, its lens below the board, from six views](images/chip-led-reverse.png)

<!-- example: ChipLedReverse -->
```csharp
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
```

## Full parameter set: right-angle

![A right-angle chip LED with a domed lens, standing on its edge, from six views](images/chip-led-right-angle.png)

<!-- example: ChipLedRightAngle -->
```csharp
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
```

Standing on its edge, each termination touches the board only along the edge of its plating: a
thin C-shaped contact. The solder fillet forms up the termination's end and its bands.

## Full parameter set: three terminations

![A 3.0 x 3.0 red/green chip LED with three castellated terminations, from six views](images/chip-led-bicolour.png)

<!-- example: ChipLedBicolour -->
```csharp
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
```

This maker also prints a polarity square on the substrate's top beside the lens, which the model
leaves out.

## Full parameter set: four corner terminations

![A 1.0 x 1.0 RGB chip LED with corner castellations, from six views](images/chip-led-rgb-castellated.png)

<!-- example: ChipLedRgbCastellated -->
```csharp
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
```

## Full parameter set: underside pads

![A 1.0 x 1.0 x 0.26 RGB chip LED on four underside pads, from six views](images/chip-led-rgb-pads.png)

<!-- example: ChipLedRgbPads -->
```csharp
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
```

## What the build rejects

- A substrate as thick as the part, terminations that meet in the middle, or plating a third of
  the substrate or half the terminations thick.
- Terminations off the ends or outside the width, terminations on one end that overlap or leave
  less than 0.05 between them, or a corner castellation on a termination that does not reach a
  side.
- A castellation that does not fit inside its termination, or castellations or reverse mounting
  without wrap-round terminations.
- `AnodeFirst` with your own terminations, or a pin function list of the wrong length.
- A lens longer or wider than the substrate, a block lens wider at its top than its base or with
  no top left, a lens round a third of the lens's height or top, or a dome more than a half round.
- A bottom mark that does not fit its place.
- `Fill = LedFill.None`: a chip LED always has its lens.
- An empty `Emitters` list.
- An unknown preset size.

## Not yet inputtable

- Terminations along the long sides, or more than one castellation per termination.
- Marks printed on the substrate's top, solder-resist patterns on the underside, and notched
  pads. Marks under a clear lens would not show, although the lens can be translucent.
- The dies and bond wires under a clear lens; renders do not show through it.
