# Moulded capacitors: `MouldedCapacitor`

Moulded tantalum, niobium-oxide and polymer chip capacitors in the EIA case sizes. Each is a
moulded body whose terminations run down each end and fold under it (a J-bend). The anode
(pin 1, `+`) is on the left, under a printed band. The symbols follow the KEMET drawings: L × W
× H overall, F the termination width, S its contact length under the body.

![A tantalum 3528-21 (case B) from six views](images/tantalum-capacitor.png)

## Orientation and terminals

L runs along X and W along Y. The terminations are pin 1 (`+`, left) and pin 2 (`−`, right).
Each one runs out of the body's end at `ExitHeight`, down the end face, and back under the body
for S. The body stands one termination thickness off the seating plane. Its length between the
ends is derived as L − 2 × the termination thickness. The envelope is L × W × H, centred.

| Body | Contents |
| --- | --- |
| `body` | The moulding, with the polarity band printed on its top |
| `pin1`, `pin2` | The terminations |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Dielectric` | | `CapacitorDielectric.Tantalum` (yellow, brown band), `Niobium` (orange) or `Polymer` (black, light band). Sets the colours and the family (`CAPMP-tantalum`, …). | `Tantalum` |
| `CaseCode` | | The EIA case code, used only in the default name | None |
| `L` | L | Overall length over the terminations (X) | Required |
| `W` | W | Body width (Y) | Required |
| `H` | H | Height | Required |
| `F` | F | Termination width | Required |
| `S` | S | The termination's contact length under the body, from the end | Required |
| `TerminationThickness` | | Termination thickness. It is also the body's standoff. | 0.10 |
| `ExitHeight` | | Height at which the terminations leave the body's ends | c + 0.35 (H − c) |
| `BandWidth` | | Width of the anode band on the top (0 for none) | 15 % of the body length |
| `TopRound` | | Radius rounding the body's top perimeter | min(0.1, 0.05 × min(W, H)) |
| `Name` | | The part name | `CAPMP-{CaseCode}`, or `CAPMP-{L}x{W}x{H}` |

## Presets

`MouldedCapacitor.Case(code, dielectric)`, with code:

| Code | EIA | Code | EIA |
| --- | --- | --- | --- |
| A | 3216-18 | S | 3216-12 |
| B | 3528-21 | T | 3528-12 |
| C | 6032-28 | U | 6032-15 |
| D | 7343-31 | W | 7343-15 |
| E | 7343-43 | V | 7343-20 |

## Full parameter set

<!-- example: TantalumCapacitor -->
```csharp
var tantalum = new MouldedCapacitor
{
    Name = "CAPMP3528X210N",
    CaseCode = "3528-21",
    Dielectric = CapacitorDielectric.Tantalum,
    L = Dim.Range(3.30, 3.70, 3.50),
    W = Dim.Range(2.60, 3.00, 2.80),
    H = Dim.Range(1.70, 2.10, 1.90),
    F = Dim.Range(2.10, 2.30, 2.20),
    S = Dim.Range(0.50, 1.10, 0.80),
    TerminationThickness = 0.10,
    ExitHeight = 0.75,
    BandWidth = 0.50,
    TopRound = 0.10,
};
ComponentModel model = tantalum.Build();
```

## What the build rejects

- Terminations that do not fit: the run out of the end, the drop down it and the fold under it
  must all have room. S must exceed about 1.5 × the termination thickness, and `ExitHeight` must
  leave room for two bends below it.

## Not yet inputtable

- Only wrap-round (J-bend) terminations: no bottom-only (face-down) form.
- The termination's height up the end face cannot be set.
- The body's draft is fixed at 3°.
