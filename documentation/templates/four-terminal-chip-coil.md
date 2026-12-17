# Four-terminal wound chips: `FourTerminalChipCoil`

Wire-wound chips with four terminals: wound baluns and common-mode chokes such as TDK ATB2012
and ACM2012, Murata DLW21 and Bourns SRF. A ferrite drum core has a flange at each end and a
barrel between them carrying the winding, with an optional ferrite plate across the top. Each
flange carries two terminals, at the corners of its underside, standing up its end face.

![A TDK ATB2012 wound balun from six views](images/wound-balun.png)

## Orientation and terminals

L runs along X, W along Y and H up Z, centred, with Z = 0 on the board. The terminals are
numbered from the top view: pin 1 at the top left (−X, +Y), pin 2 at the bottom left, pin 3 at
the bottom right and pin 4 at the top right.

Each terminal is a block `TerminalWidth` (b) wide and `TerminalLength` long under its flange
from the end. It stands `TerminalHeight` up the end face, and is set into the flange's corner. A
flange's two terminals are `TerminalGap` apart, or at `TerminalPitch`; by default they are
flush with the sides. Each terminal's contact is its underside, `TerminalLength` × b. The
flanges' underside stands `FlangeLift` off the board between and beside the terminals. The
envelope is L × max(W, W*) × H, centred.

| Body | Contents |
| --- | --- |
| `core` | The ferrite drum core: the two flanges and the barrel |
| `plate` | The ferrite plate across the top (when `PlateThickness` is not 0) |
| `turn 1` … `turn n` | The turns of wire, one body each, from left to right |
| `pin1` … `pin4` | The terminals |

## The winding

The winding is cosmetic, drawn as [`WireWoundChipInductor`](wire-wound-chip-inductor.md) draws
it: closed rings of round wire round the rounded barrel, each leaning a little, spread evenly
along it. The two windings of a choke or balun are drawn as one, and their ends are not run out
to the terminals. The barrel is `WindingWidth − 2 × WireDiameter` wide. The tops of the turns
lie against the plate's underside, or half a wire diameter below the flange tops with no plate.

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `L` | L | Length over the flanges (X) | Required |
| `W` | W | Width of the flanges (Y) | Required |
| `H` | H | Height, over the plate | Required |
| `F` | F | Each flange's length along X | Required |
| `TerminalWidth` | b | Each terminal's width (Y) | Required |
| `TerminalGap` | | Between a flange's two terminals | W − 2b: flush with the sides |
| `TerminalPitch` | | The terminals' centre-to-centre pitch, in place of `TerminalGap` | |
| `TerminalLength` | | Each terminal's length under the flange, from the end | F |
| `TerminalHeight` | | Each terminal's height up the end face | 0.25 H |
| `FlangeLift` | | The flanges' underside above the board, beside the terminals | min(0.03, half the terminal height) |
| `PlateThickness` | | The ferrite plate across the top (0 for none) | 0: no plate |
| `WindingWidth` | W* | The width over the winding | W |
| `BarrelBottom` | | The barrel's underside above the board | max(lift, 0.1 H) + the wire diameter |
| `BarrelRound` | | Radius rounding the barrel's long edges | The wire diameter, at most a fifth of the barrel |
| `WireDiameter` | | The wire's diameter | 0.06 W |
| `Turns` | | Turns drawn | As many as fit 1.8 wire diameters apart |
| `Name` | | The part name | `INDC4-{L}{W}X{H}`, e.g. `INDC4-2012X120` |

<!-- example: CommonModeChoke -->
```csharp
// A 2012 (0805) common-mode choke with a top plate; the terminals flush with the sides.
var choke = new FourTerminalChipCoil
{
    L = 2.0, W = 1.2, H = 1.2, F = 0.45, TerminalWidth = 0.3, PlateThickness = 0.3,
};
ComponentModel model = choke.Build();
```

## Full parameter set

<!-- example: WoundBalun -->
```csharp
// TDK ATB2012: a wound balun, a ferrite drum core under a ferrite plate, two terminals per flange.
var balun = new FourTerminalChipCoil
{
    Name = "ATB2012",
    L = Dim.Range(1.8, 2.2, 2.0),
    W = Dim.Range(1.0, 1.4, 1.2),
    H = Dim.Range(1.1, 1.3, 1.2),
    F = 0.40,
    TerminalWidth = 0.35,
    TerminalGap = 0.50,
    TerminalLength = 0.40,
    TerminalHeight = 0.40,
    FlangeLift = 0.03,
    PlateThickness = 0.37,
    WindingWidth = 0.86,
    BarrelBottom = 0.20,
    BarrelRound = 0.07,
    WireDiameter = 0.07,
    Turns = 11,
};
ComponentModel model = balun.Build();
```

## What the build rejects

- Both `TerminalGap` and `TerminalPitch`.
- Terminals that meet, run past the sides, are longer than the flange, or stand above the
  flanges' tops; a flange half the length or more; a `FlangeLift` not below the terminals' tops.
- A winding wider than the flanges, a barrel that does not lift the wire off the board or leave
  room for it under the top, or a barrel round of half the barrel or more.
- More turns than fit the barrel.

## Not yet inputtable

- The windings' ends are not run out to the terminals, and the two windings are drawn as one.
