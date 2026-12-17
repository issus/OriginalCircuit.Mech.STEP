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

## TOLL: a source comb and a long drain

TOLL (TO-leadless) power MOSFETs have the gate and the source leads on one side. The source
leads are joined by a comb of lead frame along the body's edge. On the other side, the drain tab
runs a long way under the body. Give the comb as `LeadCombs`: each `LeadComb(Pins, Length)` joins
the listed leads, reaching `Length` out from the body's side and filling the gaps between them.
Each gap is a body `comb {a}-{b}`. The pieces are not terminals: each lead keeps its own contact.
Give the drain's long underside as an off-centre exposed pad joined to the tab with `PadJoins`.
Make the pad's width the drawing's tab length less the stand-out and L.

![A TOLL from underneath: the source comb on the left, the drain tab and pad on the right](images/toll.png)

<!-- example: Toll -->
```csharp
// A TOLL-style power MOSFET: a 9.90 x 10.38 body, the gate (pin 1) and seven source leads
// on the left at 1.20 pitch, the sources joined by a comb along the body's edge, and on the
// right the drain tab, one piece with a long exposed drain pad (6.95 of underside from its tip).
var toll = new SotFlatLead
{
    Name = "TOLL-8",
    Kind = "TOLL",
    Leads =
    [
        new(PackageSide.Left, 4.20), new(PackageSide.Left, 3.00), new(PackageSide.Left, 1.80), new(PackageSide.Left, 0.60),
        new(PackageSide.Left, -0.60), new(PackageSide.Left, -1.80), new(PackageSide.Left, -3.00), new(PackageSide.Left, -4.20),
        new(PackageSide.Right, 0, 8.00),
    ],
    D = Dim.Range(10.28, 10.48, 10.38),
    E1 = Dim.Range(9.80, 10.00, 9.90),
    E = Dim.Range(11.48, 11.88, 11.68),
    A = Dim.Range(2.20, 2.40, 2.30),
    A1 = 0,
    Pitch = 1.20,
    LeadWidth = 0.80,
    LeadThickness = 0.50,
    L = 0.30,
    Draft = 8,
    TopRound = 0.10,
    BottomRound = 0,
    CornerRadius = 0,
    LeadCombs = [new LeadComb([2, 3, 4, 5, 6, 7, 8], 0.45)],
    E2 = 5.76,
    D2 = 8.00,
    PadX = 1.77,
    PadY = 0,
    PadJoins = [9],
    Pin1 = Pin1Mark.Dot,
    Pin1Diameter = 0.80,
};
ComponentModel model = toll.Build();
```

Here the tab's underside runs 6.95 from its tip. That is 0.89 standing out, 0.30 of lead (L) and
5.76 of pad, so the pad's inner edge lands at x = 5.84 − 6.95.

### A comb under the moulding: HSOF

On Infineon's HSOF (PG-HSOF-8) the source comb lies under the body. Outside the moulding the
leads stay apart. The slots between them run L4 in from their tips, past the body's side, and
beyond the slots the comb joins them, exposed only on the underside. Give the slots' length as
the comb's `SlotLength`, measured from the leads' tips. The comb then fills the gaps from the
slots' ends inwards to the leads' inner ends, or by `Length` if given, and the moulding is cut
away round it. The slots must end on the leads: the leads run L in under the body, so lengthen L
for a comb further in. Flat leads' L is measured from the body's side, not the tip: where a
drawing gives the leads' underside length from their tips, pass that less the stand-out
(E − E1) / 2.

![An HSOF from underneath: the leads apart outside the body, joined under it](images/hsof.png)

<!-- example: HsofComb -->
```csharp
// An HSOF-style power MOSFET: the seven source leads stand out only 0.60, each 1.80 long
// from its tip, and stay apart for 1.15 from the tips. Beyond the slots the comb joins them
// under the moulding, exposed only on the underside. The drain pad joins the right tab.
var hsof = new SotFlatLead
{
    Name = "HSOF-8",
    Kind = "HSOF",
    Leads =
    [
        .. new[] { 4.20, 3.00, 1.80, 0.60, -0.60, -1.80, -3.00, -4.20 }.Select(y => new LeadPlacement(PackageSide.Left, y)),
        new(PackageSide.Right, 0, 8.00),
    ],
    D = 10.38,
    E1 = 9.90,
    E = 11.10,
    A = 2.30,
    Pitch = 1.20,
    LeadWidth = 0.80,
    LeadThickness = 0.50,
    L = 1.20,
    LeadCombs = [new LeadComb([2, 3, 4, 5, 6, 7, 8]) { SlotLength = 1.15 }],
    E2 = 6.75,
    D2 = 8.00,
    PadX = 0.375,
    PadY = 0,
    PadJoins = [9],
};
ComponentModel model = hsof.Build();
```

## TO-277A: several pads and tie-bar ears

Vishay's TO-277A (SMPC) has its cathode as a large exposed pad, one piece with the cathode lead.
A tie bar runs along the far end, one piece with the pad, and its ears come out through the
moulding's long sides. Give the pads one by one with `Pads` (see
[pads placed one by one](dual-row-packages.md#pads-placed-one-by-one)). The bar overlaps the
cathode pad, so the two are one body, `pad`, and one terminal.

![A TO-277A style rectifier, its tie-bar ears out through the long sides](images/smpc.png)

<!-- example: Smpc -->
```csharp
// A TO-277A (SMPC) style rectifier: two anode leads on the left, the cathode lead on the
// right. The cathode pad joins it; a tie bar along the far end is one piece with the pad,
// and its ears run out through the long sides past the moulding.
var smpc = new SotFlatLead
{
    Name = "TO-277A",
    Kind = "SMPC",
    Leads = [new(PackageSide.Left, 1.0), new(PackageSide.Left, -1.0), new(PackageSide.Right, 0, 3.0)],
    D = 6.0,
    E1 = 4.4,
    E = 4.8,
    A = 1.1,
    Pitch = 2.0,
    LeadWidth = 0.8,
    LeadThickness = 0.25,
    L = 0.6,
    Pads =
    [
        new FlatLeadPad(0.6, 0, 2.8, 4.6) { Joins = [3] },
        new FlatLeadPad(1.2, 0, 0.4, 5.6)
        {
            Tabs = [new FlatNoLeadTab(1.2, 2.95, 0.4, 0.3), new FlatNoLeadTab(1.2, -2.95, 0.4, 0.3)],
        },
    ],
};
ComponentModel model = smpc.Build();
```

## Unequal stand-outs

By default every lead's tip is at ±E/2 and every lead runs L in under the body. A lead placed
with `Leads` can set its own: `StandOut`, how far its tip stands out from the body's side (its
tip at E1/2 + `StandOut`), and `L`, how far it runs in under the body. The envelope reaches out to
the furthest tip on each side, and a pad joined to a lead may reach out as far as that lead's tip.
Combs join only leads of the package's own E and L.

![A TO-277-style diode whose anodes and cathode tab stand out unequally](images/unequal-stand-outs.png)

<!-- example: UnequalStandOuts -->
```csharp
// A TO-277-style power diode (E1 5.91, E 6.50, as onsemi's CASE 340BQ): the two anodes stand
// out 0.35, the wide cathode tab 0.25 and runs 1.4 in under the body. Its other sizes are illustrative.
var diode = new SotFlatLead
{
    Kind = "TO-277",
    D = 4.6, E1 = 5.91, E = 6.50, A = 1.1, LeadThickness = 0.25, L = 0.5, LeadWidth = 0.9,
    Leads =
    [
        new(PackageSide.Left, 1.0) { StandOut = 0.35 },
        new(PackageSide.Left, -1.0) { StandOut = 0.35 },
        new(PackageSide.Right, 0, 3.4) { StandOut = 0.25, L = 1.4 },
    ],
};
ComponentModel model = diode.Build();
```
