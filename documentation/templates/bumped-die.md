# Bumped bare dies: `BumpedDie`

A bare flip-chip die standing on its bumps and bars, such as EPC's eGaN FETs. It is a plain
silicon block with no mould, its underside the bump height above the board, on terminals
placed one by one. For a die on a grid of balls, a wafer-level [`Bga`](bga.md) may suit better.

![An eGaN-style die from underneath: a round gate bump and three solder bars](images/bumped-die.png)

## Orientation and terminals

E runs along X and D along Y, centred on the origin. Z = 0 is the board, where the bumps'
bottoms sit. The die runs from the bump height A1 up to A1 + its thickness. Each terminal is
named and placed by its centre, from the die's centre seen from above:

- `DieTerminal.Bump(name, x, y, diameter)`: a round bump. With `BumpShape = DieBumpShape.Flat`
  (the default), it is a flat-topped cylinder, like EPC's low flat bumps. With `Spherical`, it is
  a solder sphere of that diameter resting on the board and cut off at the die.
- `DieTerminal.Bar(name, x, y, length, width, rotation)`: a solder bar. It is a flat-topped
  stadium, `length` long overall and `width` wide, with its ends rounded to half the width. It
  lies along X, turned `rotation` degrees anticlockwise (any angle).

A die can mix bumps and bars. A flat terminal's seating contact is its own underside. A
spherical bump's contact is its outline in plan.

| Body | Contents |
| --- | --- |
| `die` | The silicon |
| `coating` | The backside coating, if any |
| `bump {name}`, `bar {name}` | The terminals, in the order given |

Colours come from the palette: `Silicon` for the die, `Epoxy` for a coating (or `CoatingColour`),
and `Tin` for the terminals.

An orientation mark, such as the laser dot EPC put over the gate on the back of their GaN dies,
is given with `Pin1`. It goes at the corner of the top nearest the terminal named by
`Pin1Terminal`: the corner on the same side of the centre in X and in Y (right if X > 0, else
left; bottom if Y < 0, else top). Without `Pin1Terminal` it goes at the top-left corner. It is
inset from both edges by its radius plus min(0.5, 8 % of the die's smaller side), as the BGA's
A1 mark is. The mark is painted in the palette's `Marking` colour, on the coating if there is
one.

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Kind` | | The family name | `"DIE"` |
| `E` | E | The die's width (X) | Required |
| `D` | D | The die's length (Y) | Required |
| `DieThickness` | | The die's thickness, any coating included | Required |
| `BumpHeight` | A1 | From the board to the die's underside | Required |
| `BumpShape` | | `DieBumpShape.Flat` or `Spherical`, for round bumps; bars are always flat | `Flat` |
| `Terminals` | | The bumps and bars | Required |
| `CoatingThickness` | | A coating on the die's backside | None |
| `CoatingColour` | | The coating's colour | The palette's `Epoxy` |
| `Pin1` | | An orientation mark on the top: `Pin1Mark.Dot`, `Square`, `Dimple` or `None` | `None` |
| `Pin1Diameter` | | The mark's diameter | min(1.0, 10 % of the die's smaller side) |
| `Pin1Terminal` | | The terminal the mark is at the corner nearest | The top-left corner |
| `Name` | | The part name | `{Kind}{E×100}X{D×100}-{terminals}` |

## Full parameter set

<!-- example: BumpedDie -->
```csharp
// An eGaN-style flip-chip FET: a 2.10 x 1.60 die 0.68 thick on low flat bumps 0.12 tall,
// a round gate bump and three solder bars.
var die = new BumpedDie
{
    Name = "DIE210X160-4",
    Kind = "DIE",
    E = 2.10,
    D = 1.60,
    DieThickness = 0.68,
    BumpHeight = 0.12,
    BumpShape = DieBumpShape.Flat,
    Terminals =
    [
        DieTerminal.Bump("G", -0.75, 0.55, 0.25),
        DieTerminal.Bar("S1", 0.20, 0.55, 1.40, 0.25),
        DieTerminal.Bar("D", 0, 0, 1.90, 0.25),
        DieTerminal.Bar("S2", 0, -0.55, 1.90, 0.25),
    ],
};
ComponentModel model = die.Build();
```

## What the build rejects

- No terminals, a terminal without a name or with another's name, or a terminal with no size.
- A bar no longer than it is wide.
- A terminal reaching outside the die, or two terminals that overlap.
- A spherical bump no taller than A1, which would not reach the die.
- A coating as thick as the die, or a coating colour with no coating.
- A pin-1 mark that does not fit on the top, a band, a `Pin1Terminal` the die does not have, or a
  `Pin1Diameter` or `Pin1Terminal` with no mark.

## Not yet inputtable

- The die's markings beyond an orientation mark.
- Under-bump metal, and bumps of different heights.
