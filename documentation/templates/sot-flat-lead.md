# Flat-lead SOT: `SotFlatLead`

Small-outline transistors whose flat leads lie on the seating plane: SOT-23F, SOT-563,
SOT-666, SOT-723, SC-89 and the like. The body sits on the seating plane with the leads cut
into its underside. `SotFlatLead` is a [dual-row package](dual-row-packages.md). That document
describes the shared parameters and the ways of placing leads.

![A SOT-563 from six views](images/sot563.png)

## Defaults and its own parameter

| Property | Meaning | Default |
| --- | --- | --- |
| `Kind` | The family name: `"SOT-563"`, `"SOT-23F"`, … | `"SOT-FL"` |
| `Form` | | `LeadForm.Flat` |
| `A1` | | 0: the body sits on the seating plane |
| `Draft` | | 8° |
| `BottomRound` | | 0: a square underside |
| `Pin1` | | `Pin1Mark.None` |
| `Name` | | `Kind`, or `SOT-FL-{pins}` if `Kind` is not set |

Each lead runs from L inside the body's side (at most E1/4) out to E/2. Its whole underside is
the terminal's contact. `ExitHeight` and `BendRadius` do not apply to flat leads.

Here L is how far a lead runs in under the moulding. Some drawings give L as the exposed length
from the lead's tip instead. For those, pass that length less the stand-out (E − E1)/2.

An off-centre exposed pad that is one piece with a lead, as on PowerDI5 or CFP5, is given with
`PadX`, `PadY` and `PadJoins`. See
[a pad that is one piece with a lead](dual-row-packages.md#a-pad-that-is-one-piece-with-a-lead).

## Presets

| Call | Gives |
| --- | --- |
| `SotFlatLead.Sot563()` | Six leads at 0.50, 1.60 × 1.20 body, 1.60 span, 0.55 tall |
| `SotFlatLead.Sot723()` | Three leads placed explicitly: pins 1 and 2 on the left 0.80 apart, pin 3 opposite and 0.32 wide |
| `SotFlatLead.Sot23F()` | Three leads on a SOT-23 footprint: 2.90 × 1.60 body, 2.80 span, 0.80 tall |

## Full parameter set

<!-- example: Sot563 -->
```csharp
var sot = new SotFlatLead
{
    Name = "SOT-563",
    Kind = "SOT-563",
    PinsPerSide = 3,
    D = Dim.Range(1.50, 1.70, 1.60),
    E1 = Dim.Range(1.10, 1.30, 1.20),
    E = Dim.Range(1.50, 1.70, 1.60),
    A = Dim.Range(0.50, 0.60, 0.55),
    A1 = 0,
    Pitch = 0.50,
    LeadWidth = Dim.Range(0.17, 0.27, 0.22),
    LeadThickness = Dim.Range(0.08, 0.18, 0.12),
    L = Dim.Range(0.10, 0.30, 0.20),
    Draft = 8,
    TopRound = 0.03,
    BottomRound = 0,
    CornerRadius = 0,
    Pin1 = Pin1Mark.Dot,
    Pin1Diameter = 0.25,
};
ComponentModel model = sot.Build();
```

## Not yet inputtable

- Every lead runs the same distance under the body.
