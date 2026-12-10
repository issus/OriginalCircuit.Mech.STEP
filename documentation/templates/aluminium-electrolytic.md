# Aluminium electrolytics: `AluminiumElectrolytic`

Surface-mount aluminium electrolytic capacitors (V-chip). An aluminium can of diameter D sits on
a square plastic seat plate A wide. Two flat terminals run out under the plate to an overall
length C. Pin 1 (`+`) is on the left, where the plate's corners are chamfered. The can's top is
printed dark over the negative half, and cans of ϕ8 and up have a vent stamped into it. The symbols follow the Panasonic drawings, with H the
overall height.

![A 6.3 × 5.4 V-chip from six views](images/electrolytic.png)

## Orientation and terminals

The terminals run along X. Pin 1 (`+`) is on the left and pin 2 (`−`) on the right. Each
terminal is W wide, lies flush in the plate's underside, and runs from P/2 out to C/2. The can
is revolved: a rounded foot, a rolled sealing groove, and a rounded top rim. The envelope covers
the largest of C, A and D along X, the larger of A and D along Y, and H in height.

| Body | Contents |
| --- | --- |
| `can` | The aluminium can, with the polarity marking printed on its top and the vent stamped into it |
| `seat plate` | The plastic seat plate |
| `pin1`, `pin2` | The terminals |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `D` | D | Can diameter | Required |
| `H` | H (L) | Overall height above the seating plane | Required |
| `A` | A | The seat plate's side (square) | Required |
| `C` | C | Overall length over the terminals (X) | Required |
| `W` | W | Terminal width | Required |
| `P` | P | Gap between the terminals' inner ends | Required |
| `TerminalThickness` | | Terminal thickness | 0.15 |
| `PlateHeight` | | The seat plate's height | min(1.0, 0.12 H) |
| `PlateChamfer` | | Size of the chamfers on the plate's positive corners | 0.12 A |
| `TopRound` | | Radius rounding the can's top edge | min(0.4, 0.06 D) |
| `GrooveRadius` | | Radius of the sealing groove near the can's foot (0 for none) | min(0.25, 0.04 D) |
| `Vent` | | The vent stamped into the top: `VentShape.None`, `Cross`, `Y` or `K` | `Cross` for D of 8 and more, else `None` |
| `VentWidth` | | Width of the vent's scored arms | 0.03 D, from 0.1 to 0.4 |
| `Name` | | The part name | `CAPAE{A×100}X{H×100}`, for example `CAPAE660X540` |

## Presets

`AluminiumElectrolytic.Can(diameter, height)` for the standard sizes 4 × 5.4, 5 × 5.4,
6.3 × 5.4, 6.3 × 7.7, 8 × 6.2, 8 × 10.2 and 10 × 10.2. These use typical Panasonic seat plates
and terminals.

## Full parameter set

<!-- example: Electrolytic -->
```csharp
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
```

## Vents

The vent is scored into the flat of the top and printed dark like the marking, so it shows on the
bare aluminium half. Its arms reach 0.7 of the way from the centre to the edge of the flat:

- `Cross`: four arms at right angles, along X and Y.
- `Y`: three arms 120° apart, one pointing along +Y.
- `K`: an upright stem left of centre, with two arms from its middle out to the right.

Where the drawing shows another vent, or none, set `Vent`:

![A 10 × 10.2 V-chip with a Y vent from six views](images/electrolytic-y-vent.png)

<!-- example: VentedElectrolytic -->
```csharp
// A 10 × 10.2 V-chip whose drawing shows a Y-shaped vent rather than the default cross.
AluminiumElectrolytic can = AluminiumElectrolytic.Can(10, 10.2) with { Vent = VentShape.Y, VentWidth = 0.3 };
ComponentModel model = can.Build();
```

## Colours

The can is `Aluminium` and the plate `SeatPlate`. The vent and the polarity mark are printed in
`CanMarking`. Where the mark is printed in another colour (red on some makers' parts) and the vent left dark, set the
palette's `PolarityMark`.

## What the build rejects

- P not smaller than A, or C not larger than P.
- A height too small for the plate, the top round and the groove.
- Terminals as wide as the plate between its chamfers.
- A vent at least half as wide as its arms are long.

## Not yet inputtable

- The seat plate is square: there is no separate B for a rectangular plate.
