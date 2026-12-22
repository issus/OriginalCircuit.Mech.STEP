# Dual in-line packages: `Dip`

Plastic dual in-line packages for through-hole mounting: JEDEC MS-001 (300 mil) and MS-011
(600 mil), and any other DIP drawn with the same dimensions. The part has:

- a moulded **body**, drafted both ways from the parting line, standing A1 off the board;
- a half-round **notch** in the top at the pin-1 end, and optionally a **dimple** or dot by pin 1;
- two rows of **leads**. Each leaves the body's side level and bends down. It runs as a wide
  **shoulder** (b2) to the seating plane, then on as a narrow **tail** (b) through the board.

![A PDIP-8 from six views](images/dip-pdip8.png)

## Orientation, numbering and terminals

The rows run along Y. Pin 1 is at the top of the left row. Pins are numbered down the left, then
up the right. The origin is at the body's centre. Z = 0 is the seating plane: the top of the
board, where the shoulders stop. The tails stand straight, `RowSpacing` (eA) apart, so their
centres are the holes: (±eA/2, row offsets). They run on below the board for L.

| Body | Contents |
| --- | --- |
| `body` | The moulding |
| `pin1` … `pinN` | The leads, each shoulder and tail one solid |

Each terminal's seating contact is the tail's cross-section (b × c) where it passes through the
seating plane: the hole's position and the lead it must take. The envelope spans the body and
the leads across X, D (or the outermost shoulder, if longer) along Y, and from the tails' tips
(−L) to the top of the body (A1 + A2).

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `D` | D | Body length along the rows (Y) | Required |
| `E1` | E1 | Body width across the rows (X), at the parting line | Required |
| `A2` | A2 | Body thickness | Required |
| `A1` | A1 | The seating plane to the body's underside | 0.51 |
| `A` | A | Seated height. Used only as a check: the build warns when A1 + A2 is above it. | No check |
| `Pitch` | e | Lead pitch along each row | Required |
| `RowSpacing` | eA | The rows' spacing, centre to centre, with the leads straight (7.62, 10.16 or 15.24) | Required |
| `SplayedRowSpacing` | | The rows' spacing at the board when the leads are formed out wider than `RowSpacing` (see below) | None: straight leads |
| `LeadWidth` | b | Width of the tail, below the seating plane | Required |
| `ShoulderWidth` | b2 (b1 on some drawings) | Width of the shoulder, from the body down to the seating plane | Required |
| `EndShoulderWidth` | b3 | Shoulder width of each row's first and last lead (the end places) | `ShoulderWidth` |
| `LeadThickness` | c | Lead thickness | Required |
| `L` | L | The tail's length, from the seating plane to the tip | Required |
| `PinsPerSide` | | Lead places in each row | Required |
| `Omit` | | Places left empty (see below) | None |
| `NumberByPlace` | | Whether leads keep their places' numbers when places are omitted | `true` |
| `ExitHeight` | | Height of the parting line, where the leads leave the body (their centre line) | A1 + 0.4 A2 |
| `BendRadius` | | Radius of the leads' bend down, to their centre line | min(0.4, (eA − E1)/2) |
| `Draft` | | Draft of the body's sides, degrees, both ways from the parting line | 8 |
| `TopRound` | | Radius rounding the body's top perimeter | min(0.2, 0.05 × min(E1, D, A2)) |
| `BottomRound` | | Radius rounding the body's bottom perimeter | Half the top round |
| `NotchDiameter` | | Diameter of the half-round notch in the top at the pin-1 end; 0 for none | min(1.6, 0.25 E1) |
| `NotchDepth` | | Depth of the notch below the top | min(0.5, a quarter of the body above the parting line) |
| `Pin1` | | `Pin1Mark.None`, `Dimple`, `Dot` or `Square`, by pin 1 on the top | `Pin1Mark.None` |
| `Pin1Diameter` | | Diameter of the pin-1 mark | min(1.0, 0.2 × min(E1, D)) |
| `Pin1Bevel` | | A 45° bevel along the top edge on pin 1's side, this far in across the top (see below) | None |
| `Kind` | | The family name used in the default name | `"PDIP"` |
| `Name` | | The part name | `{Kind}-{pins}`, with `-{eA in mil}MIL` when eA is not 300 mil |

E, the width over the shoulders, follows from eA and c (eA + c) and is not entered.

## Omitted places

`Omit` lists places to leave empty. Places are numbered as though every one were filled: 1 at
the top of the left row, down the left, then up the right. Offline switchers often leave
place 6 of a DIP-8 empty, and their drawings keep the other leads' numbers (1–5, 7 and 8).
`Dip` does the same by default. Set `NumberByPlace = false` to number the leads that remain 1,
2, 3, … in order, as the [dual-row templates](dual-row-packages.md) do.

<!-- example: DipOmitted -->
```csharp
// A DIP-8 with place 6 empty, as offline switchers keep their drain clear: the leads keep
// their place numbers, 1-5, 7 and 8.
Dip dip = Dip.Standard(8) with { Name = "PDIP-8B", Omit = [6] };
ComponentModel model = dip.Build();
```

## Splayed leads

Some parts come with their leads formed out wider than the body's rows, such as Toshiba's
photocouplers in their wide lead form (rows 7.62 apart at the body, 10.16 at the board).
`SplayedRowSpacing` gives the rows' spacing at the board. Each lead still leaves the body level
and bends down at `RowSpacing`. It then runs straight down a little, splays out along a dogleg
of two equal bends, and runs straight down again to stand at `SplayedRowSpacing` through the
board. The terminals, and the envelope, are at the wider spacing.

![A four-pin photocoupler with splayed leads, from six views](images/dip4-splayed-leads.png)

<!-- example: SplayedDip4 -->
```csharp
// A four-pin photocoupler with Toshiba's wide lead form: the leads bend down 7.62 apart and
// splay out to rows 10.16 apart at the board.
Dip coupler = Dip.Standard(8) with { PinsPerSide = 2, D = 4.58, SplayedRowSpacing = 10.16 };
ComponentModel model = coupler.Build();
```

## A bevelled pin-1 edge

`Pin1Bevel` cuts a 45° bevel along the whole top edge on pin 1's side (−X), `Pin1Bevel` in across
the top from where the top and the drafted side would meet, as on `DualRowPackage`. It must stay
above the leads and short of the notch. A pin-1 mark moves in across the top by the bevel.

![A four-pin DIP with a bevelled pin-1 edge, from six views](images/dip4-pin1-bevel.png)

<!-- example: BevelledDip4 -->
```csharp
// A four-pin DIP marked by a 0.4 bevel along the top edge over pins 1 and 2, with no notch.
Dip dip = Dip.Standard(8) with { PinsPerSide = 2, D = 4.58, Pin1Bevel = 0.4, NotchDiameter = 0 };
ComponentModel model = dip.Build();
```

## End leads

Some drawings give the leads at the ends of each row a narrower shoulder (JEDEC b3, the "half
leads"). `EndShoulderWidth` gives it to the leads in each row's end places, pins 1, N, N + 1
and 2N for N places a row. An omitted end place leaves its neighbour the ordinary
`ShoulderWidth`. It must be wider than the tail and keep clear of the next lead's shoulder.

![TI's NFG0016E PDIP-16 with narrower end leads, from six views](images/pdip16-end-leads.png)

<!-- example: TiNfgPdip16 -->
```csharp
// TI's NFG0016E PDIP-16 (National N16E), inches converted: shoulders .060 wide, but the
// four end leads' .039 (a vendor option on the drawing).
Dip dip = Dip.Standard(16) with
{
    D = Dim.Range(18.92, 19.18, 19.05), E1 = Dim.Range(6.10, 6.60, 6.35), A2 = 3.30, A1 = 0.38,
    LeadWidth = Dim.Range(0.38, 0.56, 0.46), ShoulderWidth = 1.52, EndShoulderWidth = 0.99,
    LeadThickness = Dim.Range(0.20, 0.30, 0.25), L = Dim.Range(3.18, 3.43, 3.30),
};
ComponentModel model = dip.Build();
```

## Presets

| Call | Gives |
| --- | --- |
| `Dip.Standard(8/14/16/18/20)` | JEDEC MS-001, 300 mil: 6.35 wide body, 3.30 thick on a 0.38 standoff (A 5.33 at most), rows 7.62 apart, 2.54 pitch, b 0.46, b2 1.52, c 0.25, L 3.30 |
| `Dip.Wide(24/28/40)` | JEDEC MS-011, 600 mil: 13.97 wide body, 3.81 thick on a 0.38 standoff (A 6.35 at most), rows 15.24 apart, 2.54 pitch, b 0.46, b2 1.27, c 0.25, L 3.30 |

The body lengths D are JEDEC's: 9.27 (8 leads), 19.05 (14), 19.30 (16), 22.86 (18) and 26.16
(20); 31.75 (24), 36.83 (28) and 52.07 (40) at 600 mil. Every dimension is given as the
drawing's range, so a maximum-material build gives the largest body JEDEC allows. Makers' bodies
differ by a few tenths: for a library part, enter its own drawing.

<!-- example: DipPreset -->
```csharp
// A 16-lead 300-mil PDIP (a CD4046BE, say), from the JEDEC preset.
Dip dip = Dip.Standard(16) with { Name = "PDIP-16" };
ComponentModel model = dip.Build();
```

![A 600-mil PDIP-28 from six views](images/dip-pdip28-wide.png)

## Full parameter set

<!-- example: Pdip8 -->
```csharp
// A JEDEC MS-001 PDIP-8 (300 mil), every dimension from the drawing.
var dip = new Dip
{
    Name = "PDIP-8",
    Kind = "PDIP",
    PinsPerSide = 4,
    D = Dim.Range(9.02, 10.16, 9.27),
    E1 = Dim.Range(6.10, 7.11, 6.35),
    A2 = Dim.Range(2.92, 4.95, 3.30),
    A1 = 0.38,
    A = 5.33,
    Pitch = 2.54,
    RowSpacing = 7.62,
    LeadWidth = Dim.Range(0.36, 0.56, 0.46),
    ShoulderWidth = Dim.Range(1.14, 1.78, 1.52),
    LeadThickness = Dim.Range(0.20, 0.36, 0.25),
    L = Dim.Range(2.92, 3.81, 3.30),
    ExitHeight = 1.70,
    BendRadius = 0.25,
    Draft = 8,
    TopRound = 0.16,
    BottomRound = 0.08,
    NotchDiameter = 1.60,
    NotchDepth = 0.50,
    Pin1 = Pin1Mark.Dimple,
    Pin1Diameter = 1.00,
};
ComponentModel model = dip.Build();
```

`BendRadius` is 0.25 here, not the 0.4 default, so the maximum-material build (E1 7.11) still
has room for the bend between the body and the rows.

## What the build rejects

- Rows that do not stand clear of the body: (eA − E1)/2 not more than c/2.
- A bend radius not more than c/2, or larger than the room outside the body or the exit height.
- A shoulder (or an end lead's) no wider than the tail, or not clear of its neighbour's at the
  pitch.
- An exit height that puts the lead's thickness outside the body's side.
- A notch half the body's width or more, or deeper than the body above the parting line.
- Omitted places out of range, every place omitted, or no `PinsPerSide`.
- A `SplayedRowSpacing` no wider than eA, or too far out to reach in the drop below the bend.
- A pin-1 bevel that reaches down to the leads or across to the notch.

## Not yet inputtable

- Leads sprung out to eB, as they come from the tube: the model has them straight, at eA (or
  formed out to `SplayedRowSpacing`, straight below the dogleg).
- Tapered tail tips.
- Ceramic (CERDIP) and side-brazed bodies.
