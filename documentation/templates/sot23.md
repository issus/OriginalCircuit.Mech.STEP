# SOT-23: `Sot23`

SOT-23 and its smaller relatives (SC-70, SC-88) with gull-wing leads: 3, 5, 6 or 8 leads, or
any arrangement through `Omit` or `Leads`. `Sot23` is a
[dual-row package](dual-row-packages.md). That document describes the shared parameters, the
lead shape and the ways of placing leads.

![A SOT-23-6 from six views](images/sot23-six.png)

## Defaults and its own parameter

| Property | Meaning | Default |
| --- | --- | --- |
| `Kind` | The family name: `"SOT-23"`, `"SC-70"`, … | `"SOT-23"` |
| `Form` | | `LeadForm.GullWing` |
| `Draft` | | 10° |
| `Pin1` | | `Pin1Mark.Dimple` where the leads alone do not show pin 1 (see below); otherwise `Pin1Mark.None` |
| `Name` | | `{Kind}-{pins}` |

Every other parameter is as in the [shared table](dual-row-packages.md#shared-parameters).

## Presets

| Call | Gives |
| --- | --- |
| `Sot23.Standard(3)` | TO-236AB: pins 1 and 2 on the left, 3 on the right; 1.30 body, 2.40 span |
| `Sot23.Standard(5)`, `Sot23.Standard(6)` | MO-178: 1.60 body, 2.80 span, 0.95 pitch. With 5, the middle place on the right is empty. |
| `Sot23.Standard(8)` | MO-178 BA: 0.65 pitch |
| `Sot23.Sc70(3/5/6)` | MO-203: 1.25 × 2.00 body, 2.10 span, 0.65 pitch |

The three-lead SOT-23 is a six-place body with places 2, 4 and 6 omitted. That leaves pins 1
and 2 on the left and pin 3 opposite, in the middle of the right side.

## Pin-1 mark

A SOT-23-3 or -5 shows which end pin 1 is at by its leads alone. Six or eight leads, or four
equal ones, look the same turned half a turn, so the moulding carries a pin-1 mark. `Sot23`
puts a dimple in the pin-1 corner by default wherever every lead has a twin of the same width
opposite it. Set `Pin1` to choose the mark (a printed `Dot`, say) or to leave it off.

## Full parameter set

<!-- example: Sot23Six -->
```csharp
var sot = new Sot23
{
    Name = "SOT-23-6",
    Kind = "SOT-23",
    PinsPerSide = 3,
    D = Dim.Range(2.75, 3.05, 2.90),
    E1 = Dim.Range(1.45, 1.75, 1.60),
    E = Dim.Range(2.60, 3.00, 2.80),
    A = Dim.Range(0.90, 1.45, 1.10),
    A1 = Dim.Range(0.00, 0.15, 0.05),
    Pitch = 0.95,
    LeadWidth = Dim.Range(0.30, 0.50, 0.40),
    LeadThickness = Dim.Range(0.08, 0.22, 0.15),
    L = Dim.Range(0.30, 0.60, 0.45),
    Form = LeadForm.GullWing,
    Draft = 10,
    ExitHeight = 0.45,
    TopRound = 0.06,
    BottomRound = 0.03,
    CornerRadius = 0,
    BendRadius = 0.12,
    Pin1 = Pin1Mark.Dot,
    Pin1Diameter = 0.30,
};
ComponentModel model = sot.Build();
```

## Not yet inputtable

- Every lead shares one foot length L.
