# Chip passives: `ChipPassive`

Rectangular chip resistors, multilayer ceramic capacitors (MLCCs), and multilayer chip
inductors or ferrite beads, EIA 01005 to 2512. Each has a termination at each end.

- **Resistors** are an alumina substrate under a black overcoat. Their C-shaped terminations
  wrap the ends, reaching `Band` along the top and `BandBottom` along the underside.
- **Capacitors and inductors** are a block rounded on every edge, cut into the body and two
  plated end caps. The body is ceramic for capacitors and ferrite for inductors.

![A 0603 chip resistor from six views](images/chip-resistor.png)

## Orientation and terminals

The length L runs along X and the width W along Y. Pin 1 is on the left (−X) and pin 2 on the
right. Both terminals sit on the seating plane. The envelope is L × W × T, centred on the
origin.

| Body | Contents |
| --- | --- |
| `substrate`, `overcoat` | Resistors: the alumina substrate and the black overcoat on its top |
| `body` | Capacitors and inductors: the ceramic or ferrite between the end caps |
| `pin1`, `pin2` | The terminations |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Kind` | | `ChipKind.Resistor`, `Capacitor` or `Inductor`. Sets the construction, the colours and the family (`RESC`, `CAPC`, `INDC`). | `Resistor` |
| `L` | L | Length over the terminations (X) | Required |
| `W` | W | Width (Y) | Required |
| `T` | T (H) | Height | Required |
| `Band` | L1 | Termination length from each end. For resistors, the length along the top. | Required |
| `BandBottom` | L2 | Resistors only: the termination length along the underside | `Band` |
| `CoatThickness` | | Resistors only: the thickness of the termination and overcoat layers | min(0.03, 0.1 T) |
| `EdgeRound` | | Capacitors and inductors: the radius rounding every edge, capped at 0.45 × `Band`. Resistors: the radius rounding the terminations' end edges, used only if smaller than the coat. | Capacitors: 6 % of the smaller of W and T. Resistors: 0.6 × the coat. |
| `Name` | | The part name | `{family}{L×10}{W×10}X{T×100}`, for example `RESC1608X50` |

`BandBottom` and `CoatThickness` are ignored for capacitors and inductors.

## Presets

| Call | Gives |
| --- | --- |
| `ChipPassive.Resistor("0603")` | A thick-film resistor, with typical height and termination lengths for the size |
| `ChipPassive.Capacitor("0805", height)` | An MLCC. The height defaults to the size's usual thickness: the width, up to 1.25 below 1206, 1.6 for 1206 and 2.0 above. |
| `ChipPassive.Inductor("0402", height)` | A chip inductor or ferrite bead. The height defaults to the width. |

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

## What the build rejects

- `Band` of half `L` or more.
- Resistors: a coat as thick as half of `T` or more, `BandBottom` of half `L` or more, or a coat
  as thick as either termination length.

## Not yet inputtable

- One coat thickness covers a resistor's terminations and its overcoat; they cannot differ.
