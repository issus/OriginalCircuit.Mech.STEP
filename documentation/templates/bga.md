# Ball grid arrays: `Bga`

Ball grid arrays: solder balls in a grid on the underside of the package. The template builds
the four ways BGAs are made:

| `Construction` | What it builds | Typical packages |
| --- | --- | --- |
| `Moulded` (the default) | A laminate substrate under a moulded cap. The cap is sawn flush with the substrate, or smaller than it and drafted. | FBGA, TFBGA, VFBGA, CABGA, PBGA |
| `Lidded` | A laminate substrate under a metal lid (heat spreader) | Flip-chip BGA (FCBGA) with a lid |
| `BareDie` | A laminate substrate with the bare silicon die on top | Flip-chip BGA with the die exposed |
| `WaferLevel` | The silicon die itself, with the balls on its face and an optional backside coating | WLCSP, wafer-level CSP |

Each ball is a sphere of diameter b resting on the seating plane. It is cut off where it meets
its pad on the body's underside, at the ball height A1. Wafer-level and flip-chip parts on copper
pillars take `TerminalShape = BgaTerminalShape.Pillar` instead: rounded squares b on a side,
standing A1 from the seating plane to the body.

The balls can be laid out two ways:

- **A grid** named the JEDEC way: `Rows` × `Columns`, with A1 at the top left. You can keep only
  the outer rings, stagger the grid, put blocks back (a central thermal array) and leave
  balls or blocks out.
- **An explicit list** (`Balls`), with any names.

![A 169-ball VFBGA from six views](images/bga-vfbga169.png)

## Orientation and naming

D runs along Y and E along X. The envelope is E × D × A, centred, from the seating plane up.
The drawings' D1 and E1, the spans between the outer balls' centres, also run along Y and X.

- **Rows** are lettered from the top: A, B, … The letters I, O, Q, S, X and Z are skipped.
  After Y come AA, AB, …, AY, then BA, BB, ….
- **Columns** are numbered from the left, so A1 is the top-left ball seen from above. Seen from
  below, as the drawings' bottom views show it, A1 is at the top right of the image (or at the
  bottom left, if the drawing flips the view top to bottom).
- **Explicit** balls take the names you give them.

`Bga.BallName(row, column)` gives the name of a grid place (both counted from 0).
`Bga.TryParseBallName("AB12", out int row, out int column)` reads one back. Use them to build
`Omit` or `Populate` lists in code.

| Body | Contents |
| --- | --- |
| `substrate` | The laminate substrate (all but wafer level) |
| `cap` | The moulded cap (`Moulded`) |
| `lid` | The metal lid (`Lidded`) |
| `die` | The bare die (`BareDie`), or the whole body (`WaferLevel`) |
| `coating` | A wafer-level die's backside coating, when `CoatingThickness` is given |
| `ball {name}` | Each ball, for example `ball A1` or `ball AB12` |

Colours come from the palette: `Substrate` for the laminate, `Epoxy` for the cap and the
coating, `Lid` for the lid, `Silicon` for a die and `Tin` for the balls. The A1 mark is
`Marking` (white), or `LidMarking` (dark) on a lid.

### Terminals and seating contact

Each ball is a terminal named after the ball. A ball touches the seating plane at a single
point, so its seating contact is its outline in plan instead. This is a circle (drawn as a
32-sided polygon) as wide as the ball at its widest, which is the area its land must cover.
That width is b when A1 is at least half of b. When A1 is less, the ball is cut below its
equator and its widest point is its pad. The terminal's position is the ball's centre on
Z = 0.

A copper pillar stands on the plane on its flat underside, so its seating contact is that
underside: the square less its rounded corners. Its body is named `pillar A1`, `pillar A2`, …,
and is copper-coloured.

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Construction` | | `Moulded`, `Lidded`, `BareDie` or `WaferLevel` | `Moulded` |
| `D` | D | Body length (Y) | Required |
| `E` | E | Body width (X) | Required |
| `A` | A | Seated height: seating plane to the top of the body | Required |
| `A1` | A1 | Ball height: seating plane to the body's underside. Less than b for balls; the pillars' height for pillars. | Required |
| `A2` | A2 | Body thickness. A1 + A2 may fall short of A (a warning), not exceed it. | A − A1 |
| `BallDiameter` | b | Ball diameter at its widest; for pillars, the pillar's side | Required |
| `TerminalShape` | | `BgaTerminalShape.Ball` or `Pillar` | `Ball` |
| `PillarCornerRadius` | | Pillars: the radius of their corners in plan; 0 for square | 0.15 b |
| `PillarCapHeight` | | Pillars: the height of a solder cap under each pillar, between it and the board | None: the pillar stands on the board |
| `PillarCapDiameter` | | Pillars: the solder cap's diameter | b |
| `SubstrateThickness` | | The laminate's thickness (not at wafer level) | 0.35 × A2 (0.10 to 0.56) moulded; 0.45 × A2 (0.30 to 1.60) flip chip |
| `CornerChamfer` | | A chamfer on the body's A1 corner in plan, the index seen from above and below. It must clear ball A1. | None |
| `Pin1` | | `Pin1Mark.None`, `Dimple`, `Dot` or `Square`, near the A1 corner of the top | `Dot`; `None` on a bare die |
| `Pin1Diameter` | | Diameter of the A1 mark | min(1.0, 0.1 × the top's smaller side) |
| `Pin1At` | | The centre of a dot, dimple or square A1 mark on the top, from the body's centre (top view), e.g. `new Vec2(-0.33, -0.20)`. See [Moving the A1 mark](#moving-the-a1-mark). | Near the A1 corner, clear of any index chamfer |
| `Kind` | | The family name | See [Family and name](#family-and-name) |
| `Name` | | The part name | `{family}-{balls}`, for example `VFBGA-169` |
| **Grid** | | | |
| `Rows`, `Columns` | | Grid size | Both required for a grid |
| `Pitch` | e | Ball pitch between columns, and between rows unless `RowPitch` is given | Required for a grid |
| `RowPitch` | | Pitch between rows (Y), where it differs | `Pitch` |
| `D1`, `E1` | D1, E1 | Spans between the outer rows' and columns' centres. Checked against the grid. | Not checked |
| `FirstColumnOffset` | F (ST) | From the body's −X edge to column 1's centre, for a grid off the body's centre | Centred |
| `FirstRowOffset` | G (ST) | From the body's +Y edge to row A's centre, for a grid off the body's centre | Centred |
| `Rings` | | How many outer rings are populated | All |
| `Staggered` | | Populate alternate places only, chequerboard fashion, A1 included. Give the grid at the stagger's half pitch. | `false` |
| `Populate` | | Balls put back after `Rings` and `Staggered`: names (`"H8"`) or blocks between two corners (`"H8:N14"`) | None |
| `Omit` | | Balls left out, names or blocks (`"A4:T6"`). Applied last. | None |
| **Explicit** | | | |
| `Balls` | | Every ball: `new BgaBall(name, x, y)`, with the centre at (x, y). Overrides the grid. | None |
| **Cap, lid or die** (on a substrate) | | | |
| `CapD`, `CapE` | | Size along Y and X, at its foot | Moulded: the substrate's size (sawn flush). Lid: the substrate less 6 % of its smaller side (0.5 to 3.0) all round. Die: 40 % of the substrate. |
| `CapDraft` | | Draft of its sides, degrees | 10 for a moulded cap smaller than the substrate, otherwise none |
| `CapCornerRadius` | | Radius of its corners in plan | 0 for a moulded cap; min(1.0, 5 % of the smaller side) for a lid; square for a die |
| `CapTopRound` | | Radius rounding its top edge | min(0.2, 0.2 × its thickness) for an overmoulded cap; min(0.1, 0.2 × its thickness) for a lid; none for a sawn cap or a die |
| `LidFlangeThickness` | | A lid's stepped flange: its thickness above the substrate (see below) | None: a plain plate |
| `LidTopD`, `LidTopE` | | The size of a flanged lid's raised top | The lid less max(1.0, 10 % of its smaller side) each side |
| **Underside** (on a substrate) | | | |
| `UndersideStripWidth` | | Width of an encapsulant strip under the substrate, along Y (see below) | None |
| `UndersideStripHeight` | | How far the strip stands proud of the substrate | min(0.1, A1 / 3) |
| `UndersideStripLength` | | The strip's length along Y | The ball field's length less one pitch, within D − 0.6 |
| `UndersideStripX` | | The strip's centre in X | 0 |
| **Wafer level** | | | |
| `CoatingThickness` | | Thickness of the backside coating on the die | None |

The cap, lid or die fills the height from the substrate to A1 + A2. A cap whose size is not
given fills the substrate exactly, as when MAP-moulded strips are sawn apart. The report
records this as derived, not assumed, so a sawn FBGA needs no `CapD` or `CapE`.

At wafer level there is no substrate or cap. Giving `SubstrateThickness` or any `Cap…`
property is an error, and so is a `CoatingThickness` on anything else.

### Family and name

Without `Kind`, the family comes from the construction. For a moulded body it follows JESD30:
a profile letter for the seated height, then F for a fine pitch (under 1.00), then BGA.

| Height A (its maximum, if a range) | Letter | Example |
| --- | --- | --- |
| ≤ 0.50 | X | XFBGA |
| ≤ 0.65 | U | UFBGA |
| ≤ 0.80 | W | WFBGA |
| ≤ 1.00 | V | VFBGA |
| ≤ 1.20 | T | TFBGA |
| ≤ 1.70 | L | LFBGA, LBGA |
| over 1.70 | none | FBGA, BGA |

Lidded and bare-die packages are `FCBGA`, and wafer-level packages `WLCSP`. Set `Kind` for
anything else, such as `"PBGA"` or `"CSP"`.

## Presets

| Preset | Builds |
| --- | --- |
| `Bga.Fbga(rows, columns, pitch, d, e, height = 1.20)` | A full grid on a sawn moulded body, D and E ±0.10, with the typical ball for the pitch |
| `Bga.Pbga(rows, columns, body, pitch = 1.27, rings = null)` | A square overmoulded PBGA (JEDEC MS-034): 0.56 substrate, 2.33 high, the cap 3 mm or more smaller than the body |
| `Bga.FlipChip(rows, columns, body, pitch = 1.00, lid = true)` | A square FCBGA: 1.15 substrate under a 1.25 lid, or with a 0.85 bare die |
| `Bga.Wlcsp(rows, columns, pitch, d, e)` | A wafer-level CSP 0.50 high with a 0.025 backside coating, at pitches up to 0.50 |
| `Bga.TypicalBall(pitch)` | The typical ball diameter and height for a pitch, as ranges |

The typical balls are:

| Pitch | b | A1 |
| --- | --- | --- |
| 1.27 | 0.75 (0.60 to 0.90) | 0.60 (0.50 to 0.70) |
| 1.00 | 0.60 (0.50 to 0.70) | 0.50 (0.40 to 0.60) |
| 0.80 | 0.45 (0.40 to 0.50) | 0.30 (0.25 to 0.35) |
| 0.75 | 0.40 (0.35 to 0.45) | 0.27 (0.22 to 0.32) |
| 0.65 | 0.35 (0.30 to 0.40) | 0.23 (0.18 to 0.28) |
| 0.50 | 0.30 (0.25 to 0.35) | 0.20 (0.15 to 0.25) |
| 0.40 | 0.25 (0.20 to 0.30) | 0.17 (0.12 to 0.22) |
| 0.35 | 0.22 (0.18 to 0.26) | 0.15 (0.11 to 0.19) |
| 0.30 | 0.18 (0.15 to 0.21) | 0.12 (0.09 to 0.15) |

Ball sizes vary from one manufacturer to the next, so take b and A1 from the drawing. The
presets leave the substrate thickness (and the PBGA cap and the flip-chip lid or die size) to
the template's defaults, recorded as assumptions.

A preset with balls left out, from a drawing:

<!-- example: BgaBareDie -->
```csharp
// A flip-chip BGA with its die exposed, from the preset: 18 x 18 balls at 1.0 pitch on a
// 19 x 19 substrate, with the die made 8 x 8.
Bga bga = Bga.FlipChip(18, 18, 19, lid: false) with { CapD = 8.0, CapE = 8.0 };
ComponentModel model = bga.Build();
```

## Full parameter set: VFBGA169

A 6 × 6 VFBGA at 0.4 pitch, from ST's B0LA drawing (above). Where the drawing gives only a
limit, the dimension is entered with its nominal and that limit.

<!-- example: Vfbga169 -->
```csharp
// A 169-ball VFBGA, 6 x 6 at 0.4 pitch, from its drawing. The drawing bounds A (at most
// 1.00) and A1 (at least 0.11) without nominals: the nominal stack is a 0.20 ball height
// under the drawing's 0.62 body. The substrate's thickness is not in its table.
var bga = new Bga
{
    Name = "VFBGA-169",
    Construction = BgaConstruction.Moulded,
    D = 6.00,
    E = 6.00,
    A = new Dim(0.82, Max: 1.00),
    A1 = new Dim(0.20, Min: 0.11),
    A2 = 0.62,
    BallDiameter = Dim.Range(0.22, 0.30, 0.26),
    Pitch = 0.40,
    Rows = 13,
    Columns = 13,
    D1 = 4.80,
    E1 = 4.80,
    SubstrateThickness = 0.21,
    Pin1 = Pin1Mark.Dot,
    Pin1Diameter = 0.50,
};
ComponentModel model = bga.Build();
```

A maximum-material build of this part takes A as 1.00 but keeps the body at 0.20 + 0.62. It
falls short of its envelope and the report says so: the drawing does not say what makes up the
extra height.

## Full parameter set: memory FBGA with omitted columns

![A 96-ball memory FBGA from six views](images/bga-tfbga96.png)

<!-- example: Tfbga96 -->
```csharp
// A x16 DDR3-style memory FBGA: 16 rows of 9 at 0.8 pitch, the middle three columns empty.
var bga = new Bga
{
    Name = "TFBGA-96",
    Construction = BgaConstruction.Moulded,
    D = Dim.Range(12.90, 13.10, 13.00),
    E = Dim.Range(7.40, 7.60, 7.50),
    A = Dim.Range(1.00, 1.20, 1.10),
    A1 = Dim.Range(0.27, 0.37, 0.32),
    A2 = 0.78,
    BallDiameter = Dim.Range(0.40, 0.50, 0.45),
    Pitch = 0.80,
    RowPitch = 0.80,
    Rows = 16,
    Columns = 9,
    D1 = 12.00,
    E1 = 6.40,
    Omit = ["A4:T6"],
    SubstrateThickness = 0.26,
    Pin1 = Pin1Mark.Dot,
    Pin1Diameter = 0.60,
};
ComponentModel model = bga.Build();
```

The 16 rows run A to T, skipping I, O, Q and S, so the block `A4:T6` is columns 4 to 6 of every
row.

## Full parameter set: overmoulded PBGA

![A 272-ball PBGA from six views](images/bga-pbga272.png)

<!-- example: Pbga272 -->
```csharp
// A 27 x 27 overmoulded PBGA at 1.27 pitch: four outer rings of a 20 x 20 grid and a 4 x 4
// thermal array in the middle, under a drafted cap that stops 1.5 short of the substrate.
var bga = new Bga
{
    Name = "PBGA-272",
    Kind = "PBGA",
    Construction = BgaConstruction.Moulded,
    D = Dim.Range(26.80, 27.20, 27.00),
    E = Dim.Range(26.80, 27.20, 27.00),
    A = Dim.Range(2.13, 2.53, 2.33),
    A1 = Dim.Range(0.50, 0.70, 0.60),
    A2 = 1.73,
    BallDiameter = Dim.Range(0.60, 0.90, 0.75),
    Pitch = 1.27,
    Rows = 20,
    Columns = 20,
    D1 = 24.13,
    E1 = 24.13,
    Rings = 4,
    Populate = ["J9:M12"],
    SubstrateThickness = 0.56,
    CapD = 24.00,
    CapE = 24.00,
    CapDraft = 10,
    CapCornerRadius = 1.00,
    CapTopRound = 0.20,
    CornerChamfer = 1.00,
    Pin1 = Pin1Mark.Dimple,
    Pin1Diameter = 1.00,
};
ComponentModel model = bga.Build();
```

`Rings = 4` keeps the outer four rings of the 20 × 20 grid (256 balls). `Populate` then puts
the 4 × 4 block from J9 to M12 back in the middle. `CapD` and `CapE` are the cap's size at its
foot. The 10° draft and the 0.20 round make its flat top smaller, and the A1 dimple sits on
that flat.

## Full parameter set: flip-chip BGA with a lid

![A 324-ball lidded FCBGA from six views](images/bga-fcbga324.png)

<!-- example: Fcbga324 -->
```csharp
// A 19 x 19 flip-chip BGA at 1.0 pitch under a 16 x 16 nickel-plated lid.
var bga = new Bga
{
    Name = "FCBGA-324",
    Construction = BgaConstruction.Lidded,
    D = Dim.Range(18.80, 19.20, 19.00),
    E = Dim.Range(18.80, 19.20, 19.00),
    A = Dim.Range(2.70, 3.10, 2.90),
    A1 = Dim.Range(0.40, 0.60, 0.50),
    A2 = 2.40,
    BallDiameter = Dim.Range(0.50, 0.70, 0.60),
    Pitch = 1.00,
    Rows = 18,
    Columns = 18,
    D1 = 17.00,
    E1 = 17.00,
    SubstrateThickness = 1.10,
    CapD = 16.00,
    CapE = 16.00,
    CapCornerRadius = 1.00,
    CapTopRound = 0.20,
    CornerChamfer = 1.00,
    Pin1 = Pin1Mark.Dot,
    Pin1Diameter = 1.00,
};
ComponentModel model = bga.Build();
```

## Full parameter set: staggered WLCSP

![A 13-ball staggered WLCSP from six views](images/bga-wlcsp13.png)

<!-- example: Wlcsp13 -->
```csharp
// A 2.1 x 2.1 wafer-level CSP with 13 bumps staggered on a 0.4 grid (0.8 along each row).
var bga = new Bga
{
    Name = "WLCSP-13",
    Construction = BgaConstruction.WaferLevel,
    D = Dim.Range(2.07, 2.13, 2.10),
    E = Dim.Range(2.07, 2.13, 2.10),
    A = Dim.Range(0.475, 0.575, 0.525),
    A1 = Dim.Range(0.15, 0.21, 0.18),
    A2 = 0.345,
    BallDiameter = Dim.Range(0.22, 0.28, 0.25),
    Pitch = 0.40,
    Rows = 5,
    Columns = 5,
    D1 = 1.60,
    E1 = 1.60,
    Staggered = true,
    CoatingThickness = 0.025,
    Pin1 = Pin1Mark.Dot,
    Pin1Diameter = 0.20,
};
ComponentModel model = bga.Build();
```

A staggered grid keeps A1, A3, A5, B2, B4, C1, …, the places whose row and column add up to an
even number. Give `Pitch` as the half pitch of the stagger: here balls are 0.8 apart along a row
and 0.4 between the staggered rows.

## Full parameter set: copper pillars

![A four-pillar wafer-level part from six views](images/bga-wcsp4-pillar.png)

<!-- example: PillarWlcsp -->
```csharp
// A four-terminal wafer-level part on copper pillars: 0.165 square, 0.085 high, 0.35 apart,
// under the bare die.
var bga = new Bga
{
    Name = "WCSP-4-PILLAR",
    Kind = "WCSP",
    Construction = BgaConstruction.WaferLevel,
    D = Dim.Range(0.68, 0.72, 0.70),
    E = Dim.Range(0.68, 0.72, 0.70),
    A = Dim.Range(0.36, 0.44, 0.40),
    A1 = Dim.Range(0.07, 0.10, 0.085),
    A2 = 0.315,
    TerminalShape = BgaTerminalShape.Pillar,
    BallDiameter = Dim.Range(0.155, 0.175, 0.165),
    PillarCornerRadius = 0.025,
    Pitch = 0.35,
    Rows = 2,
    Columns = 2,
    Pin1 = Pin1Mark.None,
};
ComponentModel model = bga.Build();
```

Pillars are checked as squares: two overlap when they are closer than b apart along both X and
Y, and a pillar must clear the A1 corner chamfer with its corner, not just its width.

### Solder caps

Copper pillars usually carry a solder cap that meets the board. `PillarCapHeight` puts a cap
under each pillar: a cylinder from the board up to `PillarCapHeight`, `PillarCapDiameter` across
(b by default), in the palette's `Tin`. The pillar then rises from the cap to A1. Each cap is a
body `cap {name}`, and it is the terminal's body, so the contact is the cap's underside. Caps
wider than the pillars are checked as circles so they do not meet.

<!-- example: CappedPillarWlcsp -->
```csharp
// A four-pillar wafer-level part whose 0.165 pillars stand on solder caps 0.03 high and
// 0.18 across, the caps on the board and the pillars rising from them to A1.
var bga = new Bga
{
    Construction = BgaConstruction.WaferLevel,
    D = 0.70, E = 0.70, A = 0.40, A1 = 0.085,
    TerminalShape = BgaTerminalShape.Pillar, BallDiameter = 0.165, PillarCornerRadius = 0.025,
    PillarCapHeight = 0.03, PillarCapDiameter = 0.18,
    Pitch = 0.35, Rows = 2, Columns = 2,
};
ComponentModel model = bga.Build();
```

## Window BGAs: an encapsulant strip underneath

In a window (board-on-chip) BGA, such as many DRAMs, the die is face down over a slot in the
substrate. Its bond wires run down through the slot and are covered by a strip of encapsulant
under the substrate, between the ball columns. `UndersideStripWidth` adds that strip. It runs
along Y, centred on `UndersideStripX`, and stands `UndersideStripHeight` proud of the
substrate's underside, which must be less than A1 so the strip stays off the board. It must
stay clear of every ball. Its ends are rounded slightly. The body is named `strip` and coloured
`Epoxy`.

![A window FBGA-96 with its underside strip, from six views](images/bga-window-strip.png)

<!-- example: WindowFbga96 -->
```csharp
// A x16 DRAM in a window (board-on-chip) FBGA: 16 rows of 9 at 0.8 pitch with the middle
// three columns empty, and a 1.8-wide encapsulant strip 0.155 proud under the substrate's slot.
Bga dram = new()
{
    Name = "FBGA-96",
    D = 13.0, E = 7.5, A = 1.2, A1 = 0.35, BallDiameter = 0.45,
    Pitch = 0.8, Rows = 16, Columns = 9, Omit = ["A4:T6"],
    UndersideStripWidth = 1.8, UndersideStripHeight = 0.155,
};
ComponentModel model = dram.Build();
```

## A lid with a stepped flange

Some flip-chip heat spreaders are a thin flange over most of the substrate, with a thicker
raised top in the middle. `LidFlangeThickness` gives such a lid its flange. The flange covers
the whole lid, `CapD` × `CapE` with `CapCornerRadius` corners. The top, `LidTopD` × `LidTopE`,
stands on it up to A1 + A2. The top's corners are concentric with the flange's, so they are
square when the flange is wider than the corner radius. `CapTopRound` rounds the top's upper
edge. The A1 mark goes on the raised top. A flanged lid is not drafted.

![A flip-chip BGA with a flanged lid, from six views](images/bga-flanged-lid.png)

<!-- example: FlangedLidFcbga -->
```csharp
// A 19 x 19 flip-chip BGA whose heat spreader has a stepped flange: 20 x 20 with 1.5
// corners, 0.5 thick, under a raised 15 x 15 top.
Bga fcbga = Bga.FlipChip(19, 19, 21) with
{
    CapD = 20.0, CapE = 20.0, CapCornerRadius = 1.5,
    LidFlangeThickness = 0.5, LidTopD = 15.0, LidTopE = 15.0,
};
ComponentModel model = fcbga.Build();
```

## Moving the A1 mark

The A1 mark sits near the A1 corner by default. Some makers place it elsewhere: ST puts the dot
of some WLCSPs on the left edge level with a row, and onsemi sets it further in from the corner.
`Pin1At` gives its centre, in the top view from the body's centre. The mark must stay as far in
from the top's edges as the corner mark does: half its diameter plus min(0.5, 0.08 × the top's
smaller side). With a `CornerChamfer`, it must also stay that far from the chamfer.

![A WLCSP-8 marked on its left edge](images/bga-side-mark.png)

<!-- example: SideMarkWlcsp -->
```csharp
// An eight-ball wafer-level part whose dot sits on the left edge, level with row C, rather
// than in the A1 corner.
var bga = new Bga
{
    Construction = BgaConstruction.WaferLevel,
    D = 1.55, E = 0.95, A = 0.50, A1 = 0.17, BallDiameter = 0.25,
    Pitch = 0.40, Rows = 4, Columns = 2,
    Pin1Diameter = 0.12,
    Pin1At = new Vec2(-0.33, -0.20),
};
ComponentModel model = bga.Build();
```

## A grid off the body's centre

Some drawings place the grid a little off the body's centre and dimension it from the edges. ST
gives F, from the body's edge to the first column's centre, and G, to row A's. Set
`FirstColumnOffset` and `FirstRowOffset` to them. The body stays centred on the origin and the
balls move. Each offset is optional: a grid centred along one axis needs only the other. Every
ball must still lie inside the body.

<!-- example: OffsetGridWlcsp -->
```csharp
// A 2.0 x 2.0 WLCSP whose 4 x 4 grid sits off the die's centre, placed as ST draws it:
// column 1 is 0.43 in from the left edge (F) and row A 0.37 down from the top (G).
Bga wlcsp = Bga.Wlcsp(4, 4, 0.40, 2.0, 2.0) with
{
    FirstColumnOffset = 0.43,
    FirstRowOffset = 0.37,
};
ComponentModel model = wlcsp.Build();
```

## Explicit balls

<!-- example: BgaExplicitBalls -->
```csharp
// A sensor with five balls where its designers put them, named by function.
var bga = new Bga
{
    D = 2.0, E = 2.5, A = 0.90, A1 = 0.20, BallDiameter = 0.30,
    Balls =
    [
        new BgaBall("VDD", -0.80, 0.60), new BgaBall("SDA", 0, 0.60), new BgaBall("SCL", 0.80, 0.60),
        new BgaBall("GND", -0.80, -0.60), new BgaBall("INT", 0.80, -0.60),
    ],
};
ComponentModel model = bga.Build();
```

## What the build rejects

- A solder cap on balls, a cap diameter without a height, a cap as high as A1, or caps that meet.
- No grid and no ball list, or a grid with no balls left after `Rings`, `Staggered`, `Populate`
  and `Omit`.
- A1 not less than b (the ball would not reach the body), or A1 + A2 over A.
- A pillar corner radius below 0 or over half the side, or given for balls.
- Balls that overlap, lie outside the body (a grid offset included), cut into the A1 corner
  chamfer, or share a name.
- Grid offsets given with explicit `Balls`.
- An `Omit` or `Populate` entry that is not a ball or a block of the grid, such as `"E1"` in a
  four-row grid or `"I3"`.
- D1 or E1 that does not match the grid's span.
- A cap, lid or die larger than the substrate, or a substrate leaving no room for it.
- A corner chamfer of half the body's smaller side or more, or an A1 mark that does not fit
  on the top.
- A substrate or cap given for a wafer-level package, or a backside coating for any other.
- An underside strip as high as A1, outside the body, into a ball, without a width, or under a
  wafer-level die.
- A flange on anything but a lid, as thick as the lid, under a top no smaller than the lid,
  with a draft, or a lid top size without the flange.
- A pitch with no typical ball, in the presets.

## Not yet inputtable

- All balls have the same diameter, and every terminal is a ball or every one a pillar.
- The cap, lid or die is centred on the substrate. A flanged lid's top is centred on its
  flange.
- A bare die sits directly on the substrate: the bumps and underfill under it are not modelled,
  and neither are the capacitors on some flip-chip substrates.
- Balls are uncollapsed spheres, as supplied, not the flattened shape they take once soldered.
