# SOP family: `Sop`

Shrink and thin small-outline packages: TSSOP, MSOP, SSOP, TSOP type II and generic SOP. They
have gull-wing leads, a steeper draft than SOIC, and a pin-1 dimple. `Sop` is a
[dual-row package](dual-row-packages.md). That document describes the shared parameters, the
lead shape and the ways of placing leads.

![A TSSOP-20 from six views](images/tssop20.png)

## Defaults and its own parameter

| Property | Meaning | Default |
| --- | --- | --- |
| `Kind` | The family name: `"TSSOP"`, `"SSOP"`, `"MSOP"`, `"TSOP"`, `"SOP"` | `"SOP"` |
| `Form` | | `LeadForm.GullWing` |
| `Draft` | | 12° |
| `Pin1` | | `Pin1Mark.Dimple` |
| `Name` | | `{Kind}-{pins}`, with `-EP` if there is an exposed pad |

Every other parameter is as in the [shared table](dual-row-packages.md#shared-parameters).
The exposed pad of an HTSSOP, MSOP-EP or other PowerPAD part is `D2` × `E2`: see
[exposed pads](dual-row-packages.md#exposed-pads).

## Presets

| Call | Gives |
| --- | --- |
| `Sop.Tssop(pins)` | MO-153, 4.40 body, 0.65 pitch, 8 to 28 leads: E 6.40, A 1.20 maximum, b 0.245, c 0.15, L 0.60 |
| `Sop.Msop(8)`, `Sop.Msop(10)` | MO-187, 3.00 × 3.00 body, 0.65 or 0.50 pitch: E 4.90, A 1.10 maximum |
| `Sop.Ssop(pins)` | MO-150, 5.30 body, 0.65 pitch, 14 to 30 leads: E 7.80, A 2.00 maximum |
| `Sop.TsopII(pins, pitch, length)` | MS-024, leads on the long sides of a 10.16 body: E 11.76, A 1.20 maximum |

## Full parameter set

<!-- example: Tssop20 -->
```csharp
var tssop = new Sop
{
    Name = "TSSOP-20",
    Kind = "TSSOP",
    PinsPerSide = 10,
    D = Dim.Range(6.40, 6.60, 6.50),
    E1 = Dim.Range(4.30, 4.50, 4.40),
    E = Dim.Range(6.20, 6.60, 6.40),
    A = Dim.Range(1.00, 1.20, 1.10),
    A1 = Dim.Range(0.05, 0.15, 0.10),
    Pitch = 0.65,
    LeadWidth = Dim.Range(0.19, 0.30, 0.245),
    LeadThickness = Dim.Range(0.09, 0.20, 0.15),
    L = Dim.Range(0.45, 0.75, 0.60),
    Form = LeadForm.GullWing,
    Draft = 12,
    ExitHeight = 0.50,
    TopRound = 0.08,
    BottomRound = 0.04,
    CornerRadius = 0,
    BendRadius = 0.15,
    Pin1 = Pin1Mark.Dimple,
    Pin1Diameter = 0.60,
};
ComponentModel model = tssop.Build();
```

## Not yet inputtable

- Bevels on edges other than pin 1's top edge (that one is [`Pin1Bevel`](dual-row-packages.md#a-bevelled-pin-1-edge)).
- Every lead shares one foot length L.
