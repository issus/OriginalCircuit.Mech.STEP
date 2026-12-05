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
to 4 on the left and 5 to 8 on the right. Each termination covers L of the top and L of the
underside, joined down the edge. The envelope is E × D × A, centred.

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
| `L` | L | How far each termination reaches in from the edge, along the top and the underside | Required |
| `CoatThickness` | | The thickness of the termination and overcoat layers | min(0.03, 0.1 A) |
| `NotchRadius` | | Concave only: the radius of the half-round notch | 0.3 × `LeadWidth` |
| `Name` | | The part name | `{family}{e×100}P{D×100}X{E×100}X{A×100}-{pins}`, for example `RESCAV80P320X160X50-8` |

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
    L = Dim.Range(0.20, 0.50, 0.35),
    CoatThickness = 0.03,
    NotchRadius = 0.15,
};
ComponentModel model = array.Build();
```

For a convex array, set `Style = ChipArrayStyle.Convex`. `NotchRadius` is then ignored.

## What the build rejects

- `L` of half `E` or more.
- A coat as thick as half of `A` or more.
- `LeadWidth` as wide as the pitch or wider.
- Concave: a notch radius plus the coat reaching half the termination width, or reaching `L`.

## Not yet inputtable

- One `L` serves both the top and the underside of each termination.
- The end terminations cannot have their own width.
- A termination cannot be left out.
