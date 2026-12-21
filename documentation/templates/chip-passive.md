# Chip passives: `ChipPassive`

Rectangular chip resistors, multilayer ceramic capacitors (MLCCs), multilayer chip inductors
or ferrite beads, EIA 01005 to 2512, and ceramic chip fuses. Each has a termination at each end.

- **Resistors** are an alumina substrate under a black overcoat. Their C-shaped terminations
  wrap the ends, reaching `Band` along the top and `BandBottom` along the underside.
- **Capacitors and inductors** are a block rounded on every edge, cut into the body and two
  plated end caps. The body is ceramic for capacitors and ferrite for inductors.
- **Fuses** are built as capacitors: a white ceramic (`Alumina`) block with its ends plated
  silver, the plating flush with the ceramic and wrapping back `Band` along every side. Square
  end-block fuses such as Bel's 0680L and 0678L are this with W = T.

![A 0603 chip resistor from six views](images/chip-resistor.png)

## Orientation and terminals

The length L runs along X and the width W along Y. Pin 1 is on the left (−X) and pin 2 on the
right. Both terminals sit on the seating plane. The envelope is L × W × T, centred on the
origin.

| Body | Contents |
| --- | --- |
| `substrate`, `overcoat` | Resistors: the alumina substrate and the black overcoat on its top |
| `body` | Capacitors, inductors and fuses: the ceramic or ferrite between the end caps |
| `pin1`, `pin2` | The terminations |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Kind` | | `ChipKind.Resistor`, `Capacitor`, `Inductor` or `Fuse`. Sets the construction, the colours and the family (`RESC`, `CAPC`, `INDC`, `FUSC`). | `Resistor` |
| `L` | L | Length over the terminations (X) | Required |
| `W` | W | Width (Y) | Required |
| `T` | T (H) | Height | Required |
| `Band` | L1 | Termination length from each end. For resistors, the length along the top. | Required |
| `BandBottom` | L2 | Resistors only: the termination length along the underside | `Band` |
| `CoatThickness` | | Resistors only: the thickness of the termination and overcoat layers | min(0.03, 0.1 T) |
| `EdgeRound` | | Capacitors and inductors: the radius rounding every edge, capped at 0.45 × `Band`. Resistors: the radius rounding the terminations' end edges, used only if smaller than the coat. | Capacitors and inductors: 6 % of the smaller of W and T. Fuses: 10 %. Resistors: 0.6 × the coat. |
| `Name` | | The part name | `{family}{L×10}{W×10}X{T×100}`, for example `RESC1608X50` |

`BandBottom` and `CoatThickness` are ignored for capacitors and inductors.

## Presets

| Call | Gives |
| --- | --- |
| `ChipPassive.Resistor("0603")` | A thick-film resistor, with typical height and termination lengths for the size |
| `ChipPassive.Capacitor("0805", height)` | An MLCC. The height defaults to the size's usual thickness: the width, up to 1.25 below 1206, 1.6 for 1206 and 2.0 above. |
| `ChipPassive.Inductor("0402", height)` | A chip inductor or ferrite bead. The height defaults to the width. |
| `ChipPassive.SquareFuse("2410")` | A square end-block fuse: `"2410"` (6.10 long, 2.54 square, ends 1.50; Bel 0680L, 0679H, 0679L) or `"3912"` (9.8 long, 3.05 square, ends 2.03; Bel 0678L, 0678H) |

Sizes: 01005, 0201, 0402, 0603, 0805, 1206, 1210, 1812, 2010, 2220, 2512.

## Full parameter set: resistor

<!-- example: ChipResistor -->
```csharp
var resistor = new ChipPassive
{
    Name = "RESC1608X50N",
    Kind = ChipKind.Resistor,
    L = Dim.Range(1.50, 1.70, 1.60),
    W = Dim.Range(0.70, 0.90, 0.80),
    T = Dim.Range(0.40, 0.60, 0.50),
    Band = Dim.Range(0.20, 0.40, 0.30),
    BandBottom = Dim.Range(0.20, 0.40, 0.30),
    CoatThickness = 0.03,
    EdgeRound = 0.02,
};
ComponentModel model = resistor.Build();
```

## Full parameter set: capacitor

![An 0805 MLCC from six views](images/chip-capacitor.png)

<!-- example: ChipCapacitor -->
```csharp
var capacitor = new ChipPassive
{
    Name = "CAPC2012X125N",
    Kind = ChipKind.Capacitor,
    L = Dim.Range(1.80, 2.20, 2.00),
    W = Dim.Range(1.05, 1.45, 1.25),
    T = Dim.Range(1.15, 1.35, 1.25),
    Band = Dim.Range(0.25, 0.75, 0.50),
    EdgeRound = 0.08,
};
ComponentModel model = capacitor.Build();
```

An inductor takes the same parameters as a capacitor, with `Kind = ChipKind.Inductor`.

## Square end-block fuse

![A Bel 0680L square fuse from six views](images/chip-fuse-2410.png)

<!-- example: BelFuse2410 -->
```csharp
// Bel 0680L (2410): a square ceramic block, its ends plated back 1.50 along every side.
ChipPassive fuse = ChipPassive.SquareFuse("2410") with { Name = "BEL 0680L" };
ComponentModel model = fuse.Build();
```

A fuse of another size takes the capacitor's parameters with `Kind = ChipKind.Fuse`.

## What the build rejects

- `Band` of half `L` or more.
- Resistors: a coat as thick as half of `T` or more, `BandBottom` of half `L` or more, or a coat
  as thick as either termination length.

## Not yet inputtable

- One coat thickness covers a resistor's terminations and its overcoat; they cannot differ.
