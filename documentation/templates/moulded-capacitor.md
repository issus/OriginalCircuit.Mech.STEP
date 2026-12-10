# Moulded capacitors: `MouldedCapacitor`

Moulded tantalum, niobium-oxide and polymer chip capacitors in the EIA case sizes. Each is a
moulded body whose terminations run down each end and fold under it (a J-bend), or, on
undertab and face-down parts, plates under the body only. The anode
(pin 1, `+`) is on the left, under a printed band. The symbols follow the KEMET drawings: L × W
× H overall, F the termination width, S its contact length under the body.

![A tantalum 3528-21 (case B) from six views](images/tantalum-capacitor.png)

## Orientation and terminals

L runs along X and W along Y. The terminations are pin 1 (`+`, left) and pin 2 (`−`, right).
Each one runs out of the body's end at `ExitHeight`, down the end face, and back under the body
for S. The body stands one termination thickness off the seating plane. Its length between the
ends is derived as L − 2 × the termination thickness. The envelope is L × W × H, centred.

With `Terminations = CapacitorTerminations.BottomOnly`, nothing runs up the ends. Each
termination is a plate F wide and S long under the body, from its end inwards, one termination
thickness thick. The moulding runs the full length L, its ends flush with the plates. By default
the plates are set flush into its underside, so the moulding meets the seating plane between
them. Set `Standoff` to the termination thickness to have it sit on the plates instead.

| Body | Contents |
| --- | --- |
| `body` | The moulding, with the polarity band printed on its top |
| `pin1`, `pin2` | The terminations |
| `pin3` | The centre terminal, where there is one |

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
| `Terminations` | | `CapacitorTerminations.Wraparound` (J-bend) or `BottomOnly` (undertab, face-down) | `Wraparound` |
| `TerminationThickness` | | Termination thickness. With wraparound terminations it is also the body's standoff. | 0.10 |
| `Standoff` | | Bottom-only: the moulding's underside above the seating plane, 0 to the termination thickness | 0: plates set flush into the underside |
| `ExitHeight` | | Height at which the terminations leave the body's ends. Bottom-only: the moulding's parting line. | Wraparound c + 0.35 (H − c); bottom-only the standoff |
| `BandWidth` | | Width of the anode band on the top (0 for none) | 15 % of the body length |
| `TopRound` | | Radius rounding the body's top perimeter | min(0.1, 0.05 × min(W, H)) |
| `CentreTerminalLength` | | A centre terminal under the body: its length along it (X) | None: no centre terminal |
| `CentreTerminalWidth` | | The centre terminal's width across the body (Y) | F |
| `CentreTerminalOffset` | | The centre terminal's centre along X, from the body's centre | 0 |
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

## Full parameter set: bottom-only terminations

![A 2012-size polymer capacitor with undertab terminations, from six views](images/undertab-capacitor.png)

<!-- example: UndertabCapacitor -->
```csharp
// A 2012-size polymer capacitor with undertab terminations: plates under the body only,
// flush with its ends and set flush into its underside.
var polymer = new MouldedCapacitor
{
    Name = "CAPMP2012X90N-UT",
    CaseCode = "2012-09",
    Dielectric = CapacitorDielectric.Polymer,
    Terminations = CapacitorTerminations.BottomOnly,
    L = Dim.Range(1.90, 2.10, 2.00),
    W = Dim.Range(1.15, 1.35, 1.25),
    H = Dim.Range(0.80, 1.00, 0.90),
    F = Dim.Range(0.80, 1.00, 0.90),
    S = Dim.Range(0.40, 0.60, 0.50),
    TerminationThickness = 0.05,
    Standoff = 0,
    ExitHeight = 0,
    BandWidth = 0.30,
    TopRound = 0.05,
};
ComponentModel model = polymer.Build();
```

## Centre terminal

Some polymer chips carry a third terminal, a second cathode plate in the middle of the
underside (the anode at one end, cathodes at the other end and in the middle). Set
`CentreTerminalLength` to add it. It is a plate the thickness of the terminations, flush in
the underside like bottom-only plates (or under the body where the body stands off it), and is
reported as terminal 3, function `-`.

![A V-case polymer capacitor with a centre terminal, from six views](images/centre-terminal-capacitor.png)

<!-- example: CentreTerminalCapacitor -->
```csharp
// A V-case (7343-20) polymer chip with a second cathode plate in the middle of its underside
// (the three-terminal layout of Panasonic's SP-Cap GX-L).
var polymer = MouldedCapacitor.Case("V", CapacitorDielectric.Polymer) with
{
    Terminations = CapacitorTerminations.BottomOnly,
    CentreTerminalLength = 1.6,
    CentreTerminalWidth = 2.4,
};
ComponentModel model = polymer.Build();
```

## What the build rejects

- Terminations that do not fit: the run out of the end, the drop down it and the fold under it
  must all have room. S must exceed about 1.5 × the termination thickness, and `ExitHeight` must
  leave room for two bends below it.
- Bottom-only plates that meet (2S not less than L) or are wider than the body, a standoff
  below 0 or above the termination thickness, or a `Standoff` given with wraparound
  terminations.
- A centre terminal within 0.05 of an end terminal, wider than the body, or given a width or
  offset without a length.

## Not yet inputtable

- The termination's height up the end face cannot be set.
- The body's draft is fixed at 3°.
