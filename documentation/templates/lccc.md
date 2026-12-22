# Leadless ceramic chip carriers: `Lccc`

Leadless ceramic chip carriers (LCCC, JEDEC MS-004; TI's "FK"). Each is a square black ceramic
body with a gold lid sealed on top and a 45° chamfer across its index corner. At every terminal
a castellation, a half-round notch, is plated through the side, and a pad on the underside runs
in from it.

![TI's FK 20-terminal LCCC from six views](images/lccc-fk20.png)

## Orientation and terminals

The origin is the body's centre. Z = 0 is the seating plane, the pads' undersides, which stand
`A1` proud of the ceramic. Seen from above, pin 1 is at the centre of the top side (+Y). The pins
are numbered counter-clockwise from it: on along the top to the left, down the left side, along
the bottom, up the right side, and back along the top. With an even number on the top side,
pin 1 is the one just left of centre. The index chamfer cuts the top-left corner.

Each terminal is one body: the pad, `LeadWidth` wide and `L` long in from the edge, and the
plating lining its castellation, which runs the ceramic's height. Its seating contact is the
pad's underside.

| Body | Contents |
| --- | --- |
| `body` | The ceramic, with its castellations and index chamfer (`CeramicPackage`) |
| `lid` | The sealed lid (`Gold`) |
| `pin1` … `pinN` | Each pad with its castellation's plating (`Gold`) |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Kind` | | The family name | `"LCCC"` |
| `D`, `E` | D, E | Body length (Y) and width (X) | Required |
| `A` | A | Seated height, to the top of the lid | Required |
| `A1` | | How far the pads stand proud of the ceramic | 0.03 |
| `ND`, `NE` | | Terminals on each of the left and right sides, and on each of the top and bottom | Required |
| `Pitch` | e | Terminal pitch | Required |
| `LeadWidth` | b | Pad width along its side | Required |
| `L` | L | How far the pads run in from the edge | Required |
| `CastellationDiameter` | | The castellations' diameter, at most b | 0.7 b |
| `IndexChamfer` | | The 45° chamfer across the top-left corner, along each side; 0 for none | min(1.0, 6 % of the smaller side) |
| `LidThickness` | | The lid's thickness; 0 for none | min(0.25, 0.12 A) |
| `LidSize` | | The lid's side (square) | The smaller body side less the castellations and 0.3 each side |
| `LidCornerRadius` | | The lid's corner radius | min(0.5, 10 % of its side) |
| `Name` | | The part name | `{Kind}-{terminals}` |

## Presets

`Lccc.Standard(pins)` gives a JEDEC MS-004 carrier with 20, 28, 44, 68 or 84 terminals at 1.27,
a quarter on each side. The body is square, (terminals per side + 2) × 1.27 ± 0.20: 8.89, 11.43,
16.51, 24.13 or 29.21. A is 1.63–2.03 up to 44 terminals and 1.63–2.54 above. The pads are
0.56–0.71 wide and 1.14–1.40 long. Check these against the part's drawing.

## Full parameter set: TI FK (20 terminals)

<!-- example: TiFk20 -->
```csharp
// TI's 20-terminal "FK" leadless ceramic chip carrier (JEDEC MS-004): 8.89 square, 2.03
// high at most, five castellated terminals a side at 1.27, under a gold lid.
Lccc fk = Lccc.Standard(20) with { Name = "FK0020A" };
ComponentModel model = fk.Build();
```

## What the build rejects

- No terminals on a side, or a standoff and lid leaving the ceramic no height.
- Pads as wide as the pitch, a castellation wider than its pad or no thicker than the plating,
  or pads that do not reach past their castellation or that reach the middle.
- End pads that run off their side, or into the pads of the next side at the corner.
- An index chamfer of half the body or more, or one that cuts an end pad.
- A lid larger than the space inside the castellations, corners of half its side or more, or a
  lid size given with no lid.

## Not yet inputtable

- Only the top-left corner is chamfered; the other corners are square.
- The seal ring under the lid and the pads' plating are not modelled separately.
- Leaded ceramic chip carriers (with leads brazed to the pads).
