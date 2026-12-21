# Core-and-wire RF transformers: `RfTransformer`

Wound RF transformers, baluns and power splitters such as Mini-Circuits TC, TCM and TCP,
MACOM MABA, MAPD and ETC: a small ferrite core glued to a base, magnet wire wound through the
core and run down to the terminals at the base's edges. The core is a two-hole (binocular) core
lying on its side or a ring standing on its edge, and the terminals are folded strips,
castellated half-holes or gull-wing leads.

The template is for the body's look and, more importantly, its outline: the part fills the
drawing's maximum D × E × A exactly, so clearance checks see the full height. The core, glue and
wire are cosmetic.

![A Mini-Circuits TC1-1-13MG2+ from six views](images/rf-transformer.png)

## Orientation and terminals

The base is centred on the origin, with Z = 0 on the board. The terminals stand in two rows, on
the left (−X) and right (+X) sides, `Pitch` apart along Y, as on a dual-row package: places are
numbered from 1 at the top of the left side, down the left and up the right. With `Clockwise`
they run the other way: 1 at the bottom of the left side, up the left and down the right.

Most of these datasheets draw the rows at the top and bottom, with pin 1 at the top left and
the pins numbered clockwise. Enter such a drawing with `Clockwise = true`: E is then the
drawing's height across the rows, and D its width along them. `Rotation = -90` turns the part to
match the drawing.

`Omit` leaves places empty, numbered as if every place were filled; the terminals that remain
are numbered 1, 2, 3, … in order, or keep their places' numbers with `NumberByPlace`. `Unwired`
names terminals that are there but have no wire to them, such as a "not used" pin.

`TerminalStyle` sets how the terminals are made:

- **`Wrapped`** (the default): a strip `TerminalThickness` (c) thick and b wide, folded round the
  base's edge. It lies `TopLength` along the top, runs down the edge and `TerminalLength` (L) back
  under the base, which rests on it. E is over the strips, so the base is E1 = E − 2c wide.
- **`Castellated`**: a laminate base the full width E, with a plated half-hole
  `CastellationDiameter` across in its edge at each place, and a land round it on the top
  (`TopLength` long) and on the underside (L long), each c thick. The base rests on the
  underside lands.
- **`GullWing`**: a moulded base E1 wide, `StandOff` (A1) off the board. Each lead shows as a
  land `TopLength` long on the base's top, runs down inside the base, leaves its side at
  `LeadExitHeight`, bends down to the board and runs out to its tip at E / 2, its foot L long.

Each terminal's contact is its flat underside: the strip's bottom leg, the underside land less
its half-hole, or the gull-wing's foot. The envelope is E × D × A, centred.

| Body | Contents |
| --- | --- |
| `base` | The plastic, laminate or moulded base |
| `glue` | The bead of glue under the core (unless `GlueThickness` is 0) |
| `core` | The ferrite core |
| `top hat` | The pick-and-place cap on the core, when `TopHatThickness` is given |
| `turn 1` … `turn n` | The turns of wire on the core |
| `wire 1`, `wire 2`, … | The wire from the core to each wired terminal, named by the terminal |
| `solder 1`, `solder 2`, … | The solder joint at the end of each wire |
| `pin1`, `pin2`, … | The terminals |

## The core and its wire

The core stands on a bead of glue on the base, and is made as tall as A allows: up to A, less
a top hat, less a wire's width over a ring's turns. Seen down its holes its outline is a
rectangle `CoreWidth` wide with its long edges rounded to `CoreRound`. It is `CoreLength` long
along its holes, which by default run across the rows (`CoreAxis = AcrossRows`) so that each
mouth faces a row; `AlongRows` turns them to face the rows' ends.

- A **`Binocular`** core has two round holes `HoleDiameter` across, `HoleSpacing` apart, at
  mid-height. Its turns lie level, each through a hole and round the outside of the wall beyond
  it, stacked up the hole: `Turns` on each wall.
- A **`Ring`** core has one oblong hole, its wall `RingWall` thick all round. Its `Turns` stand
  round its top limb, side by side across the hole.

One wire runs from the core to the middle of each wired terminal's top land, where it ends in
a small solder joint. It leaves from the mouth facing its terminal's row, and on a binocular core
from the hole on its terminal's side. Across the rows it runs straight out of the mouth and bends
down onto the land. Along the rows the mouths face the rows' ends: the wires to the outermost
lands come out of them and bend back, and by default the core stops short of those lands. A land
beside the core, such as the middle of a row, takes its wire off the core's side instead: from
the lowest turn round a binocular core's wall, or from the outermost turn over a ring's top,
arching over its shoulder (out of the core's side if it has no turns). The wires are for looks:
they do not follow on from the turns.

The turns and wires are drawn in `WireColours`, in turn, by default the palette's
`MagnetWire`, `EnamelRed` and `EnamelGreen`, like the coloured multifilar windings these parts
use. The wire diameter is `WireDiameter`.

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `D` | D | The base's length along the rows (Y) | Required |
| `E` | E | The overall width across the rows (X), over the terminals | Required |
| `E1` | E1 | The base's width across the rows | E castellated; E − 2c wrapped; 0.7 E gull-wing |
| `A` | A | The overall height, the drawing's maximum | Required |
| `TerminalStyle` | | `Wrapped`, `Castellated` or `GullWing` | `Wrapped` |
| `PinsPerSide` | | Terminal places per side | 3 |
| `Pitch` | e | The terminals' pitch along the rows | Required (with more than one per side) |
| `Omit` | | Places left empty | None |
| `NumberByPlace` | | Terminals keep their places' numbers | false: numbered in order |
| `Clockwise` | | Number from the bottom of the left side, up the left and down the right | false |
| `TerminalWidth` | b | The terminals' width | Required |
| `TerminalLength` | L | The land under the base, from its edge; a gull-wing's foot | 0.2 E1; a gull-wing's foot: what the bends leave |
| `TopLength` | | The land on the base's top, from its edge | L; 0.15 E1 for gull-wing leads |
| `TerminalThickness` | c | Plating, strip or lead thickness | 0.035 castellated; 0.1 wrapped; 0.15 gull-wing |
| `CastellationDiameter` | | A castellated terminal's half-hole | 0.6 b |
| `StandOff` | A1 | A gull-wing base's underside above the board | 0.1 |
| `LeadExitHeight` | | A gull-wing lead's centre where it leaves the base | Halfway up the base |
| `TerminalColour` | | The terminals' colour | `Gold` castellated; `Tin` otherwise |
| `BaseThickness` | | The base's thickness | 0.17 A; 0.3 A for gull-wing leads |
| `BaseColour` | | The base's colour | The palette's `PlasticBase` |
| `Core` | | `Binocular` or `Ring` | `Binocular` |
| `CoreAxis` | | The holes `AcrossRows` or `AlongRows` | `AcrossRows` |
| `CoreLength` | | The core's length along its holes | Across: room for the wires to reach the lands, at most 0.55 E1; along: 0.85 D, its ends short of the outermost wired lands |
| `CoreWidth` | | The core's width across its holes | Across: 0.85 D; along: between the lands, at most 0.55 E1 |
| `CoreRound` | | The rounding of the core's long edges | 0.3 of its smaller side; 0.4 for a ring |
| `HoleDiameter` | | A binocular core's holes | 0.26 of the core's width, at most 0.6 of its height |
| `HoleSpacing` | | A binocular core's holes, centre to centre | Half the core's width |
| `RingWall` | | A ring core's wall thickness | 0.28 of its smaller side |
| `GlueThickness` | | The glue under the core (0 for none) | 0.05 |
| `GlueSpread` | | How far the glue spreads past the core | 0.12, less where the lands or ends are nearer |
| `GlueColour` | | The glue's colour | The palette's `CoreAdhesive` |
| `WireDiameter` | | The magnet wire's diameter | 2.5 % of the smaller of D and E, 0.06 to 0.12 |
| `Turns` | | Turns on each binocular wall, or over a ring's top (0 for none) | As many as fit, at most 6 (binocular) or 7 (ring) |
| `WireColours` | | The colours the turns and wires take in turn | `MagnetWire`, `EnamelRed`, `EnamelGreen` |
| `Unwired` | | Terminals with no wire, by name | None |
| `TopHatThickness` | | A flat pick-and-place cap on the core | None |
| `TopHatLength` | | The top hat across the rows (X) | Over the core and its turns, within E1 |
| `TopHatWidth` | | The top hat along the rows (Y) | Over the core and its turns, within D |
| `TopHatColour` | | The top hat's colour | The palette's `TopHat` |
| `Pin1` | | A pin-1 `Dot`, `Dimple` or `Square` | None |
| `Pin1Surface` | | Where the mark is: `TopHatOrCore` (the top hat, else the core's top), `BaseTop` or `BaseUnderside` | `TopHatOrCore` |
| `Pin1Diameter` | | The mark's diameter | 0.15 of the top's smaller side, at most 0.5; on the base, half of b, at most 0.3 |
| `Pin1At` | | The mark's centre, in the top view from the body's centre (also on the underside) | The top's corner over pin 1; on the base, the clear place nearest pin 1's land |
| `Name` | | The part name | `RFXFMR-{E}X{D}X{A}`, e.g. `RFXFMR-381X381X381` |

Datasheets give the outline, the terminals and often the land pattern, but not the core. Take
its size from the side view or a photograph, or leave it to the defaults, which fill the space
the lands leave.

<!-- example: RfTransformerOutline -->
```csharp
// A 3.81 × 3.81 × 3.81 core-and-wire transformer from its outline alone: six folded leads
// at 1.27 pitch, a binocular core, the rest left to the template.
var part = new RfTransformer { D = 3.81, E = 3.81, A = 3.81, Pitch = 1.27, TerminalWidth = 0.64 };
ComponentModel model = part.Build();
```

![A transformer built from its outline alone, from six views](images/rf-transformer-outline.png)

A flat top hat gives the pick-and-place nozzle a surface, and carries the orientation dot:

<!-- example: TopHatTransformer -->
```csharp
// Mini-Circuits TC4-1WX+ (case AT1521): a flat "top hat" 0.33 thick on the core for
// pick-and-place, with an orientation dot over pin 1.
var part = new RfTransformer
{
    Name = "TC4-1WX+",
    D = 3.81, E = 3.81, A = 4.06, Pitch = 1.27, TerminalWidth = 0.64, TerminalLength = 0.76,
    Clockwise = true,
    TopHatThickness = 0.33, TopHatLength = 3.2, TopHatWidth = 3.4,
    Pin1 = Pin1Mark.Dot,
};
ComponentModel model = part.Build();
```

![A Mini-Circuits TC4-1WX+ with its top hat, from six views](images/rf-transformer-top-hat.png)

A core lying along the rows, its wires out of its ends to the corner lands (pin 2 is not
connected on this part; a wired middle terminal takes its wire off the core's side):

<!-- example: AlongRowsBalun -->
```csharp
// MACOM MABA-011094: a binocular core lying along the rows, its wires out of its ends to
// the four corner lands; pin 2 is not connected and the place opposite it is empty.
// Turned half a turn, pin 1 is at the top right, as the datasheet draws it.
var part = new RfTransformer
{
    Name = "MABA-011094",
    D = 3.81, E = 3.81, A = 2.79, Pitch = 1.27, TerminalWidth = 0.76, TerminalLength = 0.64,
    TerminalStyle = RfTerminalStyle.Castellated,
    Clockwise = true, Omit = [5], Unwired = ["2"],
    CoreAxis = RfCoreAxis.AlongRows,
    Rotation = 180,
};
ComponentModel model = part.Build();
```

![A MACOM MABA-011094 from six views](images/rf-transformer-along-rows.png)

Gull-wing leads out of a moulded base:

<!-- example: GullWingBalun -->
```csharp
// MACOM MABA-011056: a ring core on a black moulded base with gull-wing leads, 5.39 over
// the tips; place 2 is empty and the others keep their numbers.
var part = new RfTransformer
{
    Name = "MABA-011056",
    D = 4.22, E = 5.39, E1 = 3.60, A = 3.63, Pitch = 1.50, TerminalWidth = 0.50,
    TerminalStyle = RfTerminalStyle.GullWing, TerminalLength = 0.50,
    Omit = [2], NumberByPlace = true,
    Core = RfCoreShape.Ring,
    BaseColour = Appearance.FromHex("#1C1C1C", "black moulding"),
};
ComponentModel model = part.Build();
```

![A MACOM MABA-011056 from six views](images/rf-transformer-gull-wing.png)

### Marking the base

Some drawings put the orientation mark on the base rather than the core: MACOM draws a dot on
the MAPD-011007's laminate underside, by pin 6. `Pin1Surface = RfPin1Surface.BaseUnderside` puts
the mark there, and `BaseTop` on the base's top. On the top it keeps clear of the lands and the
glue under the core; underneath, of the lands under the base (a gull-wing base has none). It
also keeps that far in from the base's edges: half its diameter plus a tenth of it. `Pin1At` is
given in the top view, so a mark on the underside is where it would show through from above.
Left unset, it goes to the clear place nearest the inner end of pin 1's land, which can be
between pins 1 and 2 when the glue covers the rest. The mark is dark on a light base and white
on a dark one.

<!-- example: BaseMarkedDivider -->
```csharp
// A castellated splitter marked, as MACOM draws the MAPD-011007, by a dot on the laminate's
// underside beside pin 6.
var divider = new RfTransformer
{
    D = 4.35, E = 4.21, A = 2.95,
    TerminalStyle = RfTerminalStyle.Castellated,
    Pitch = 1.27, Clockwise = true,
    TerminalWidth = 0.76, TerminalLength = 0.90,
    BaseColour = new Appearance(0.24, 0.56, 0.23, "laminate"),
    Core = RfCoreShape.Ring,
    Pin1 = Pin1Mark.Dot,
    Pin1Surface = RfPin1Surface.BaseUnderside,
    Pin1At = new Vec2(0.95, -1.27),
};
ComponentModel model = divider.Build();
```

![A splitter with an orientation dot on its underside, from six views](images/rf-transformer-base-mark.png)

## Full parameter set

<!-- example: MiniCircuitsTransformer -->
```csharp
// Mini-Circuits TC1-1-13MG2+ (case AT224-3): a binocular core on a white plastic base with
// folded leads. Pin 5's place is empty and pin 2 is not connected. The drawing has the rows
// at the top and bottom, numbered clockwise: Clockwise numbers them so here, on the left
// and right.
var transformer = new RfTransformer
{
    Name = "TC1-1-13MG2+",
    D = 3.81,
    E = 3.81,
    E1 = 3.61,
    A = 3.81,
    TerminalStyle = RfTerminalStyle.Wrapped,
    PinsPerSide = 3,
    Pitch = 1.27,
    Omit = [5],
    NumberByPlace = true,
    Clockwise = true,
    TerminalWidth = 0.64,
    TerminalLength = 0.76,
    TopLength = 0.76,
    TerminalThickness = 0.10,
    BaseThickness = 0.64,
    Core = RfCoreShape.Binocular,
    CoreAxis = RfCoreAxis.AcrossRows,
    CoreLength = 1.80,
    CoreWidth = 3.20,
    CoreRound = 0.80,
    HoleDiameter = 0.84,
    HoleSpacing = 1.60,
    GlueThickness = 0.05,
    GlueSpread = 0.10,
    WireDiameter = 0.09,
    Turns = 5,
    Unwired = ["2"],
};
ComponentModel model = transformer.Build();
```

<!-- example: MacomPowerDivider -->
```csharp
// MACOM MAPD-011002: a two-way power divider, a ring core on a green laminate base with
// castellated terminals, numbered clockwise as the datasheet draws them.
var divider = new RfTransformer
{
    Name = "MAPD-011002",
    D = 4.35,
    E = 4.21,
    A = 2.95,
    TerminalStyle = RfTerminalStyle.Castellated,
    PinsPerSide = 3,
    Pitch = 1.27,
    Clockwise = true,
    TerminalWidth = 0.76,
    TerminalLength = 0.90,
    TopLength = 0.90,
    TerminalThickness = 0.035,
    CastellationDiameter = 0.50,
    TerminalColour = Appearance.FromHex("#D4AF37", "gold"),
    BaseThickness = 0.50,
    BaseColour = Appearance.FromHex("#3E8E3A", "green laminate"),
    Core = RfCoreShape.Ring,
    CoreAxis = RfCoreAxis.AcrossRows,
    CoreLength = 1.90,
    CoreWidth = 3.00,
    CoreRound = 0.90,
    RingWall = 0.70,
    GlueThickness = 0.06,
    GlueSpread = 0.10,
    WireDiameter = 0.10,
    Turns = 5,
    WireColours = [Appearance.FromHex("#B87333", "copper wire")],
};
ComponentModel model = divider.Build();
```

![A MACOM MAPD-011002 from six views](images/rf-transformer-divider.png)

## What the build rejects

- A castellated base whose E1 is not E, wrapped strips whose E1 + 2c is not E, or a gull-wing base
  as wide as E.
- More terminals than fit D at the pitch; omitted places outside 1 to 2 × `PinsPerSide`, or every
  place omitted; `Unwired` naming a terminal the part does not have.
- Lands that meet in the middle of the base; castellations as wide as their lands or longer;
  strips or gull-wing leads with no room to bend.
- A core, with its turns, reaching over the lands or past D.
- An A that leaves the core too little height; a core round of half its side; binocular holes
  that leave no wall round them or pass fewer than two wires; a ring wall that leaves no room in
  its hole, or `RingWall` on a binocular core.
- More turns than fit, or a negative number.
- A glue colour or spread with no glue; a top hat size or colour with no top hat; a pin-1 size,
  position or surface with no mark; a pin-1 `Band`; a mark on a ring's top with no room beside
  its turns (give the part a top hat); a mark on the base over a land or the glue, or with no
  clear place for it.

## Not yet inputtable

- The windings are drawn, not wound: the turns are closed rings, and the wires start in the
  core's mouths rather than continuing from the turns.
- Product marking on the core or top hat.
