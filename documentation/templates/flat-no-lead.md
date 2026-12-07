# Flat no-lead packages: `FlatNoLead`

Flat no-lead packages (QFN, DFN, SON; JEDEC MO-220 and MO-229). A sawn moulded block has its
lead frame's terminals flush in the underside round the edge, usually with an exposed pad in
the middle. With `NE = 0` the terminals are on the left and right only (DFN or SON).

![A QFN-32 from six views](images/qfn32.png)

## Orientation and numbering

The symbols follow the JEDEC drawings. D (body length) and D2 run along Y, and E and E2 run
along X. `ND` terminals sit on each of the left and right sides, and `NE` on the top and
bottom. Pin 1 is at the top of the left side. Pins run down the left, along the bottom, up the
right and back along the top. The exposed pad is one past the last, with function `"pad"`.

| Body | Contents |
| --- | --- |
| `body` | The moulding, with the terminals and pad set into its underside |
| `pin1` … `pinN` | The terminals: `L` long, `LeadWidth` wide, A3 thick |
| `pad` | The exposed pad |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Kind` | | The family name: `"QFN"`, `"DFN"`, `"SON"`, `"VQFN"`, … | `"QFN"` |
| `ND` | | Terminals on each of the left and right sides | Required |
| `NE` | | Terminals on each of the top and bottom sides; 0 for a DFN | 0 |
| `D` | D | Body length (Y) | Required |
| `E` | E | Body width (X) | Required |
| `A` | A | Height | Required |
| `A1` | A1 | How far the terminals stand proud of the moulding's underside | 0.02 |
| `A3` | A3 | Lead frame thickness | min(0.20, 0.4 A) |
| `Pitch` | e | Terminal pitch | Required |
| `LeadWidth` | b | Terminal width | Required |
| `L` | L | Terminal length, in from its outer end | Required |
| `D2` | D2 | Exposed pad length (Y), given together with `E2` | No pad |
| `E2` | E2 | Exposed pad width (X) | No pad |
| `PadChamfer` | | Chamfer on the pad's pin-1 corner | 0 (square) |
| `PullBack` | | How far the terminals stop short of the body's edge | 0 (flush with the sides) |
| `RoundedTerminals` | | Whether the terminals' inner ends are half round | `false` |
| `Pin1` | | `Pin1Mark.None`, `Dimple` or `Dot` | `Dot` |
| `Pin1Diameter` | | Diameter of the pin-1 mark | min(0.5, 0.15 × min(E, D)) |
| `Name` | | The part name | `{Kind}-{pins}`, with `-EP` if there is a pad |

## Presets

| Call | Gives |
| --- | --- |
| `FlatNoLead.Qfn(pins, body, pitch, pad)` | MO-220, 0.90 thick, square: L 0.40, a pad `pad` square (default body − 2L − 0.60) with a 0.30 pin-1 chamfer |
| `FlatNoLead.Dfn(pins, d, e, pitch)` | MO-229, 0.75 thick: L 0.40, a pad E − 2L − 0.60 wide and D − 0.60 long |

Standard pitches are 0.40, 0.50, 0.65, 0.80 and 0.95. The presets choose the terminal width to
suit the pitch.

## Full parameter set: QFN

<!-- example: Qfn32 -->
```csharp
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
```

## Full parameter set: DFN with pulled-back, rounded terminals

![A DFN-8 from six views](images/dfn8.png)

<!-- example: Dfn8 -->
```csharp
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
```

## What the build rejects

- `ND` below 1 or `NE` below 0.
- A3 not thicker than A1, or as thick as A.
- Terminals that do not fit round the body at the pitch, or reach past its centre.
- On a QFN, corner terminals that cross: a side row and an end row clash only if each runs
  past the other's inner ends, so an oblong part whose end rows stop short of its side rows
  (a 3 × 2 WQFN-16, say) builds.
- An exposed pad that does not clear the terminals' inner ends, or a pad chamfer of half the
  pad or more.

## Not yet inputtable

- Terminals cannot be left out, widened individually or placed explicitly.
- One centred exposed pad only: no offset pad or multiple pads.
- No side-wettable flank step.
