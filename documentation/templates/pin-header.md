# Pin headers: `PinHeader`

Male breakaway pin headers, such as Würth's WR-PHD, Sullins' and Samtec's TSW and TSM. Square
posts stand in rows through a plastic insulator with breakaway notches between positions. The
template makes through-hole headers, vertical or right angle, in any number of rows, and
surface-mount vertical headers in one or two rows.

![A 2 × 3 vertical header, as Würth's 61300621121, from six views](images/pin-header-2x3.png)

## Orientation and terminals

Seen from above, the rows run along X. Pin 1 is the top-left position: the first row is at +Y
and the first column at −X. The origin is the centre of the pin grid, and Z = 0 is the board's
top. Columns are `Pitch` apart and rows `RowPitch` apart.

Pins are numbered across the rows first (`HeaderNumbering.AcrossRows`): 1 and 2 in the first
column, 3 and 4 in the next. `HeaderNumbering.AlongRows` numbers the first row 1 to n and the
next n + 1 to 2n instead.

A through-hole terminal's seating contact is its tail's square section at the board, the hole
it takes. A surface-mount terminal's is its foot's underside.

| Body | Contents |
| --- | --- |
| `body` | The insulator, black |
| `pin1`, `pin2`, … | The posts, gold by default (`PinColour`) |

### Vertical

The insulator is `BodyLength` × `BodyWidth`, centred on the grid, and `BodyHeight` tall from
`BodyStandoff`. The posts stand `MatingLength` above it. Through-hole, the tails run
`TailLength` below the board.

### Right angle

The header lies on its side behind its holes, toward +Y. The insulator's `BodyHeight` runs along
Y, starting `TailOffset` behind the first row's tails, and its `BodyWidth` stands up from
`BodyStandoff`. The first row's pins are lowest, with their tails nearest the insulator. Each
pin runs level out of the insulator's front for `MatingLength` and back out of its rear, where
it bends down round `BendRadius` (at its centre line) into its tail.

![A 2 × 4 right-angle header, as Würth's 61300821021](images/pin-header-right-angle.png)

<!-- example: PinHeaderRightAngle -->
```csharp
// A 2 × 4 right-angle header, as Würth's 61300821021.
var header = new PinHeader { Style = HeaderStyle.RightAngle, Rows = 2, PinsPerRow = 4 };
ComponentModel model = header.Build();
```

### Surface mount

Each post stops on the board in a foot as thick as the post, running out from the post's
centre for `FootLength`. The insulator stands on the feet by default. In one row, the feet
alternate sides, pin 1's toward +Y. In two rows, each row's feet run outward.

![A 1 × 8 surface-mount header, its feet alternating](images/pin-header-smd.png)

<!-- example: PinHeaderSmd -->
```csharp
// A 1 × 8 surface-mount header: the feet alternate sides, pin 1's toward +Y.
var header = new PinHeader { Mount = HeaderMount.SurfaceMount, PinsPerRow = 8 };
ComponentModel model = header.Build();
```

![A 2 × 5 surface-mount header, each row's feet outward](images/pin-header-smd-dual.png)

<!-- example: PinHeaderSmdDual -->
```csharp
// A 2 × 5 surface-mount header: each row's feet run outward.
var header = new PinHeader { Mount = HeaderMount.SurfaceMount, Rows = 2, PinsPerRow = 5 };
ComponentModel model = header.Build();
```

## Parameters

The defaults are the common 2.54 mm header, as on Würth's WR-PHD drawings.

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Mount` | | `HeaderMount.ThroughHole` or `SurfaceMount` | `ThroughHole` |
| `Style` | | `HeaderStyle.Vertical` or `RightAngle` (through-hole only) | `Vertical` |
| `Rows` | | The number of rows (surface mount: 1 or 2) | 1 |
| `PinsPerRow` | | The number of pins in each row | Required |
| `Pitch` | | The pitch along the rows | 2.54 |
| `RowPitch` | | The pitch between rows | `Pitch` |
| `PinSize` | | The square posts' side | 0.64 |
| `TipChamfer` | | The chamfer on each post's ends | 0.15 |
| `BodyLength` | L | The insulator's length along the rows | `PinsPerRow` × `Pitch` |
| `BodyWidth` | | The insulator's width across the rows; a right-angle header's height | `Rows` × `RowPitch` |
| `BodyHeight` | | The insulator's thickness along the posts; a right-angle header's depth | 2.54 |
| `BodyStandoff` | | The insulator's underside above the board | 0; surface mount, the feet's thickness |
| `MatingLength` | | The posts past the insulator: above its top, or out of a right-angle header's front | 6.0 |
| `TailLength` | | Through-hole: the tails below the board | 3.0 |
| `TailOffset` | | Right angle: from the first row's tails to the insulator's rear | 1.5 |
| `BendRadius` | | Right angle: each pin's bend radius at its centre line | `PinSize` |
| `FootLength` | | Surface mount: each foot's length from its post's centre to its tip | 1.0 past the insulator |
| `NotchDepth` | | The depth of the V-shaped breakaway notches between columns (0 for none) | 0.25 |
| `Numbering` | | `HeaderNumbering.AcrossRows` or `AlongRows` | `AcrossRows` |
| `PinColour` | | The posts' plating | The palette's `Gold` |
| `Name` | | The part name | `HDR` + rows + `X` + pins per row + `P` + pitch (hundredths) + `V` or `R`, and `-SMD`, e.g. `HDR2X05P254V-SMD` |

With only `PinsPerRow` given, a header is the usual 2.54 mm single row:

![A 1 × 10 vertical header](images/pin-header-1x10.png)

<!-- example: PinHeaderSingle -->
```csharp
// A 1 × 10 vertical through-hole header, everything else the 2.54 mm defaults.
var header = new PinHeader { PinsPerRow = 10 };
ComponentModel model = header.Build();
```

## Full parameter set

<!-- example: PinHeaderDual -->
```csharp
var header = new PinHeader
{
    Name = "61300621121",
    Mount = HeaderMount.ThroughHole,
    Style = HeaderStyle.Vertical,
    Rows = 2,
    PinsPerRow = 3,
    Pitch = 2.54,
    RowPitch = 2.54,
    PinSize = Dim.Range(0.49, 0.79, 0.64),
    TipChamfer = 0.15,
    BodyLength = Dim.Range(7.32, 7.92, 7.62),
    BodyWidth = Dim.Range(4.93, 5.23, 5.08),
    BodyHeight = Dim.Range(2.39, 2.69, 2.54),
    BodyStandoff = 0,
    MatingLength = Dim.Range(5.8, 6.2, 6.0),
    TailLength = Dim.Range(2.8, 3.2, 3.0),
    NotchDepth = 0.25,
    Numbering = HeaderNumbering.AcrossRows,
};
ComponentModel model = header.Build();
```

## What the build rejects

- No rows or no pins in a row.
- A surface-mount header that is right angle or has more than two rows.
- Posts as wide as the pitch or the row pitch, or a tip chamfer of half the post's side or more.
- An insulator too small for the posts, standing below the board, or with no thickness. Posts
  that do not reach past their chamfer above or in front of it.
- Breakaway notches whose V would reach a post (as deep as half the gap between posts) or past
  the insulator's middle.
- Through-hole: tails no longer than their chamfer, or a `FootLength`. A `TailOffset` or
  `BendRadius` on a vertical header.
- Right angle: a bend no wider than half the post, reaching the insulator's rear, or reaching
  the next row.
- Surface mount: a `TailLength`, `TailOffset` or `BendRadius`; an insulator standing below the
  feet's top; feet that do not run out past the insulator.

## Not yet inputtable

- Surface-mount right-angle headers, and surface-mount headers with more than two rows.
- Shrouds, polarising keys, locating pegs and pick-and-place caps.
- Stacked or dual insulators (spacers moved up the posts), and posts of different lengths.
- Flattened surface-mount feet: a foot is as thick as the post.
