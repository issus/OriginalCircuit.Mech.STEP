# Wire-wound inductors: `WireWoundInductor`

SMD wire-wound power inductors, L × W × H, with a terminal under each end.

- **Shielded** (`InductorStyle.Shielded`): a ferrite block with chamfered vertical corners.
  L-shaped terminals run under each end and up its end face.
- **Unshielded** (`InductorStyle.Unshielded`): a drum core. It has a square base plate, an
  exposed copper winding, and a round top flange.
- **Semi-shielded** (`InductorStyle.SemiShielded`): a drum core like the Bourns SRN series. Two
  ferrite flanges, L × W, have their corners rounded off by a circle about the centre. The waist
  between them is filled with dark magnetic resin, and the terminals are flat plates on the
  underside only.

![A shielded 4 × 4 × 1.9 inductor from six views](images/shielded-inductor.png)

## Orientation and terminals

L runs along X and W along Y. Pin 1 is on the left and pin 2 on the right. Each terminal is
`TerminalWidth` wide and runs `TerminalLength` in under the body from its end. The envelope is
L × W × H, centred.

| Body | Contents |
| --- | --- |
| `body` | Shielded: the ferrite block |
| `base`, `winding`, `flange` | Unshielded: the ferrite base plate, the copper winding and the ferrite top flange |
| `core`, `resin` | Semi-shielded: the ferrite drum (both flanges and the hidden core joining them) and the resin in its waist |
| `pin1`, `pin2` | The terminals |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Style` | | `InductorStyle.Shielded`, `Unshielded` or `SemiShielded` | `Shielded` |
| `L` | L (A) | Length over the terminals (X) | Required |
| `W` | W (B) | Width (Y) | Required |
| `H` | H (C) | Height | Required |
| `TerminalWidth` | | Terminal width (Y) | Required |
| `TerminalLength` | | The terminal's contact length under the body, from the end | Required |
| `TerminalThickness` | | Terminal thickness | 0.10 |
| `TerminalHeight` | | Shielded only: how far the terminals run up the end faces | 0.35 H |
| `CornerChamfer` | | Shielded and unshielded: chamfer on the body's or base plate's vertical corners | 0.1 × min(L, W) |
| `BaseHeight` | | Unshielded: the base plate's height. Semi-shielded: the bottom flange's height | Unshielded 0.2 H, semi-shielded 0.30 H |
| `TopFlangeHeight` | | Semi-shielded only: the top flange's height | 0.22 H |
| `FlangeRadius` | | Semi-shielded only: radius of the circle about the centre that rounds off the flanges' corners. It must lie between half the longer side and half the diagonal | max(0.8 × half the diagonal, 1.05 × half the longer side) |
| `WaistInset` | | Semi-shielded only: how far the resin sits in from the flanges' edges | 0.06 × min(L, W) |
| `WireNotchWidth` | | Semi-shielded only: width of the slot in the middle of each terminal side, through both flanges, where the wire leaves | No slot |
| `WireNotchDepth` | | Semi-shielded only: the slot's depth in from the side | min(0.3, 0.2 × the width) |
| `CornerNotchWidth` | | Semi-shielded only: the width along X of the square notch cut into each flange corner, in from the corner of the flange's rectangle | No corner notches |
| `CornerNotchDepth` | | Semi-shielded only: the corner notch's depth along Y, in from the corner | `CornerNotchWidth` |
| `CornerNotchFlanges` | | Semi-shielded only: `CornerNotchFlanges.Both`, `Bottom` or `Top` | `Both` |
| `TopFlangeLength` | | Semi-shielded only: the top flange's length along X, at most L | L |
| `TopFlangeWidth` | | Semi-shielded only: the top flange's width along Y, at most W | W |
| `TopFlangeRadius` | | Semi-shielded only: the radius of the circle rounding the top flange's corners | `FlangeRadius` × (the top flange's diagonal ÷ the bottom one's) |
| `FlangeDiameter` | | Unshielded only: the top flange's diameter | 0.95 × min(L, W) |
| `WindingDiameter` | | Unshielded only: the winding's diameter | 0.82 × the flange |
| `TopRound` | | Radius rounding the top edges | min(0.2, 0.04 × min(L, W, H)) |
| `Name` | | The part name | `INDM{L×100}X{W×100}X{H×100}` |

## Presets

| Call | Gives |
| --- | --- |
| `WireWoundInductor.Shielded(size, height)` | A shielded inductor `size` square |
| `WireWoundInductor.Unshielded(length, width, height)` | A drum-core inductor, for example CD54: 5.8 × 5.2 × 4.5 |
| `WireWoundInductor.SemiShieldedDrum(size, height)` | A semi-shielded drum `size` square, for example SRN6045: 6.0 × 4.5 |

The presets give the terminal width and length as `Dim.Assumed` values in proportion to the
body, so their reports list them as assumptions. Take these from the manufacturer's drawing.

## Full parameter set: shielded

<!-- example: ShieldedInductor -->
```csharp
var inductor = new WireWoundInductor
{
    Name = "INDM4040X190N",
    Style = InductorStyle.Shielded,
    L = Dim.Range(3.80, 4.20, 4.00),
    W = Dim.Range(3.80, 4.20, 4.00),
    H = Dim.Range(1.80, 2.00, 1.90),
    TerminalWidth = 1.50,
    TerminalLength = 0.90,
    TerminalThickness = 0.10,
    TerminalHeight = 0.70,
    CornerChamfer = 0.40,
    TopRound = 0.08,
};
ComponentModel model = inductor.Build();
```

`BaseHeight`, `FlangeDiameter` and `WindingDiameter` are ignored for shielded inductors.

## Full parameter set: unshielded

![An unshielded drum-core inductor from six views](images/unshielded-inductor.png)

<!-- example: UnshieldedInductor -->
```csharp
var drum = new WireWoundInductor
{
    Name = "INDM5852X450N",
    Style = InductorStyle.Unshielded,
    L = Dim.Range(5.50, 6.10, 5.80),
    W = Dim.Range(4.90, 5.50, 5.20),
    H = Dim.Range(4.20, 4.50, 4.35),
    TerminalWidth = 2.00,
    TerminalLength = 1.40,
    TerminalThickness = 0.10,
    CornerChamfer = 0.50,
    BaseHeight = 0.90,
    FlangeDiameter = 4.90,
    WindingDiameter = 4.00,
    TopRound = 0.15,
};
ComponentModel model = drum.Build();
```

`TerminalHeight` is ignored for unshielded inductors.

## Full parameter set: semi-shielded

This is Bourns' SRN6045. The flange corners are cut by a 3.4 circle, the resin sits 0.35 inside
the flanges, each terminal side has a 1.4 wire slot, and the terminals start 2.5 apart.

![A semi-shielded 6 × 6 × 4.5 drum-core inductor](images/semi-shielded-inductor.png)

<!-- example: SemiShieldedInductor -->
```csharp
var srn = new WireWoundInductor
{
    Name = "INDM6060X450N",
    Style = InductorStyle.SemiShielded,
    L = Dim.Range(5.8, 6.2, 6.0),
    W = Dim.Range(5.8, 6.2, 6.0),
    H = 4.50,
    TerminalWidth = 6.00,
    TerminalLength = 1.75,
    TerminalThickness = 0.10,
    BaseHeight = 1.35,
    TopFlangeHeight = 0.99,
    TopFlangeLength = 6.00,
    TopFlangeWidth = 6.00,
    FlangeRadius = 3.40,
    TopFlangeRadius = 3.40,
    WaistInset = 0.35,
    WireNotchWidth = 1.40,
    WireNotchDepth = 0.30,
    TopRound = 0.15,
};
ComponentModel model = srn.Build();
```

Each terminal is the part of the underside within `TerminalLength` of its end and `TerminalWidth`
wide, so a terminal as wide as the body follows the rounded corners and the wire slot. Terminals
are set flush into the bottom flange. The resin is slotted too where the slot is deeper than
`WaistInset`. `CornerChamfer`, `TerminalHeight`, `FlangeDiameter` and `WindingDiameter` are
ignored for semi-shielded inductors.

### Corner notches and a smaller top flange

Some drums, such as ABRACON's ASPI-4030S, let the wire out through square notches at the
flange corners, instead of or as well as the mid-side slot. `CornerNotchWidth` (along X) and
`CornerNotchDepth` (along Y) cut a rectangle in from each corner of the flange's rectangle. The
cut is taken from the rounded outline, so a notch must reach in past the rounding.
`CornerNotchFlanges` picks the flanges notched. The resin is cut too wherever a notch reaches
into it. A notch on the bottom flange must stay clear of the terminals, so with terminals the
full width of the body, only the top flange can be notched.

The top flange can be smaller than the bottom one, as on ASPI-0315FS (2.6 square on 3.0).
`TopFlangeLength` and `TopFlangeWidth` set its size. Its corners are rounded by
`TopFlangeRadius`, by default the bottom's radius scaled to the top's size. The resin's
`WaistInset` and the drum's hidden core are measured from the top flange, so nothing stands out
past it.

<!-- example: SmallTopFlangeDrum -->
```csharp
// An ASPI-0315FS-style drum: a 2.6 square top flange on a 3.0 square bottom one, its
// corners notched 0.4 for the wire.
var aspi = new WireWoundInductor
{
    Style = InductorStyle.SemiShielded,
    L = 3.0, W = 3.0, H = 1.5,
    TerminalWidth = 1.0, TerminalLength = 0.7,
    BaseHeight = 0.45, TopFlangeHeight = 0.33,
    TopFlangeLength = 2.6, TopFlangeWidth = 2.6,
    CornerNotchWidth = 0.4, CornerNotchFlanges = CornerNotchFlanges.Top,
};
ComponentModel model = aspi.Build();
```

## What the build rejects

- Terminals as wide as the end face between its chamfers, or reaching half of L.
- Unshielded: a base plate and flange taller than the part, or a winding as wide as the flange.
- Semi-shielded: flanges that leave no waist, a bottom flange no thicker than the terminals, or a
  `FlangeRadius` that does not lie between half the longer side and half the diagonal.
- Semi-shielded: a waist inset of a quarter of the smaller side or more, terminals wider than the
  body or reaching half of L, or a top round as thick as the top flange.
- Semi-shielded: a wire slot wider than the flat of either flange's terminal side, or as deep as
  the terminals. A `WireNotchDepth` given without `WireNotchWidth`.
- Semi-shielded: a corner notch reaching the middle of a flange's side, lying wholly in the
  corner its rounding already takes off, or reaching the terminals on the bottom flange. A
  `CornerNotchDepth` given without `CornerNotchWidth`.
- Semi-shielded: a top flange larger than the bottom one, a `TopFlangeRadius` outside half its
  longer side to half its diagonal, or a waist inset of a quarter of its smaller side or more.

## Not yet inputtable

- Two terminals only: no four-terminal coupled inductors.
- The unshielded drum's top flange is always 0.2 H thick.
- The semi-shielded wire slot is square-sided. Real parts often have a shallow arc there.
- The semi-shielded wire's ends, where they run down the slot to the terminals, are not drawn.
