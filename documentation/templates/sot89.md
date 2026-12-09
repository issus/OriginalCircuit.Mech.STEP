# SOT-89: `Sot89`

SOT-89-style packages (JEDEC TO-243). Flat leads lie on the seating plane on the left. The
centre lead is wider and runs on under the body as a paddle, coming out of the right side as
the tab. The body sits on its leads. The tab and the centre lead are one terminal. SOT-89-5
adds two leads on the tab side, one either side of a narrower tab.

![A SOT-89 from six views](images/sot89.png)

## Orientation and terminals

The leads are on the left and the tab on the right (IPC-7351 zero orientation for tab
packages). The origin is the body's centre, so the part is not centred between the lead tips
and the tab's end. The leads are numbered from the top. The centre lead and the tab form one
T-shaped body. Leads on the tab side are numbered on anticlockwise: on a SOT-89-5, 4 at the
bottom right (opposite 3) and 5 at the top right (opposite 1).

| Body | Contents |
| --- | --- |
| `body` | The moulding |
| `pin1` … `pinN` | The leads; the centre one includes the paddle and the tab |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Leads` | | The number of leads on the lead side, odd: the centre one carries the tab | 3 |
| `TabSideLeads` | | Leads on the tab side: 0 or 2, at ±e, b wide, standing out L | 0 |
| `D` | D | Body length along the row of leads (Y) | Required |
| `E1` | E1 | Body width from the lead side to the tab side (X) | Required |
| `E` | E (HE) | Overall length from the lead tips to the tab's end (X) | Required |
| `A` | A | Height | Required |
| `Pitch` | e | Lead pitch | Required |
| `LeadWidth` | b | Width of the outer leads | Required |
| `CentreLeadWidth` | b1 | Width of the centre lead | Required |
| `TabWidth` | b2 (D1) | Width of the tab | Required |
| `LeadThickness` | c | Lead and tab thickness | Required |
| `L` | L | How far the leads stand out of the body | Required |
| `TabProtrusion` | | How far the tab stands out of the body, where it is cut short between tab-side leads | E − E1 − L, derived |
| `TabCornerRadius` | | Radius of the tab's outer corners in plan | Square |
| `LeadDepth` | | How far the leads and the paddle run in under the body from its lead side | E1 / 4 |
| `Draft` | | Draft of the body's sides, degrees | 8 |
| `TopRound` | | Radius rounding the body's top perimeter | min(0.1, 0.05 × min(E1, A)) |
| `Name` | | The part name | `SOT-89`, or `SOT-89-{leads}` counting both sides |

Unless `TabProtrusion` is given, the tab stands out E − E1 − L, and the report lists it as
derived. With tab-side leads, E is the span from the lead tips on one side to those on the
other.

## Presets

`Sot89.Standard()`: TO-243AA, 4.50 × 2.50 body, 1.50 tall, three leads at 1.50 standing out
1.00, 4.10 overall with a 1.73 wide tab.

## Full parameter set

<!-- example: Sot89 -->
```csharp
var sot = new Sot89
{
    Name = "SOT-89",
    Leads = 3,
    D = Dim.Range(4.40, 4.60, 4.50),
    E1 = Dim.Range(2.40, 2.60, 2.50),
    E = Dim.Range(3.94, 4.25, 4.10),
    A = Dim.Range(1.40, 1.60, 1.50),
    Pitch = 1.50,
    LeadWidth = Dim.Range(0.36, 0.48, 0.42),
    CentreLeadWidth = Dim.Range(0.44, 0.56, 0.50),
    TabWidth = Dim.Range(1.62, 1.83, 1.73),
    LeadThickness = Dim.Range(0.35, 0.44, 0.40),
    L = Dim.Range(0.89, 1.20, 1.00),
    LeadDepth = 0.65,
    Draft = 8,
    TopRound = 0.07,
};
ComponentModel model = sot.Build();
```

## Full parameter set: SOT-89-5

![A SOT-89-5 from six views](images/sot89-5.png)

<!-- example: Sot89Five -->
```csharp
// A SOT-89-5 at its drawing's typical sizes: leads 1-3 on the left, 4 and 5 either side
// of a narrower tab cut to a 0.59 stub with R0.2 corners.
var sot = new Sot89
{
    Name = "SOT-89-5",
    Leads = 3,
    TabSideLeads = 2,
    D = 4.50,
    E1 = 2.50,
    E = 4.10,
    A = 1.50,
    Pitch = 1.50,
    LeadWidth = 0.48,
    CentreLeadWidth = 0.56,
    TabWidth = 1.733,
    TabProtrusion = 0.59,
    TabCornerRadius = 0.20,
    LeadThickness = 0.38,
    L = 0.80,
    LeadDepth = 0.65,
    Draft = 8,
    TopRound = 0.07,
};
ComponentModel model = sot.Build();
```

## What the build rejects

- An even number of leads.
- E less than E1 + L.
- A tab narrower than the centre lead, or touching the outer leads or the tab-side leads
  (b2/2 + b/2 must be less than the pitch).
- `TabSideLeads` other than 0 or 2; a tab or tab-side leads standing out further than
  E − E1 − L.
- A tab corner radius of half the tab's width or more.
- Leads as thick as the body is tall.

## Not yet inputtable

- The outer leads and the centre lead stand out by the same L.
