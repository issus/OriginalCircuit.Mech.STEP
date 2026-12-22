# Flat no-lead packages: `FlatNoLead`

Flat no-lead packages (QFN, DFN, SON; JEDEC MO-220 and MO-229). A sawn moulded block has its
lead frame's terminals flush in the underside round the edge, usually with an exposed pad in
the middle. With `NE = 0` the terminals are on the left and right only (DFN or SON). For
irregular parts, such as power MOSFETs and synchronous bucks, the terminals and the pads can be
placed one by one.

![A QFN-32 from six views](images/qfn32.png)

## Orientation and numbering

The symbols follow the JEDEC drawings. D (body length) and D2 run along Y, and E and E2 run
along X. `ND` terminals sit on each of the left and right sides, and `NE` on the top and
bottom. Pin 1 is at the top of the left side. Pins run down the left, along the bottom, up the
right and back along the top. The exposed pads are numbered on from the last, with function
`"pad"`.

| Body | Contents |
| --- | --- |
| `body` | The moulding, with the terminals and pads set into its underside |
| `pin1` … `pinN` | The terminals: `L` long, `LeadWidth` wide, A3 thick |
| `pad` | The exposed pad; with more than one, `pad1`, `pad2`, … |
| `top pad` | Exposed metal on the top, if any; with more than one, `top pad 1`, `top pad 2`, … |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Kind` | | The family name: `"QFN"`, `"DFN"`, `"SON"`, `"VQFN"`, … | `"QFN"` |
| `ND` | | Terminals on each of the left and right sides | Required unless `Terminals` is given |
| `NE` | | Terminals on each of the top and bottom sides; 0 for a DFN | 0 |
| `Terminals` | | Every terminal placed explicitly, in pin order (see below); in place of `ND`, `NE`, `Pitch`, `LeadWidth` and `L` | None |
| `D` | D | Body length (Y) | Required |
| `E` | E | Body width (X) | Required |
| `A` | A | Height | Required |
| `A1` | A1 | How far the terminals stand proud of the moulding's underside | 0.02 |
| `A3` | A3 | Lead frame thickness | min(0.20, 0.4 A) |
| `Pitch` | e | Terminal pitch | Required with `ND` |
| `LeadWidth` | b | Terminal width | Required with `ND` |
| `L` | L | Terminal length, in from its outer end | Required with `ND` |
| `D2` | D2 | Exposed pad length (Y), given together with `E2` | No pad |
| `E2` | E2 | Exposed pad width (X) | No pad |
| `PadChamfer` | | Chamfer on the pad's pin-1 corner | 0 (square) |
| `Pads` | | Exposed pads placed explicitly (see below); in place of `D2`, `E2` and `PadChamfer` | None |
| `PullBack` | | How far the terminals stop short of the body's edge | 0 (flush with the sides) |
| `RoundedTerminals` | | Whether the terminals' inner ends are half round (not with `Terminals`) | `false` |
| `CornerChamfer` | | A 45° chamfer on the inner corner of each row's end terminals that faces the package corner (not with `Terminals` or `RoundedTerminals`) | None |
| `WettableFlankDepth` | | How far in from the body's edge each terminal's wettable-flank step reaches | No step |
| `WettableFlankHeight` | | How high the step reaches, up from the terminal's underside | A3 / 2 |
| `Pin1` | | `Pin1Mark.None`, `Dimple`, `Dot`, `Square` or `Band` | `Dot` |
| `Pin1Diameter` | | Diameter of the pin-1 mark | min(0.5, 0.15 × min(E, D)) |
| `Pin1At` | | The centre of a dot, dimple or square pin-1 mark on the top (the lid's, if lidded), from the body's centre (top view). It must keep as far in from the top's flat edges as the corner mark does, and clear of top pads. | In the corner over pin 1 |
| `Pin1BandWidth` | | With `Pin1Mark.Band`: the band's width across the end it marks | 0.15 × the body's length that way (E for a left or right end, D for a top or bottom end) |
| `Pin1BandOffset` | | With `Pin1Mark.Band`: the gap from pin 1's end of the body to the band's near edge (0 for right at the end) | min(0.1, 0.05 × the body's length that way) |
| `TerminalRise` | | How far each terminal's metal climbs its outer end face from the underside, as plating up a laminate's end | None |
| `TerminalRiseThickness` | | The thickness of that plating, set flush into the end face | 0.03 |
| `TerminalRiseWidth` | | The width of the rise's strip across the terminal, centred on it | The terminal's width |
| `TopPads` | | Exposed metal on the top, each a `TopPad(X, Y, Width, Length) { CornerRadius }` (see below) | None |
| `TopPadThickness` | | How deep the top pads are set into the moulding | min(0.1, A/4) |
| `TopPadProtrusion` | | How far the top pads stand above the top; the envelope grows by it | 0: flush |
| `BaseHeight` | | A stepped body: the full-size base block's top above the seating plane (with `LidD` and `LidE`) | None: one block to A |
| `LidD` | | The lid's top length (Y); taken in to fit if its foot would overhang the base by up to 0.01 a side | Required with `BaseHeight` |
| `LidE` | | The lid's top width (X); taken in to fit as `LidD` is | Required with `BaseHeight` |
| `LidDraft` | | The lid's side draft, in degrees | 10 |
| `TopRound` | | A radius rounding the moulding's top perimeter; on a stepped body, the base's | None: square edges |
| `LidRound` | | A stepped body: a radius rounding the lid's top perimeter | None: square edges |
| `LidChamfer` | | A stepped body: a 45° chamfer on the lid's corners in plan, this far along each side at its foot | With `BodyChamfer`, the base's chamfer offset in by the lid's inset; else none |
| `BodyChamfer` | | A 45° chamfer, this far along each side, on each of the body's four corners in plan (punched packages) | None: square corners |
| `Name` | | The part name | `{Kind}-{pins}`, with `-EP` if there is a pad |

## Presets

| Call | Gives |
| --- | --- |
| `FlatNoLead.Qfn(pins, body, pitch, pad)` | MO-220, 0.90 thick, square: L 0.40, a pad `pad` square (default body − 2L − 0.60) with a 0.30 pin-1 chamfer |
| `FlatNoLead.Dfn(pins, d, e, pitch)` | MO-229, 0.75 thick: L 0.40, a pad E − 2L − 0.60 wide and D − 0.60 long |

Standard pitches are 0.40, 0.50, 0.65, 0.80 and 0.95. The presets choose the terminal width to
suit the pitch.

## Pads placed one by one

`Pads` lists the exposed pads, numbered after the terminals in list order. Each
`FlatNoLeadPad(X, Y, Width, Length)` is a rectangle centred at (X, Y) from the body's centre,
`Width` along X and `Length` along Y, as seen from above. A drawing's bottom view is mirrored
left to right. Each pad can have:

- `Corners`: shaped corners, each a `LandCorner(corner, shape, size)`. The corner is a
  `PackageCorner` (`TopLeft` is −X, +Y). The shape is `LandCornerShape.Chamfer` (bevelled `size`
  along each side), `Round` (radius `size`) or `Notch` (a quarter circle of radius `size`,
  centred on the corner, cut out). A chamfer whose legs differ takes `SizeY` for its leg along
  Y, `size` then being its leg along X: `new LandCorner(PackageCorner.BottomRight,
  LandCornerShape.Chamfer, 0.14) { SizeY = 0.08 }`.
- `Rotation`: degrees anticlockwise about the pad's centre, seen from above. 45 turns a square
  pad into a diamond. `Width`, `Length` and `Corners` describe the pad before it is turned.
- `Joins`: the terminals, by number, that are one piece of lead frame with the pad, such as a
  drain paddle that runs out as leads. The pad must reach each of them. Where it is drawn over
  them, it is cut back to them. The pad and each terminal stay separate bodies, so each terminal
  keeps its own contact.
- `Tabs`: rectangles that are one piece with the pad, such as the tie-bar tabs of many buck
  regulator QFNs. Each `FlatNoLeadTab(X, Y, Width, Length)` is placed from the body's centre, as
  the pad is, and is not turned with it. Each must meet the pad or an earlier tab. Together they
  make one pad body with one contact. A tab may run out to the body's edge, less any `PullBack`:
  a side within 0.001 of that edge is put exactly on it.

Every pad must lie inside the body and clear every terminal it does not join, and every other
pad. The clearance is checked between the outlines themselves, so a turned pad may come closer
to a bevelled terminal than its bounding box would allow.

![A DFN-14 whose pad has tie-bar tabs to the top and bottom edges, from six views](images/dfn14-tabbed-pad.png)

<!-- example: TabbedPadDfn -->
```csharp
// A 3.5 x 3.5 DFN-14 whose 2.05 pad has a tie-bar tab out to the top and bottom edges:
// solid and 0.75 wide to 1.35 from the centre, then two 0.20 prongs to the edge with a
// 0.35 notch between them.
var dfn = new FlatNoLead
{
    Kind = "DFN", D = 3.50, E = 3.50, A = 0.75,
    ND = 7, Pitch = 0.50, LeadWidth = 0.25, L = 0.40,
    Pads =
    [
        new FlatNoLeadPad(0, 0, 2.05, 2.05)
        {
            Tabs =
            [
                new FlatNoLeadTab(0, 1.1875, 0.75, 0.325),
                new FlatNoLeadTab(-0.275, 1.55, 0.20, 0.40),
                new FlatNoLeadTab(0.275, 1.55, 0.20, 0.40),
                new FlatNoLeadTab(0, -1.1875, 0.75, 0.325),
                new FlatNoLeadTab(-0.275, -1.55, 0.20, 0.40),
                new FlatNoLeadTab(0.275, -1.55, 0.20, 0.40),
            ],
        },
    ],
};
ComponentModel model = dfn.Build();
```

## Terminals placed one by one

`Terminals` lists every terminal, in pin order, for parts whose terminals differ in size or
pitch. Each `FlatNoLeadTerminal(Exit, X, Y, Width, Length)` is a rectangle centred at (X, Y),
`Width` along X and `Length` along Y, as seen from above. `Exit` is the side it runs out to: its
end there must be at the body's edge, less `PullBack`. Within 0.001, it is put exactly on the
edge. A terminal can have shaped `Corners`, as a pad can. Terminals must not overlap or touch.

`RoundedEnd = true` makes a terminal's inner end, opposite its exit, half round across its
width, as `RoundedTerminals` makes every terminal of a regular part. It is set terminal by
terminal, so a part can round some and not others, as ST's UDFN-6 leaves pin 1 square. It
needs the terminal longer than half its width, and no `Corners`.

![A UDFN-6 with pin 1 square and the rest rounded, from six views](images/udfn6-rounded-ends.png)

<!-- example: RoundedEndUdfn6 -->
```csharp
// A 2 × 2 UDFN-6 whose terminals 2 to 6 have rounded inner ends and pin 1, square, marks
// the pin-1 end, as on ST's drawings.
FlatNoLeadTerminal Left(double y) => new(PackageSide.Left, -0.8, y, 0.4, 0.3);
FlatNoLeadTerminal Right(double y) => new(PackageSide.Right, 0.8, y, 0.4, 0.3) { RoundedEnd = true };
var udfn = new FlatNoLead
{
    Kind = "UDFN",
    D = 2.0, E = 2.0, A = 0.55, A3 = 0.15,
    Terminals =
    [
        Left(0.65),
        Left(0) with { RoundedEnd = true },
        Left(-0.65) with { RoundedEnd = true },
        Right(-0.65), Right(0), Right(0.65),
    ],
    D2 = 1.4, E2 = 0.8,
};
ComponentModel model = udfn.Build();
```

An empty list, `Terminals = []`, means no edge terminals at all, as on EPC's GaN PQFNs, whose
pins are bars across the body necked down to its edges. Give each bar as a pad in `Pads`, with
its necks as `Tabs` out to the edges. The pads are then the only pins, numbered 1, 2, … in
`Pads` order, each with function `"pad"`. The default name is `Kind` and the number of pads,
such as `PQFN-3`, and the pin-1 dot still goes at the top-left corner. A pin-1 band goes at the
end nearest pad 1 (see [A band over pin 1](#a-band-over-pin-1)).

## Wettable flanks and corner chamfers

`WettableFlankDepth` step-cuts each terminal's outer end from underneath, as JEDEC and AEC-Q100
wettable-flank QFNs are drawn. The step is `WettableFlankDepth` in from the body's edge and
`WettableFlankHeight` up from the terminal's underside. Above the step, the terminal still
reaches the edge, so its flank there stands back over an open step that the solder fillet can
climb. The seating face, and so the terminal's contact, stops the step's depth short of the
edge. The step applies to uniform rows and to terminals placed one by one. The exposed pads are
left alone, and the terminals must be flush with the sides (no `PullBack`).

`CornerChamfer` bevels the first and last terminal of each uniform row at 45°. The chamfer is
on the inner-end corner that faces the package's corner, where that terminal comes closest to
the end terminal of the next row round. A row of one terminal has both inner corners
chamfered. Terminals placed one by one take their own `Corners` instead.

![A wettable-flank QFN-56's step-cut terminals at pin 1's corner, from below](images/qfn-wettable-flank.png)
![The same corner from straight below, its end terminals chamfered toward the corner](images/qfn-corner-chamfer.png)

<!-- example: WettableFlankQfn -->
```csharp
// An 8 x 8 QFN-56 with wettable flanks: each terminal's outer end step-cut 0.10 in and
// 0.10 up, and each row's end terminals chamfered 0.17 at the inner corner.
FlatNoLead qfn = FlatNoLead.Qfn(56, 8, 0.50) with
{
    WettableFlankDepth = 0.10,
    WettableFlankHeight = 0.10,
    CornerChamfer = 0.17,
};
ComponentModel model = qfn.Build();
```

## Exposed metal on the top

Top-cooled parts, such as onsemi's Dual Cool DFNs, show their drain clip on the top. `TopPads`
sets each `TopPad(X, Y, Width, Length)` into the moulding's top: a rectangle `Width` along X and
`Length` along Y, centred from the body's centre seen from above, its corners rounded by
`CornerRadius`. It sits `TopPadThickness` deep, flush with the top or standing
`TopPadProtrusion` proud, in the terminals' finish. Top pads are bodies `top pad` (or `top pad 1`,
`top pad 2`, …), not terminals. Each must lie on the top and clear of the others.

![A top-cooled DFN with its drain clip exposed on the top](images/top-cooled-dfn.png)

<!-- example: TopCooledDfn -->
```csharp
// A top-cooled 8-lead 6 x 5 DFN (onsemi Dual Cool style): a 3.8 x 4.2 drain clip exposed on the
// top, flush with the moulding, its corners rounded 0.2.
FlatNoLead dfn = FlatNoLead.Dfn(8, 5.0, 6.0, 0.95) with
{
    TopPads = [new TopPad(0, 0.2, 3.8, 4.2) { CornerRadius = 0.2 }],
    Pin1 = Pin1Mark.None,
};
ComponentModel model = dfn.Build();
```

## Rounded edges

`TopRound` rounds the moulding's top perimeter, as on many moulded LFCSPs. The pin-1 mark, a
band and top pads stay on the flat inside the round. Left unset, the edges are square.

![An 8-lead 3 × 2 LFCSP with its top perimeter rounded](images/rounded-dfn.png)

<!-- example: RoundedDfn -->
```csharp
// An 8-lead 3 × 2 LFCSP (as ADI's ADL5350), its moulding's top perimeter rounded 0.1.
FlatNoLead dfn = FlatNoLead.Dfn(8, 3.0, 2.0, 0.5) with { A = 0.85, TopRound = 0.1 };
ComponentModel model = dfn.Build();
```

## Chamfered body corners

Punched packages, such as TI's RTK VQFN, are cut out with their corners chamfered in plan, not
sawn square. `BodyChamfer` cuts a 45° chamfer, this far along each side, off each of the body's
four corners, from the standoff to the top. The terminals, pads, top pads and a stepped body's
lid must stay inside it. The corner pin-1 mark moves in along the diagonal to keep the same
margin from the chamfer as from the sides; a placed mark must keep that margin. A band, which
runs across the whole top, cannot be used with it.

![A punched VQFN-20 with chamfered corners, from six views](images/vqfn20-body-chamfer.png)

<!-- example: PunchedVqfn20 -->
```csharp
// A punched VQFN-20, 4 × 4 at 0.5 pitch, its body's corners chamfered 0.3 in plan, as TI
// draws its RTK package.
FlatNoLead qfn = FlatNoLead.Qfn(20, 4.0, 0.5) with { Kind = "VQFN", BodyChamfer = 0.3 };
ComponentModel model = qfn.Build();
```

## A stepped body

Some packages, such as MACOM's AQFN, have a stepped body: a base of the full D × E up to
`BaseHeight`, with a smaller moulded lid on it up to A. The lid is `LidE` × `LidD` at its top,
centred, and its sides are drafted out by `LidDraft` down to the base, where its foot must lie
within the base's edges. The lead frame is set into the base's underside as usual, and a
terminal rise climbs the base's end faces, below its top. The pin-1 mark, a band and top pads
go on the lid's top. Both blocks are the one `body`. `TopRound` rounds the base's top perimeter,
and the lid's foot must stand on the flat inside it; `LidRound` rounds the lid's.

A lid drawn at its typical size can overhang the base by a hair once its draft is added. Up to
0.01 a side, the lid's top is taken in so its foot meets the base's edges, and the report
records the fitted `lid D (fitted)` and `lid E (fitted)`; further over is rejected.

The base may be as low as the lead frame's top, `BaseHeight` = A3, when the drawing's lid
stands straight on the frame's moulding. The terminals' tops then show round the lid, flush with
the base's top, and the base takes no `TopRound`.

![A stepped 3 × 3 QFN-12: a base under a drafted lid](images/lidded-qfn.png)

<!-- example: LiddedQfn -->
```csharp
// A stepped 3 × 3 QFN-12 (as MACOM's AQFN-12): a base 0.52 thick, the full 3.00 square,
// under a drafted lid 2.70 square at its top, 1.10 overall.
FlatNoLead qfn = FlatNoLead.Qfn(12, 3.0, 0.5, pad: 1.5) with
{
    A = 1.10, BaseHeight = 0.52, LidD = 2.70, LidE = 2.70,
};
ComponentModel model = qfn.Build();
```

On a punched body with `BodyChamfer`, the lid's corners are chamfered too, by `LidChamfer`
measured along its sides at its foot. By default this is the base's chamfer offset in by the
lid's inset from the base's sides, so the lid's foot keeps the same margin round the corner as
along the sides. The draft shortens the chamfer toward the top. A `LidChamfer` can also be given
on a square base.

![A punched 3 × 3 QFN-12 under a lid whose corners are chamfered to clear the base's](images/lidded-qfn-chamfered.png)

<!-- example: ChamferedLidQfn -->
```csharp
// A punched 3 × 3 QFN-12 with its corners chamfered 0.3, under a drafted lid 2.70 square
// at its top: the lid's corners are chamfered to keep clear of the base's.
FlatNoLead qfn = FlatNoLead.Qfn(12, 3.0, 0.5, pad: 1.5) with
{
    A = 1.10, BaseHeight = 0.52, LidD = 2.70, LidE = 2.70, LidDraft = 10, BodyChamfer = 0.3,
};
ComponentModel model = qfn.Build();
```

## A band over pin 1

Two-terminal diodes made as DFNs, such as DSN2 parts, are often laser-marked with a band
instead of a dot. `Pin1 = Pin1Mark.Band` marks the top with a band across the whole top, at the
end that pin 1's terminal leaves by. With terminals in rows, that is the left end; with
`Terminals` placed one by one, it is whichever side terminal 1 exits. With no edge terminals,
it is the end nearest pad 1: the end of whichever axis pad 1's centre lies farther along,
measured as a fraction of the top's half-size that way. For a centred pad it is the −X end. The band is
`Pin1BandWidth` wide and sits `Pin1BandOffset` in from the end: by default min(0.1, 0.05 × the
body's length that way), or 0 for a band right at the end. It is printed in the palette's
`Marking` colour, like the dot. The band body face is named
`pin-1 band`.

<!-- example: BandedDfn -->
```csharp
// A 1.0 x 0.6 two-terminal DFN diode, cathode (pin 1) on the left, marked with a band.
var diode = new FlatNoLead
{
    Kind = "DFN",
    E = 1.0,
    D = 0.6,
    A = 0.4,
    ND = 1,
    Pitch = 0.5,
    LeadWidth = 0.4,
    L = 0.3,
    Pin1 = Pin1Mark.Band,
    Pin1BandWidth = 0.15,
};
ComponentModel model = diode.Build();
```

## Terminals that climb the end faces

Some two-terminal chip diodes in DFN outlines, such as Comchip's CDBU0240, are a laminate with
plated terminals. Each terminal runs under the body and then up its end face. `TerminalRise`
carries each terminal's metal up the outer face it exits by, from the underside to that height.
The plating is `TerminalRiseThickness` thick, set flush into the face, over the terminal's
width. Give A3 as the plating's thickness under the body, since A3 sets the terminal's
thickness there. The rise is part of the terminal, but its seating contact is still its
underside. It works for terminals in rows and for terminals placed one by one.

`TerminalRiseWidth` narrows the rise to a strip centred on the terminal. With a `PullBack`, as
on Nexperia's DFN1608D-2 with its side pads, the terminal stops short of the end and a strip of
lead frame, A3 thick and flush with the underside, joins it to the end across the pull-back.
The plating climbs the end face from there, as wide as the strip. The strip is bare metal on the
underside, so it adds its pull-back × width to the terminal's seating contact.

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

## Full parameter set: off-centre pads

![A PQFN 2 x 2 power MOSFET with an off-centre drain pad and a source strip, from six views](images/dfn-power-pads.png)

<!-- example: PowerDfnPads -->
```csharp
// A 2 x 2 power MOSFET (PQFN 2x2) from its drawing: six terminals, an off-centre drain pad
// with a pin-1 chamfer, and a source strip between pins 3 and 4. The pads are entered as
// seen from above and numbered after the terminals: 7 the drain, 8 the source strip.
var dfn = new FlatNoLead
{
    Name = "PQFN-6-2X2",
    Kind = "PQFN",
    ND = 3,
    NE = 0,
    D = Dim.Range(1.90, 2.10, 2.00),
    E = Dim.Range(1.90, 2.10, 2.00),
    A = Dim.Range(0.80, 1.00, 0.90),
    A1 = Dim.Range(0.00, 0.05, 0.02),
    A3 = 0.203,
    Pitch = 0.65,
    LeadWidth = Dim.Range(0.25, 0.35, 0.30),
    L = Dim.Range(0.20, 0.30, 0.25),
    Pads =
    [
        new FlatNoLeadPad(0, 0.28, 1.20, 1.00)
        {
            Corners = [new LandCorner(PackageCorner.TopLeft, LandCornerShape.Chamfer, 0.15)],
        },
        new FlatNoLeadPad(0, -0.735, 0.785, 0.23),
    ],
    PullBack = 0,
    RoundedTerminals = false,
    Pin1 = Pin1Mark.Dot,
    Pin1Diameter = 0.30,
};
ComponentModel model = dfn.Build();
```

## Full parameter set: a pad joined to terminals

![A U-DFN2020-6 Type E with a drain band joined to four terminals, from six views](images/dfn-joined-pad.png)

<!-- example: JoinedPadDfn -->
```csharp
// A 2 x 2 MOSFET (U-DFN2020-6 Type E) from its drawing: a drain band one piece with
// terminals 1, 2, 5 and 6, notched between them at each end, and a source strip beside the
// gate (3) and source (4) terminals. Terminals 1, 2, 5 and 6 are shorter than 3 and 4, so
// every terminal is placed.
var dfn = new FlatNoLead
{
    Name = "U-DFN2020-6-E",
    Kind = "DFN",
    D = Dim.Range(1.95, 2.05, 2.00),
    E = Dim.Range(1.95, 2.05, 2.00),
    A = Dim.Range(0.57, 0.63, 0.60),
    A1 = Dim.Range(0.00, 0.05, 0.03),
    A3 = 0.15,
    Terminals =
    [
        new FlatNoLeadTerminal(PackageSide.Left, -0.875, 0.65, 0.25, 0.30),   // 1, drain
        new FlatNoLeadTerminal(PackageSide.Left, -0.875, 0, 0.25, 0.30),      // 2, drain
        new FlatNoLeadTerminal(PackageSide.Left, -0.85, -0.65, 0.30, 0.30),   // 3, gate
        new FlatNoLeadTerminal(PackageSide.Right, 0.85, -0.65, 0.30, 0.30),   // 4, source
        new FlatNoLeadTerminal(PackageSide.Right, 0.875, 0, 0.25, 0.30),      // 5, drain
        new FlatNoLeadTerminal(PackageSide.Right, 0.875, 0.65, 0.25, 0.30),   // 6, drain
    ],
    Pads =
    [
        new FlatNoLeadPad(0, 0.325, 1.50, 0.95) { Joins = [1, 2, 5, 6] },   // 7, the drain band
        new FlatNoLeadPad(0.04, -0.65, 0.87, 0.235),                        // 8, the source strip
    ],
    PullBack = 0,
    Pin1 = Pin1Mark.Dot,
    Pin1Diameter = 0.25,
};
ComponentModel model = dfn.Build();
```

## Full parameter set: terminals placed one by one

![A V-DFN3020-13 buck regulator with mixed terminals, from six views](images/dfn-placed-terminals.png)

<!-- example: PlacedTerminalsDfn -->
```csharp
// A 2 x 3 synchronous buck (V-DFN3020-13) from its drawing, seen from above: a large VIN
// terminal (1, notched R0.15 at its inner top corner) and a GND terminal (8) at the top of
// each side, three small terminals below each, and the switch-node strip (9) running out to
// the top end between them.
var dfn = new FlatNoLead
{
    Name = "V-DFN3020-13",
    Kind = "DFN",
    D = 3.00,
    E = 2.00,
    A = Dim.Range(0.80, 0.90, 0.85),
    A1 = Dim.Range(0.00, 0.05, 0.02),
    A3 = 0.203,
    Terminals =
    [
        new FlatNoLeadTerminal(PackageSide.Left, -0.70, 0.6625, 0.60, 1.375)
        {
            Corners = [new LandCorner(PackageCorner.TopRight, LandCornerShape.Notch, 0.15)],
        },
        new FlatNoLeadTerminal(PackageSide.Left, -0.80, -0.375, 0.40, 0.20),
        new FlatNoLeadTerminal(PackageSide.Left, -0.80, -0.825, 0.40, 0.20),
        new FlatNoLeadTerminal(PackageSide.Left, -0.80, -1.275, 0.40, 0.20),
        new FlatNoLeadTerminal(PackageSide.Right, 0.80, -1.275, 0.40, 0.20),
        new FlatNoLeadTerminal(PackageSide.Right, 0.80, -0.825, 0.40, 0.20),
        new FlatNoLeadTerminal(PackageSide.Right, 0.80, -0.375, 0.40, 0.20),
        new FlatNoLeadTerminal(PackageSide.Right, 0.70, 0.6625, 0.60, 1.375),
        new FlatNoLeadTerminal(PackageSide.Top, 0, 0.7375, 0.20, 1.525),
    ],
    PullBack = 0,
    Pin1 = Pin1Mark.Dot,
    Pin1Diameter = 0.23,
};
ComponentModel model = dfn.Build();
```

## Full parameter set: a turned pad

![A 1 × 1 X2SON-4 with a diamond thermal pad, from six views](images/son-turned-pad.png)

<!-- example: TurnedPadSon -->
```csharp
// A 1 x 1 four-terminal X2SON whose thermal pad is a 0.48 square turned 45 degrees. Each
// terminal is bevelled on the corner that faces the pad.
var son = new FlatNoLead
{
    Name = "X2SON-4",
    Kind = "X2SON",
    D = Dim.Range(0.95, 1.05, 1.00),
    E = Dim.Range(0.95, 1.05, 1.00),
    A = Dim.Range(0.32, 0.40, 0.36),
    A1 = Dim.Range(0.00, 0.05, 0.02),
    A3 = 0.10,
    Terminals =
    [
        new FlatNoLeadTerminal(PackageSide.Left, -0.365, 0.325, 0.27, 0.25)
        {
            Corners = [new LandCorner(PackageCorner.BottomRight, LandCornerShape.Chamfer, 0.20)],
        },
        new FlatNoLeadTerminal(PackageSide.Left, -0.365, -0.325, 0.27, 0.25)
        {
            Corners = [new LandCorner(PackageCorner.TopRight, LandCornerShape.Chamfer, 0.20)],
        },
        new FlatNoLeadTerminal(PackageSide.Right, 0.365, -0.325, 0.27, 0.25)
        {
            Corners = [new LandCorner(PackageCorner.TopLeft, LandCornerShape.Chamfer, 0.20)],
        },
        new FlatNoLeadTerminal(PackageSide.Right, 0.365, 0.325, 0.27, 0.25)
        {
            Corners = [new LandCorner(PackageCorner.BottomLeft, LandCornerShape.Chamfer, 0.20)],
        },
    ],
    Pads = [new FlatNoLeadPad(0, 0, 0.48, 0.48) { Rotation = 45 }],
    PullBack = 0,
    Pin1 = Pin1Mark.Dot,
    Pin1Diameter = 0.12,
};
ComponentModel model = son.Build();
```

## What the build rejects

- A `Pin1At` nearer the top's edges than the corner mark, over a top pad, or with a band or no mark.
- No edge terminals (`Terminals = []`) and no exposed pads, or with a terminal rise or wettable
  flanks, which go by the terminals.
- A pin-1 band that reaches past the middle of the top, has no width, has a negative offset, or
  lies under a top pad, or a `Pin1BandWidth` or `Pin1BandOffset` without `Pin1Mark.Band`.
- A terminal rise no higher than A3 or as high as A, with wettable flanks, with its plating as
  thick as a terminal is long, or with a strip no wider than 0 or wider than the terminal. A
  `TerminalRiseThickness` or `TerminalRiseWidth` with no `TerminalRise`.
- A top pad off the top, overlapping another, with no size or a corner radius of half its
  smaller side, set in half the moulding's thickness or more, or a top pad thickness or
  protrusion with no top pads.
- `ND` below 1 or `NE` below 0, or `ND` or `NE` given with `Terminals`.
- A3 not thicker than A1, or as thick as A.
- Terminals that do not fit round the body at the pitch, or reach past its centre.
- On a QFN, corner terminals that cross: a side row and an end row clash only if each runs
  past the other's inner ends, so an oblong part whose end rows stop short of its side rows
  (a 3 × 2 WQFN-16, say) builds.
- An exposed pad that does not clear the terminals' inner ends, or a pad chamfer of half the
  pad or more.
- Listed terminals outside the body, short of their exit edge, or overlapping or touching; a
  `RoundedEnd` with `Corners`, or on a terminal no longer than half its width.
- Listed pads outside the body (turned, by their turned outline), overlapping or touching a terminal they do not join or another
  pad, not reaching a terminal they join, or split in two by it. Joins to a terminal that does
  not exist, or to one already joined to another pad. Pads given with `D2` and `E2`.
- A pad tab with no size, past the body's edge (less any pull-back), or not meeting the pad or
  an earlier tab. The tabs are part of the pad, so the pad's clearance checks include them.
- A corner shaped twice, or a chamfer or notch as large as the shorter side, or a round as
  large as half of it. A chamfer with a `SizeY` whose legs are not under the width (X) and the
  length (Y), or a `SizeY` on a round or a notch. A `CornerChamfer` as large as the terminal's width or length, or given
  with `Terminals` or `RoundedTerminals`.
- A wettable flank with pulled-back terminals, a step height that is not under A3, a step as
  deep as a terminal is long, or a step height given without its depth.
- A stepped body without both lid sizes, a base below the lead frame's top or not below A, a lid
  whose foot runs past the base's edges, or a draft of 45° or more. A terminal rise reaching the
  base's top, or its top round.
- A top round of half the body or more, reaching down into the lead frame, or leaving a lid's
  foot on the round. A lid round without a lid, or of half the lid's top or its height or more.

- A body chamfer of half the body's smaller side or more, or reaching a terminal, a pad, a top
  pad or a lid's foot (a `LidChamfer` too small to clear it); a pin-1 band on a chamfered body
  or lid, or a placed mark nearer the chamfer than the sides.
- A lid chamfer without a lid, of half the lid's foot or more, or worn away by the draft before
  the lid's top.

## Not yet inputtable

- Wettable flanks are step-cut only; no dimpled (half-etched pocket) flanks.
- Terminals and pads are rectangles with shaped corners (pads may be turned and carry rectangular tabs); no other outlines.
- Leads that stand out of the moulding's sides (PowerPAK, LFPAK).
