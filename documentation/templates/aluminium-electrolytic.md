# Aluminium electrolytics: `AluminiumElectrolytic`

Surface-mount aluminium electrolytic capacitors (V-chip). An aluminium can of diameter D sits on
a plastic seat plate A wide (and B long, square unless B is given). Two flat terminals run out under the plate to an overall
length C. Pin 1 (`+`) is on the left, where the plate's corners are chamfered. The can's top is
printed dark over the negative half, and cans of ϕ8 and up have a vent stamped into it. The anti-vibration form adds a holder
and four dummy terminals (see below). The symbols follow the Panasonic drawings, with H the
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
| `seat plate` | The plastic seat plate (with the holder's corner posts, anti-vibration) |
| `pin1`, `pin2` | The terminals |
| `dummy1` … `dummy4` | Anti-vibration only: the dummy terminals, terminals `D1` … `D4` |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `D` | D | Can diameter | Required |
| `H` | H (L) | Overall height above the seating plane | Required |
| `A` | A | The seat plate's width across the terminals (Y) | Required |
| `B` | B | The seat plate's length along the terminals (X) | `A`: a square plate |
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
| `TopMarkInset` | | The distance of the polarity mark's chord from the can's axis: the mark is the segment of the top beyond it | 0.1 × the radius |
| `AntiVibration` | | The anti-vibration (vibration-proof) form: holder and dummy terminals | `false` |
| `HolderHeight` | | Anti-vibration: height of the holder's corner posts above the seating plane | 0.4 H |
| `HolderRound` | | Anti-vibration: a radius rounding the outer edges of the posts' tops; their vertical outer corners are rounded at three times it | None: square edges |
| `DummyWidth` | T (Panasonic) | Anti-vibration: each dummy terminal's width across the terminals (Y) | 0.13 A, or to fill `DummySpan` |
| `DummyLength` | R (Panasonic) | Anti-vibration: each dummy terminal's length along the terminals (X) | 0.07 B, at least 0.5 |
| `DummySpan` | J (KEMET) | Anti-vibration: across the two dummies beside a terminal, outer edge to outer edge | W + 0.3 + 2 `DummyWidth` |
| `DummyGap` | S (Panasonic) | Anti-vibration: between the inner ends of the dummies at the two ends | 0.8 B − 2 `DummyLength` |
| `Name` | | The part name | `CAPAE{A×100}X{H×100}`, with `V` added for anti-vibration; for example `CAPAE660X540` |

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

The vent is scored into the flat of the top. On the bare aluminium half it is printed dark like the
marking; within the polarity mark the print does not fill the score, so there it shows bare
metal. Either way it stays visible. Its arms reach 0.7 of the way from the centre to the edge of the flat:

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

## Anti-vibration

Makers sell vibration-proof versions of the larger cans: Panasonic's vibration-proof products, KEMET's
`V` suffix. Their plate holds the can's foot in a **holder**, four posts at its corners rising
to `HolderHeight`, cut away in the middle of each side. Beside each terminal, one on either side, lies a **dummy
terminal**, flush in the plate's underside like the terminals: soldered for strength but not
connected. They are reported as terminals `D1` … `D4` (function `dummy`): `D1` and `D2` beside pin 1
(−X), `D3` and `D4` beside pin 2, `D1` and `D3` on −Y. Their outer ends lie `DummyGap / 2 + DummyLength`
from the centre, and may reach the plate's edges (flush, as Nichicon draws them) but not
into the chamfers on its positive corners. These plates are often longer along the terminals than across, so set `B`, and
the overall height usually grows a little.

![A KEMET A783 MN anti-vibration V-chip from six views](images/electrolytic-anti-vibration.png)

<!-- example: AntiVibrationElectrolytic -->
```csharp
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
```

Moulded holders often have soft edges, as on Nichicon's UCM -AV and Knowles' AFK. `HolderRound`
rounds the outer edges of each post's top. The posts' vertical outer corners are rounded at
three times that radius, so the top's round can run on round them: a round following a rounded
corner needs the corner more than twice its radius. Left unset, the holder's edges are square.

![An anti-vibration can whose holder posts are rounded](images/electrolytic-rounded-holder.png)

<!-- example: RoundedHolderElectrolytic -->
```csharp
// A 10 × 10.2 anti-vibration can (as Nichicon UCM -AV), its holder posts' outer corners and
// top edges rounded 0.2 (the corners 0.6).
AluminiumElectrolytic can = AluminiumElectrolytic.Can(10, 10.2) with { AntiVibration = true, HolderRound = 0.2 };
ComponentModel model = can.Build();
```

## Colours

The can is `Aluminium` and the plate `SeatPlate`. The vent and the polarity mark are printed in
`CanMarking`. Where the mark is printed in another colour (red on some makers' parts) and the vent left dark, set the
palette's `PolarityMark`.

## What the build rejects

- P not smaller than B, or C not larger than P.
- A height too small for the plate, the top round and the groove.
- Terminals as wide as the plate between its chamfers.
- A vent at least half as wide as its arms are long.
- A `TopMarkInset` that is negative or past the top's flat.
- Anti-vibration: a holder no higher than the plate, or reaching the can's top round; a can too
  big to leave room for the posts; dummy terminals that reach the terminals, pass the plate's edges,
  or cut into its chamfers.
- A holder round on a part without the holder, negative, as large as the posts' thinnest wall
  beside the can or their height above the plate, or whose corner rounds (three times it) are as
  large as the plate's chamfer or the posts' outer sides.

## Not yet inputtable

- The holder's posts are cut to a fixed shape: the slots between them are 0.3 of the plate wide.
- Dummy terminals always come in fours, one each side of each terminal.
