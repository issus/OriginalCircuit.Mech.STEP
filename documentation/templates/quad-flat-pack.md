# Quad flat packs: `QuadFlatPack`

Quad flat packs (QFP, LQFP, TQFP; JEDEC MS-026 and MS-022): gull-wing leads on all four sides
of a square or rectangular moulded body. There can be an exposed pad on the underside.

![An LQFP-48 with an exposed pad from six views](images/lqfp48.png)

## Orientation and numbering

The symbols follow the JEDEC drawings. D (overall) and D1 (body) run along Y, and E and E1 run
along X. `ND` leads sit on each of the left and right sides, and `NE` on the top and bottom.
Pin 1 is at the top of the left side. Pins run down the left, along the bottom, up the right
and back along the top. An exposed pad is the next pin number, with function `"pad"`.

| Body | Contents |
| --- | --- |
| `body` | The moulding |
| `pin1` … `pinN` | The leads |
| `pad` | The exposed pad, flush with the body's underside |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Kind` | | The family name: `"QFP"`, `"LQFP"`, `"TQFP"` | `"QFP"` |
| `ND` | | Leads on each of the left and right sides | Required |
| `NE` | | Leads on each of the top and bottom sides | Required |
| `D` | D | Overall length over the leads (Y) | Required |
| `D1` | D1 | Body length (Y) | Required |
| `E` | E | Overall width over the leads (X) | Required |
| `E1` | E1 | Body width (X) | Required |
| `A` | A | Seated height | Required |
| `A1` | A1 | Standoff: the seating plane to the body's underside | 0.1 |
| `Pitch` | e | Lead pitch | Required |
| `LeadWidth` | b | Lead width | Required |
| `LeadThickness` | c | Lead thickness | Required |
| `L` | L | JEDEC's L: from the tip to where the lead's underside crosses the 0.25 gauge plane | Required |
| `D2` | D2 | Exposed pad length (Y), given together with `E2` | No pad |
| `E2` | E2 | Exposed pad width (X) | No pad |
| `IndexChamfer` | | Chamfer on the body's pin-1 corner | 0 (square) |
| `ExitHeight` | | Height of the leads' centre line where they leave the body (the parting line) | A1 + 0.4 (A − A1) |
| `BendRadius` | | Lead bend radius, to the centre line | max(c, 0.1) |
| `Draft` | | Draft of the body's sides, degrees | 12 |
| `TopRound` | | Radius rounding the body's top perimeter (the bottom gets half) | min(0.1, 0.05 × min(E1, D1, 2 (A − A1))) |
| `Pin1` | | `Pin1Mark.None`, `Dimple`, `Dot` or `Square` | `Dimple` |
| `Pin1Diameter` | | Diameter of the pin-1 mark | min(1.0, 0.1 × min(E1, D1)) |
| `Name` | | The part name | `{Kind}-{pins}`, with `-EP` if there is a pad |

The leads have the gull-wing shape described under
[dual-row packages](dual-row-packages.md#how-a-gull-wing-lead-is-shaped). The exposed pad is
flush with the body's underside. Its terminal counts as seated only when A1 is 0.

## Presets

| Call | Gives |
| --- | --- |
| `QuadFlatPack.Lqfp(pins, body, pitch)` | MS-026, 1.40 body thickness, 1.60 maximum height |
| `QuadFlatPack.Tqfp(pins, body, pitch)` | MS-026, 1.00 body thickness, 1.20 maximum height |

Bodies are square (7, 10, 12, 14, 20, 24 or 28) at 0.40, 0.50, 0.65 or 0.80 pitch. The leads
span 2.00 more than the body. Add a pad with `with { D2 = …, E2 = … }`.

## Full parameter set

<!-- example: Lqfp48 -->
```csharp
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
```

## What the build rejects

- `ND` or `NE` below 1.
- An overall size not larger than the body (D ≤ D1 or E ≤ E1).
- Leads that do not fit along the body's sides at the pitch.
- An exposed pad as large as the body.

## Not yet inputtable

- Leads cannot be left out or placed individually.
- One pitch serves all four sides.
