# Chip arrays: `ChipArray`

Chip resistor (or capacitor) arrays: an alumina substrate with terminations along two
opposite edges and a black overcoat between them.

- **Convex** terminations (`ChipArrayStyle.Convex`, family `RESCAXE`) wrap flat round the
  substrate's straight edge.
- **Concave** terminations (`ChipArrayStyle.Concave`, family `RESCAV`) line half-round notches
  cut into the edge.

![A concave four-element 0603 array from six views](images/chip-array-concave.png)

## Orientation and terminals

The rows run along Y, with E across them (X) and D along them (Y). Pin 1 is at the top of the
left side. Pins are numbered down the left and up the right, so a four-element array has pins 1
to 4 on the left and 5 to 8 on the right. Each termination covers L of the underside and
`TopLength` (by default also L) of the top, joined down the edge. The envelope is E × D × A,
centred.

The first and last termination in each row can be wider than the rest (`EndLeadWidth`, b1).
Every termination is centred on its pitch position. An end termination that would reach past
the end of the substrate is cut off flush with it. Datasheet pitches often do not close at
nominal, and two-element arrays often run their terminations right to the corners.

| Body | Contents |
| --- | --- |
| `substrate` | The alumina substrate, with the terminations cut into it |
| `overcoat` | The black overcoat between the rows |
| `pin1` … `pinN` | The terminations |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Style` | | `ChipArrayStyle.Convex` or `Concave` | `Convex` |
| `PinsPerSide` | | Terminations on each side | Required (at least 1) |
| `D` | D | Length along the rows (Y) | Required |
| `E` | E | Width across the rows (X) | Required |
| `A` | A (H) | Height | Required |
| `Pitch` | e (P) | Termination pitch | Required |
| `LeadWidth` | b | Termination width | Required |
| `EndLeadWidth` | b1 | The width of the first and last termination in each row | `LeadWidth` |
| `L` | L (W1) | How far each termination reaches in from the edge along the underside | Required |
| `TopLength` | L1 (B) | How far each termination reaches in from the edge along the top | `L` |
| `CoatThickness` | | The thickness of the termination and overcoat layers | min(0.03, 0.1 A) |
| `NotchRadius` | | Concave only: the radius of the half-round notch | 0.3 × `LeadWidth` |
| `EdgeRound` | | The radius rounding the part's edges, the fired ceramic's edge break (see below) | None: square edges |
| `Pin1` | | A mark printed on the overcoat at pin 1's corner: `Pin1Mark.Dot` or `Square` | None |
| `Pin1Size` | | The mark's diameter, or the square's side | min(0.3, 30 % of the overcoat's narrower side) |
| `Pin1Colour` | | The mark's colour | The palette's `Marking` |
| `Name` | | The part name | `{family}{e×100}P{D×100}X{E×100}X{A×100}-{pins}`, for example `RESCAV80P320X160X50-8` |

## A pin-1 mark

Some arrays print a mark at pin 1, such as Sunlord's square. `Pin1 = Pin1Mark.Square` (or
`Dot`) prints one on the overcoat's top in the corner nearest pin 1 (−X, +Y), inset a little
from the overcoat's edges. `Pin1Size` sets its side or diameter, and `Pin1Colour` its colour.

![A four-element 0603 array with a square pin-1 mark](images/chip-array-marked.png)

<!-- example: MarkedChipArray -->
```csharp
// A four-element 0603 convex array, a square printed at pin 1's corner of the overcoat.
ChipArray array = ChipArray.Quad("0603") with { Pin1 = Pin1Mark.Square, Pin1Size = 0.3 };
ComponentModel model = array.Build();
```

## Presets

| Call | Gives |
| --- | --- |
| `ChipArray.Quad("0402", style)` | Four elements, 2.00 × 1.00, 0.50 pitch, 0.35 tall |
| `ChipArray.Quad("0603", style)` | Four elements, 3.20 × 1.60, 0.80 pitch, 0.50 tall |
| `ChipArray.Dual("0402", style)` | Two elements, 1.00 × 1.00, 0.65 pitch, 0.35 tall |
| `ChipArray.Dual("0603", style)` | Two elements, 1.60 × 1.60, 0.80 pitch, 0.50 tall |

## Full parameter set

<!-- example: ChipArrayConcave -->
```csharp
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
```

For a convex array, set `Style = ChipArrayStyle.Convex`. `NotchRadius` is then ignored.

## Wider end terminations and a shorter top

This convex four-element 0402 array has end terminations 0.40 wide and inner ones 0.30 wide.
Each termination covers 0.30 of the underside but only 0.20 of the top. The overcoat stays
clear of the top pads.

<!-- example: ChipArrayWideEnds -->
```csharp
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
```

## End terminations cut off flush

Here two 0.40 terminations sit at 0.65 pitch on a 1.00 substrate. Centred on their pitch
positions, they would reach 0.525 from the middle, past the end at 0.50. Each is cut off flush
with the end, so it is 0.375 wide and its centre sits 0.0125 inward of the pitch position.

<!-- example: ChipArrayFlushEnds -->
```csharp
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
```

A concave termination is cut off in the same way, but its notch and the notch's lining must
stay on the substrate.

## Rounded edges

Fired ceramic parts, such as TDK's multilayer HHM parts, have their edges broken. `EdgeRound`
rounds every edge of a convex array. Where a termination wraps a long edge, its plating follows
the round and keeps its thickness all the way round. The substrate under it is rounded to
match, the round less the coat. A concave array's long edges are left square, because the
notches break them; its corners and ends are rounded. Left unset, the edges stay square.

![A chip array with rounded edges, from six views](images/chip-array-rounded.png)

<!-- example: RoundedChipArray -->
```csharp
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
```

## What the build rejects

- `L` or `TopLength` of half `E` or more.
- A coat as thick as half of `A` or more, or as thick as `L` or `TopLength`.
- Neighbouring terminations that overlap: `LeadWidth` as wide as the pitch, or the mean of
  `LeadWidth` and `EndLeadWidth` as wide as the pitch. In a two-element row, both are end
  terminations, so `EndLeadWidth` must be narrower than the pitch.
- A termination whose pitch position lies off the end of the substrate.
- An `EdgeRound` of half `A` or `D` or more, or as long as the shorter of `L` and `TopLength`.
- Concave: a notch radius plus the coat reaching half the narrower termination width, or
  reaching the shorter of `L` and `TopLength`.
- Concave: an end termination cut off so far that its notch would not stay on the substrate.

## Not yet inputtable

- A termination cannot be left out.
- Terminations are cut off at the substrate's ends; they do not wrap onto the end faces.
