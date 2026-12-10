# SOIC: `Soic`

Small-outline ICs (JEDEC MS-012 narrow, MS-013 wide): gull-wing leads at 1.27 pitch, with a
pin-1 dimple. `Soic` is a [dual-row package](dual-row-packages.md). That document describes
the shared parameters, the lead shape and the ways of placing leads.

![An SOIC-8 from six views](images/soic8.png)

## Defaults

| Property | Default |
| --- | --- |
| `Form` | `LeadForm.GullWing` |
| `Draft` | 7° |
| `Pin1` | `Pin1Mark.Dimple` |
| `Name` | `SOIC-{pins}`, with `-EP` if there is an exposed pad |

Every other parameter is as in the [shared table](dual-row-packages.md#shared-parameters).

## Presets

| Call | Gives |
| --- | --- |
| `Soic.Narrow(8)`, `Soic.Narrow(14)`, `Soic.Narrow(16)` | MS-012: 3.90 body, E 6.00, A 1.75 maximum, b 0.41, c 0.20, L 0.635 |
| `Soic.Wide(16)` … `Soic.Wide(28)` | MS-013: 7.50 body, E 10.30, A 2.65 maximum, c 0.25, L 0.835 (16, 18, 20, 24 or 28 leads) |

## Full parameter set

<!-- example: Soic8 -->
```csharp
var soic = new Soic
{
    Name = "SOIC-8",
    PinsPerSide = 4,
    D = Dim.Range(4.80, 5.00, 4.90),
    E1 = Dim.Range(3.80, 4.00, 3.90),
    E = Dim.Range(5.80, 6.20, 6.00),
    A = Dim.Range(1.35, 1.75, 1.65),
    A1 = Dim.Range(0.10, 0.25, 0.175),
    Pitch = 1.27,
    LeadWidth = Dim.Range(0.31, 0.51, 0.41),
    LeadThickness = Dim.Range(0.17, 0.25, 0.20),
    L = Dim.Range(0.40, 1.27, 0.635),
    Form = LeadForm.GullWing,
    Draft = 7,
    ExitHeight = 0.78,
    TopRound = 0.10,
    BottomRound = 0.05,
    CornerRadius = 0,
    BendRadius = 0.20,
    Pin1 = Pin1Mark.Dimple,
    Pin1Diameter = 0.70,
};
ComponentModel model = soic.Build();
```

## Full parameter set: exposed pad

An exposed pad (PowerPAD, EPAD, PSOP) is `D2` × `E2`, centred, and numbered one past the last
lead. See [exposed pads](dual-row-packages.md#exposed-pads).

![A PowerPAD SOIC-8 from six views](images/soic8-ep.png)

<!-- example: Soic8ExposedPad -->
```csharp
// A PowerPAD SOIC-8 (HSOIC-8) from its drawing: an ordinary gull-wing SOIC-8 with the lead
// frame's paddle showing through the underside, flush with the moulding. The pad is pin 9.
var soic = new Soic
{
    Name = "HSOIC-8-EP",
    PinsPerSide = 4,
    D = Dim.Range(4.80, 5.00, 4.90),
    E1 = Dim.Range(3.80, 4.00, 3.90),
    E = Dim.Range(5.80, 6.20, 6.00),
    A = 1.70,
    A1 = Dim.Range(0.00, 0.15, 0.075),
    Pitch = 1.27,
    LeadWidth = Dim.Range(0.31, 0.51, 0.41),
    LeadThickness = Dim.Range(0.10, 0.25, 0.175),
    L = Dim.Range(0.40, 1.27, 0.635),
    D2 = Dim.Range(2.50, 3.10, 2.80),
    E2 = Dim.Range(2.00, 2.60, 2.30),
    PadStandoff = Dim.Range(0.00, 0.15, 0.075),   // flush with the moulding: the same as A1
    Form = LeadForm.GullWing,
    Draft = 7,
    ExitHeight = 0.75,
    TopRound = 0.10,
    BottomRound = 0.05,
    CornerRadius = 0,
    BendRadius = 0.20,
    Pin1 = Pin1Mark.Dimple,
    Pin1Diameter = 0.70,
};
ComponentModel model = soic.Build();
```

## Not yet inputtable

- Bevels on edges other than pin 1's top edge (that one, JEDEC h × 45°, is [`Pin1Bevel`](dual-row-packages.md#a-bevelled-pin-1-edge)).
- Every lead shares one foot length L.
