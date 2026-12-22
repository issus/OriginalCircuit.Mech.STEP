# Pin headers: `PinHeader`

Male breakaway pin headers, such as Würth's WR-PHD, Sullins' and Samtec's TSW and TSM. Square
posts stand in rows through a plastic insulator with breakaway notches between positions. The
template makes through-hole and surface-mount headers, vertical or right angle, in any number
of rows, and mixed headers with feet on their outer rows and tails on the rest. A vertical
header can carry a pick-and-place cap.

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
| `pin1`, `pin2`, … | The posts, gold by default (`PinColour`; see [Two finishes](#two-finishes)) |
| `cap` | The pick-and-place cap, where there is one |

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
alternate sides, pin 1's toward +Y. In two rows, each row's feet run outward. Only the outer
rows of a header can be surface mount.

![A 1 × 8 surface-mount header, its feet alternating](images/pin-header-smd.png)

<!-- example: PinHeaderSmd -->
```csharp
// A 1 × 8 surface-mount header: the feet alternate sides, pin 1's toward +Y.
var header = new PinHeader { Mount = HeaderMount.SurfaceMount, PinsPerRow = 8 };
ComponentModel model = header.Build();
```

`FootDirections` turns each row's feet, first row first, in the header's frame:
`HeaderFootDirection.PositiveY`, `NegativeY` or `Alternating` (column by column, the first
column's toward +Y). Entries for through-hole rows are not used. A one-row header with all its
feet on one side:

![A 1 × 6 surface-mount header, all its feet on one side](images/pin-header-one-sided-feet.png)

<!-- example: PinHeaderOneSidedFeet -->
```csharp
// A 1 × 6 vertical surface-mount header with all its feet on one side.
var header = new PinHeader
{
    Mount = HeaderMount.SurfaceMount, PinsPerRow = 6,
    FootDirections = [HeaderFootDirection.NegativeY],
};
ComponentModel model = header.Build();
```

![A 2 × 5 surface-mount header, each row's feet outward](images/pin-header-smd-dual.png)

<!-- example: PinHeaderSmdDual -->
```csharp
// A 2 × 5 surface-mount header: each row's feet run outward.
var header = new PinHeader { Mount = HeaderMount.SurfaceMount, Rows = 2, PinsPerRow = 5 };
ComponentModel model = header.Build();
```

A surface-mount right-angle header (`Style = HeaderStyle.RightAngle`) lies on its side as the
through-hole one does, its insulator on the board by default. Each pin bends down behind it,
and its leg stops on a foot running out from the leg's centre for `FootLength` (1.0 by
default). In one row, the feet run away from the insulator. In two rows, the first row's feet
run toward it and must stop short of it, unless it stands raised on them; the last row's run
away. By default the bend is the post's side, tightened if need be so the first row's leg
comes down onto its foot.

![A 1 × 4 surface-mount right-angle header](images/pin-header-smd-right-angle-single.png)

<!-- example: PinHeaderSmdRightAngleSingle -->
```csharp
// A 1 × 4 right-angle surface-mount header: its feet run away from the insulator.
var header = new PinHeader { Mount = HeaderMount.SurfaceMount, Style = HeaderStyle.RightAngle, PinsPerRow = 4 };
ComponentModel model = header.Build();
```

![A 2 × 5 surface-mount right-angle header](images/pin-header-smd-right-angle.png)

<!-- example: PinHeaderSmdRightAngle -->
```csharp
// A 2 × 5 surface-mount right-angle header (as Samtec TSM -DH): the posts level, the
// insulator on the board, each leg bent down onto a foot.
var header = new PinHeader
{
    Mount = HeaderMount.SurfaceMount, Style = HeaderStyle.RightAngle, Rows = 2, PinsPerRow = 5,
};
ComponentModel model = header.Build();
```

With `FootDirections`, both rows' feet can run away from the insulator. The first row's
feet must then stop short of the second row's legs:

![A 2 × 5 2.00 mm right-angle header, both rows' feet away from the insulator](images/pin-header-feet-away.png)

<!-- example: PinHeaderFeetAway -->
```csharp
// A 2 × 5 2.00 mm right-angle surface-mount header with both rows' feet running away from
// the insulator (as Harwin M22-543).
var header = new PinHeader
{
    Mount = HeaderMount.SurfaceMount, Style = HeaderStyle.RightAngle, Rows = 2, PinsPerRow = 5,
    Pitch = 2.0, PinSize = 0.5, FootLength = 1.0,
    FootDirections = [HeaderFootDirection.NegativeY, HeaderFootDirection.NegativeY],
};
ComponentModel model = header.Build();
```

By default each post or leg meets its foot at a sharp corner. `FootBendRadius` turns it round
a radius instead, measured at the lead's centre line. The foot's flat underside, from the end
of the bend to its tip, is the contact. A vertical header's insulator then stands above the
bends by default, at half the post plus the radius.

![A 1 × 6 surface-mount header, its posts bent round into their feet](images/pin-header-bent-feet.png)

<!-- example: PinHeaderBentFeet -->
```csharp
// A 1 × 6 surface-mount header whose posts turn into their feet round a 0.6 radius, the
// insulator standing above the bends.
var header = new PinHeader { Mount = HeaderMount.SurfaceMount, PinsPerRow = 6, FootBendRadius = 0.6 };
ComponentModel model = header.Build();
```

### Mixed mounts

`RowMounts` gives each row's mount, first row first, in place of `Mount`. Surface-mount rows
are made as above and through-hole rows as on a through-hole header. Only the outer rows may be
surface mount. A vertical header with any surface-mount row stands on their feet by default.

![A 3 × 5 header with its outer rows surface mount and its middle row through-hole](images/pin-header-mixed.png)

<!-- example: PinHeaderMixed -->
```csharp
// A 3 × 5 header (as Samtec TSM -TM): the outer rows surface mount, the middle row through-hole.
var header = new PinHeader
{
    Rows = 3, PinsPerRow = 5,
    RowMounts = [HeaderMount.SurfaceMount, HeaderMount.ThroughHole, HeaderMount.SurfaceMount],
};
ComponentModel model = header.Build();
```

### Two finishes

Headers are often plated gold where they mate and tin on the tails. `MatingColour` paints each
post from where it leaves the insulator's top, or a right-angle header's front, to its tip.
`TailColour` paints it from the insulator's underside, or a right-angle header's rear, to its
other end: the tail, the foot, or the bend, leg and foot. Each falls back to `PinColour`, and so
does the part of the post inside the insulator.

![A 2 × 5 header, gold where it mates and tin on its tails](images/pin-header-two-finish.png)

<!-- example: PinHeaderTwoFinish -->
```csharp
// A 2 × 5 header plated gold where it mates and tin on its tails, as Harwin's are.
var header = new PinHeader
{
    Rows = 2, PinsPerRow = 5,
    MatingColour = Palette.Default.Gold, TailColour = Palette.Default.Tin,
};
ComponentModel model = header.Build();
```

### Locating pegs

`Pegs` lists plastic pegs moulded under the insulator, in its colour, to go into non-plated
holes. Each `HeaderPeg` gives its centre (X, Y) in the header's frame, its `Diameter`, the
`Length` it reaches below the insulator's underside, and optionally a `TipChamfer` round its
end. A peg must lie under the insulator, clear in plan of every post, leg and foot. The envelope
reaches down to the lowest peg.

![A 2 × 6 2.00 mm surface-mount header on two locating pegs](images/pin-header-pegs.png)

<!-- example: PinHeaderPegs -->
```csharp
// A 2 × 6 2.00 mm surface-mount header located by two pegs between its rows, each ø1.0,
// reaching 1.5 below the insulator, their ends chamfered 0.2.
var header = new PinHeader
{
    Mount = HeaderMount.SurfaceMount, Rows = 2, PinsPerRow = 6, Pitch = 2.0, PinSize = 0.5,
    Pegs = [new HeaderPeg(-4.0, 0, 1.0, 1.5, 0.2), new HeaderPeg(4.0, 0, 1.0, 1.5, 0.2)],
};
ComponentModel model = header.Build();
```

### Pick-and-place cap

A vertical header can carry a flat plastic cap for pick and place. The cap is `CapLength`
along the rows and `CapWidth` across them, centred on the grid, with its top `CapHeight` above
the insulator's top. Its plate is `CapThickness` thick. With `CapStemWidth`, a stem that wide
stands under the plate on the insulator, giving a T section; without one, the plate rests on
the posts' tips. The stem, and the plate where the posts reach into it, are holed for the
posts under them.

![A Harwin M20-877 10-way header with its pick-and-place cap](images/pin-header-capped.png)

<!-- example: PinHeaderCapped -->
```csharp
// Harwin M20-877 (10 way) with its pick-and-place cap: a T-section cap 10.00 × 5.08, its top
// 6.90 above the insulator, on a stem standing on the insulator over the posts.
var header = new PinHeader
{
    Name = "M20-8771046P",
    Mount = HeaderMount.SurfaceMount,
    Style = HeaderStyle.Vertical,
    Rows = 1,
    PinsPerRow = 10,
    Pitch = 2.54,
    PinSize = 0.64,
    TipChamfer = 0.15,
    BodyLength = Dim.Range(25.05, 25.75, 25.4),
    BodyWidth = 2.50,
    BodyHeight = 2.54,
    BodyStandoff = 1.59,
    MatingLength = 5.80,
    FootLength = 2.54,
    NotchDepth = 0.25,
    Numbering = HeaderNumbering.AcrossRows,
    PinColour = Palette.Default.Gold,
    CapLength = 10.00,
    CapWidth = 5.08,
    CapHeight = 6.90,
    CapThickness = 1.20,
    CapStemWidth = 2.10,
};
ComponentModel model = header.Build();
```

## Parameters

The defaults are the common 2.54 mm header, as on Würth's WR-PHD drawings.

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Mount` | | `HeaderMount.ThroughHole` or `SurfaceMount` | `ThroughHole` |
| `Style` | | `HeaderStyle.Vertical` or `RightAngle` | `Vertical` |
| `RowMounts` | | Each row's mount, first row first, in place of `Mount` | Every row `Mount` |
| `FootBendRadius` | | Surface mount: the radius at the lead's centre line where each post or leg turns into its foot | None: a sharp corner |
| `FootDirections` | | Each row's foot direction, first row first: `HeaderFootDirection.PositiveY`, `NegativeY` or `Alternating` | One vertical row alternates, one right-angle row runs to −Y; of several, the first to +Y and the last to −Y |
| `Rows` | | The number of rows (surface mount: 1 or 2) | 1 |
| `PinsPerRow` | | The number of pins in each row | Required |
| `Pitch` | | The pitch along the rows | 2.54 |
| `RowPitch` | | The pitch between rows | `Pitch` |
| `PinSize` | | The square posts' side | 0.64 |
| `TipChamfer` | | The chamfer on each post's ends | 0.15 |
| `BodyLength` | L | The insulator's length along the rows | `PinsPerRow` × `Pitch` |
| `BodyWidth` | | The insulator's width across the rows; a right-angle header's height | `Rows` × `RowPitch` |
| `BodyHeight` | | The insulator's thickness along the posts; a right-angle header's depth | 2.54 |
| `BodyStandoff` | | The insulator's underside above the board | 0; vertical with surface-mount rows, the feet's thickness, or above their bends |
| `MatingLength` | | The posts past the insulator: above its top, or out of a right-angle header's front | 6.0 |
| `TailLength` | | Through-hole: the tails below the board | 3.0 |
| `TailOffset` | | Right angle: from the first row's tails or legs to the insulator's rear | 1.5 |
| `BendRadius` | | Right angle: each pin's bend radius at its centre line | `PinSize`, or less to bring the first surface-mount row's leg onto its foot |
| `FootLength` | | Surface mount: each foot's length from its post's or leg's centre to its tip | Vertical, 1.0 past the insulator; right angle, 1.0 |
| `NotchDepth` | | The depth of the V-shaped breakaway notches between columns (0 for none) | 0.25 |
| `Numbering` | | `HeaderNumbering.AcrossRows` or `AlongRows` | `AcrossRows` |
| `PinColour` | | The posts' plating | The palette's `Gold` |
| `MatingColour` | | The plating past the insulator's top or front | `PinColour` |
| `TailColour` | | The plating past the insulator's underside or rear: tails, feet, bends | `PinColour` |
| `Pegs` | | Locating pegs under the insulator: `HeaderPeg(X, Y, Diameter, Length, TipChamfer)` | None |
| `CapLength` | | Vertical: a pick-and-place cap's length along the rows | None: no cap |
| `CapWidth` | | The cap's width across the rows | Required with a cap |
| `CapHeight` | | The cap's top above the insulator's top | Required with a cap |
| `CapThickness` | | The cap plate's thickness | Resting on the posts' tips; with a stem, 1.0 |
| `CapStemWidth` | | The width of a stem under the plate, standing on the insulator | None: the plate rests on the posts |
| `Name` | | The part name | `HDR` + rows + `X` + pins per row + `P` + pitch (hundredths) + `V` or `R`, and `-SMD` (all rows) or `-MIX` (some), e.g. `HDR2X05P254V-SMD` |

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
- A `RowMounts` entry missing or extra for a row, or a surface-mount row that is not an outer
  row.
- Posts as wide as the pitch or the row pitch, or a tip chamfer of half the post's side or more.
- An insulator too small for the posts, standing below the board, or with no thickness. Posts
  that do not reach past their chamfer above or in front of it.
- Breakaway notches whose V would reach a post (as deep as half the gap between posts) or past
  the insulator's middle.
- Through-hole: tails no longer than their chamfer, or a `FootLength`. A `TailOffset` or
  `BendRadius` on a vertical header.
- Right angle: a bend no wider than half the post, reaching the insulator's rear, or reaching
  the next row.
- Surface mount: a `TailLength` with no through-hole row; a vertical insulator standing below
  the feet's top, or feet that do not run out past it. Right angle: a bend that does not turn
  down above its foot, or feet running toward an insulator on the board into it. A
  `FootDirections` entry missing or extra for a row, or given on a through-hole header. Feet that
  meet the next row's feet, posts or legs on the board. A `FootBendRadius` with no
  surface-mount row, no wider than half the post, as long as the foot, or (vertical) reaching up
  past the insulator's underside.
- A peg not wholly under the insulator, running into a post, leg or foot in plan, or chamfered
  as far as its radius or length.
- A pick-and-place cap on a right-angle header, without its length, width or height, with its
  top not above the posts' tips, with no stem and its plate not reaching them, or on a stem
  wider than itself.

## Not yet inputtable

- Surface-mount feet on an inner row.
- Shrouds and polarising keys.
- Stacked or dual insulators (spacers moved up the posts), and posts of different lengths.
- Flattened surface-mount feet: a foot is as thick as the post.
