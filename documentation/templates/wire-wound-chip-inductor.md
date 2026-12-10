# Wire-wound chip inductors: `WireWoundChipInductor`

Wire-wound chip inductors, the RF chip coils such as Murata LQW and JELF and Coilcraft CS. The
ceramic former is shaped like a dumbbell. A flange at each end stands on its terminal, and the
barrel between the flanges carries the winding. A resin coat across the top gives the pick-up
face; set `CoatThickness = 0` to leave it off.

![A Murata JELF243A-style 1005 chip coil from six views](images/chip-coil.png)

## Orientation and terminals

L runs along X, W along Y and H up Z. Pin 1 is on the left and pin 2 on the right. Each terminal
is a block `TerminalLength` long, W wide and `TerminalThickness` thick under its flange, and its
contact is its whole underside. The envelope is L × max(W, W*) × H, centred.

| Body | Contents |
| --- | --- |
| `core` | The ceramic former: the two flanges and the barrel |
| `coat` | The resin coat across the top (when `CoatThickness` is not 0) |
| `turn 1` … `turn n` | The turns of wire, one body each, from left to right |
| `pin1`, `pin2` | The terminals |

## The winding

The winding is cosmetic. Each turn is a closed ring of round wire round the barrel; the wire's
ends are not run out to the terminals. The barrel is `WindingWidth − 2 × WireDiameter` wide, so
the turns stand out to W* across the part. Its long edges are rounded by `BarrelRound`, and the
wire bends round them.

The turns are spread evenly along the barrel, at most 2.5 wire diameters apart. Each one leans a
little, so that it crosses the underside on the slant, as a helix does, while its side runs stay
upright. The top of each turn lies against the underside of the coat, or half a wire diameter
below the flange tops when there is no coat.

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `L` | L | Length over the terminals (X) | Required |
| `W` | W | Width of the former and terminals (Y) | Required |
| `H` | H (T) | Height | Required |
| `TerminalLength` | e | Terminal length from each end | Required |
| `TerminalThickness` | | Terminal thickness under the flange | 0.2 H |
| `WindingWidth` | W* | Width over the winding | W (the winding level with the flanges) |
| `WireDiameter` | | Wire diameter | 0.1 W |
| `FlangeLength` | | Flange length along X | `TerminalLength` |
| `BarrelBottom` | | Height of the barrel's underside above the seating plane | `TerminalThickness + WireDiameter` |
| `BarrelRound` | | Radius rounding the barrel's long edges | min(wire diameter, 0.2 × the barrel's smaller side) |
| `CoatThickness` | | Resin coat across the top (0 for none) | 0.25 H |
| `Turns` | | Number of turns drawn | As many as fit 1.8 wire diameters apart |
| `Name` | | The part name | `INDC{L×10}{W×10}X{H×100}`, for example `INDC1005X50` |

The barrel's top is set by the coat: one wire diameter below it, or 1.5 wire diameters below the
flange tops when there is no coat.

## Full parameter set

<!-- example: ChipCoil -->
```csharp
// Murata JELF243A, 1.5 to 23 nH: the winding stands out to W* = 0.6 over a 0.5 former.
var coil = new WireWoundChipInductor
{
    Name = "INDC1005X50N",
    L = Dim.Range(0.90, 1.10, 1.00),
    W = Dim.Range(0.40, 0.60, 0.50),
    H = Dim.Range(0.40, 0.60, 0.50),
    TerminalLength = Dim.Range(0.10, 0.30, 0.20),
    TerminalThickness = Dim.Range(0.05, 0.15, 0.10),
    WindingWidth = Dim.Range(0.50, 0.70, 0.60),
    WireDiameter = 0.05,
    FlangeLength = 0.20,
    BarrelBottom = 0.18,
    BarrelRound = 0.035,
    CoatThickness = 0.12,
    Turns = 6,
};
ComponentModel model = coil.Build();
```

The JELF243A drawing gives W* as 0.6 for 1.5 to 23 nH and 0.5 for 24 to 120 nH; the finer wire
of the higher values stays within the former.

## Without a coat

![A 1608 chip coil with no top coat from six views](images/chip-coil-uncoated.png)

<!-- example: UncoatedChipCoil -->
```csharp
// A 1608 coil with no top coat: the flanges stand proud of four open turns.
var coil = new WireWoundChipInductor
{
    L = Dim.Range(1.45, 1.75, 1.60),
    W = Dim.Range(0.65, 0.95, 0.80),
    H = Dim.Range(0.65, 0.95, 0.80),
    TerminalLength = 0.30,
    CoatThickness = 0,
    Turns = 4,
};
ComponentModel model = coil.Build();
```

## What the build rejects

- Terminals or flanges reaching half of L, or terminals and a coat as tall as the part.
- A barrel wider than the flanges (W* more than W + 2 × the wire diameter).
- A barrel whose underside does not stand above the terminals, or is so low that the wire would
  touch the seating plane.
- No room for the barrel between its underside and the coat.
- A barrel round that is not positive or not under half the barrel's smaller side.
- More turns than fit the barrel at 1.1 wire diameters apart.

## Not yet inputtable

- The wire's ends running out over the flanges to the terminals.
- Terminals that wrap up the end faces.
- No presets: enter each manufacturer's drawing.
