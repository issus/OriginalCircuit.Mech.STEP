# Dual-row packages: `DualRowPackage`

`DualRowPackage` is the base of six templates with leads along the left and right sides of a
moulded body:

| Template | Document | Lead form |
| --- | --- | --- |
| `Soic` | [SOIC](soic.md) | Gull-wing, 1.27 pitch |
| `Sop` | [SOP family](sop.md) | Gull-wing (TSSOP, MSOP, SSOP, TSOP) |
| `Sot23` | [SOT-23](sot23.md) | Gull-wing |
| `Soj` | [SOJ, below](#soj-j-lead-packages) | J-bend, 1.27 pitch |
| `Cfp` | [Ceramic flatpacks, below](#ceramic-flatpacks-straight-leads) | Straight, in the air (or formed gull-wing) |
| `SotFlatLead` | [Flat-lead SOT](sot-flat-lead.md) | Flat |
| `Sot143` | [SOT-143](sot143.md) | Gull-wing, wide pin 1 |
| `Sot223` | [SOT-223](sot223.md) | Gull-wing, with a tab lead |

This document covers the parameters they share and the three ways of placing leads. Each
template's own document lists its defaults and gives a complete example.

## Orientation and numbering

The rows run along Y (IPC-7351 zero orientation). E1 and E run across the rows (X), and D runs
along them (Y). Pin 1 is at the top of the left side. Pins are numbered down the left, then up
the right. The envelope spans E along X, D (or the outermost lead, if wider) along Y, and A in
height.

| Body | Contents |
| --- | --- |
| `body` | The moulding |
| `pin1` … `pinN` | The leads |
| `pad` | The exposed pad, if there is one |
| `top pad` | Exposed metal on the top, if any; with more than one, `top pad 1`, `top pad 2`, … |
| `comb {a}-{b}` | A lead comb's piece in the gap between leads a and b, if any |

## Shared parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `D` | D | Body length along the rows (Y) | Required |
| `E1` | E1 | Body width across the rows (X), at the parting line | Required |
| `E` | E | Overall span from lead tip to lead tip (X) | Required |
| `A` | A | Seated height: the top of the body above the seating plane | Required |
| `A1` | A1 | Standoff: the seating plane to the body's underside | Gull-wing 0.1; flat 0 |
| `Pitch` | e | Lead pitch | Required with `PinsPerSide` |
| `LeadWidth` | b | Lead width | Required |
| `LeadThickness` | c | Lead thickness | Required |
| `L` | L | Gull-wing: JEDEC's L, from the tip to where the lead's underside crosses the 0.25 gauge plane. Flat: how far the lead runs in under the body (at most E1/4); the lead runs from there out to E/2. | Required |
| `PinsPerSide` | | Lead places on each side | Required unless `Leads` is given |
| `Omit` | | Places left empty (see below) | None |
| `PinWidths` | | Lead widths that differ from `LeadWidth`, by pin number | None |
| `NumberByPlace` | | Leads keep their places' numbers when places are omitted (not with `Leads`) | `false`: numbered in order |
| `Leads` | | Every lead placed explicitly (see below) | None |
| `Form` | | `LeadForm.GullWing`, `Flat`, `JBend` (SOJ), `FormedUnder` (low-standoff TSOC) or `Straight` (flatpacks), see below | Per template |
| `Draft` | | Draft of the body's sides, degrees, both ways from the parting line; with `DraftBelow`, above it | Per template |
| `DraftBelow` | | Draft of the body's sides below the parting line, degrees, where it differs from above | `Draft` |
| `ExitHeight` | | Height of the parting line, where gull-wing leads leave the body (their centre line). Ignored for flat leads. | A1 + 0.4 (A − A1) |
| `TopRound` | | Radius rounding the body's top perimeter | min(0.1, 0.05 × min(E1, D, 2 (A − A1))); with rounded corners, at most a third of their radius at the top, and 0 if that is under 0.01 |
| `BottomRound` | | Radius rounding the body's bottom perimeter | Gull-wing half the top round; flat 0 |
| `CornerRadius` | | Radius of the body's corners seen from above, at the parting line. The draft takes it in with the sides, so it must be more than the draft's inset at the top and bottom. | 0 (square) |
| `BendRadius` | | Gull-wing bend radius, to the lead's centre line | max(c, 0.1) |
| `ShoulderWidth` | b1 | Gull-wing: the lead's width from the body down to its lower bend, where it narrows to b. J-bend: down to the body's underside. | b |
| `JSpan` | | J-bend: the spacing of the J curls' inner legs, centre line to centre line | E − c − 1.6 (curls 0.4 in radius) |
| `LeadAngle` | | Gull-wing: the angle the lead's drop makes with the board, degrees, 20 to 90 | 80, steepening to 90 on small parts |
| `D2` | D2 | Exposed pad length (Y), given together with `E2` | No pad |
| `E2` | E2 | Exposed pad width (X) | No pad |
| `PadX`, `PadY` | | The pad's centre, from the body's centre | 0, 0: centred |
| `PadJoins` | | Flat leads only: the leads, by pin number, that are one piece with the pad | None |
| `LeadCombs` | | Flat leads only: bars joining neighbouring leads, outside the body or under it, each a `LeadComb(Pins, Length) { SlotLength }` (see [TOLL](sot-flat-lead.md#toll-a-source-comb-and-a-long-drain)) | None |
| `PadStandoff` | | Height of the pads' underside above the seating plane | A1: flush with the moulding |
| `Pads` | | Exposed pads placed one by one, each a `FlatLeadPad(X, Y, Width, Length) { Joins, Tabs }`, instead of `D2`, `E2`, `PadX`, `PadY` and `PadJoins` (see [TO-277A](sot-flat-lead.md#to-277a-several-pads-and-tie-bar-ears)) | None |
| `Pin1` | | `Pin1Mark.None`, `Dimple`, `Dot`, `Square` or `Band` | Per template |
| `Pin1Diameter` | | Diameter of the pin-1 mark | min(0.8, 0.3 × min(E1, D)) |
| `Pin1At` | | The centre of a dot, dimple or square pin-1 mark on the top, from the body's centre (top view). It must keep as far in from the top's edges (inside the drafted sides, the round and any bevel) as the corner mark does, and clear of top pads. | In the corner over pin 1 |
| `Pin1BandWidth` | | With `Pin1Mark.Band`: the band's width across the end it marks | 0.15 × E1 (or D, if pin 1's lead is on the top or bottom) |
| `Pin1BandOffset` | | With `Pin1Mark.Band`: the gap from the edge of the top's flat at pin 1's end to the band's near edge | min(0.1, 0.05 × E1) |
| `Pin1Bevel` | | A 45° bevel along the top edge on pin 1's side, this far in across the top (see below) | None |
| `NotchDiameter` | | A half-round notch in the top at pin 1's end, this across (see below) | None |
| `NotchDepth` | | The notch's depth below the top | min(0.5, 0.25 × (A − parting line)) |
| `TopPads` | | Exposed metal on the top, each a `TopPad(X, Y, Width, Length) { CornerRadius }` (see below) | None |
| `TopPadThickness` | | How deep the top pads are set into the moulding | min(0.1, A/4) |
| `TopPadProtrusion` | | How far the top pads stand above the top; the envelope grows by it | 0: flush |
| `Name` | | The part name | Per template |

### How a gull-wing lead is shaped

The lead leaves the body level at `ExitHeight`. It runs out clear of the body's side (by half
its thickness, at least 0.05), then bends down, runs straight, and bends back level into the
foot. Its tip is at E/2 and its underside on the seating plane. L is measured to the gauge
plane, so the flat foot is shorter than L by the part of the lower bend below 0.25. Any room
left in E − E1 becomes a level shoulder before the first bend.

The bends are 80° where there is room. On small packages they steepen to 90° and tighten.
Then the clearance narrows, down to the bend starting right at the body's side. The bend's inner
face never comes back into the body, so that is safe. Only after that is the foot shortened,
and the report warns when that happens, giving the bend and the room it had. Small SOTs such as
SC-70 (onsemi case 419) keep their drawn L this way.

### Wide shoulders and sloped drops

Some leads are wide where they leave the body and narrow at the foot, as on Coto's reed relays
(1.2 wide at the body, 0.5 at the foot). `ShoulderWidth` gives the width from inside the body,
through the upper bend and down the drop, to the start of the lower bend, where the lead narrows
to b for the bend and the foot. It must be no narrower than the leads and narrower than their
pitch.

<!-- example: CotoRelay -->
```csharp
// A Coto-style reed relay: leads 1.2 wide where they leave the body, narrowing to a 0.5
// foot; the moulding drafted 10° above the leads and 2° below.
Soic relay = Soic.Narrow(8) with
{
    D = 9.6, E1 = 6.4, E = 9.4, A = 3.6, A1 = 0.2,
    Pitch = 2.54, LeadWidth = 0.5, ShoulderWidth = 1.2, LeadThickness = 0.25, L = 0.8,
    ExitHeight = 1.3, Draft = 10, DraftBelow = 2,
};
ComponentModel model = relay.Build();
```

![A Coto-style relay with wide lead shoulders, from six views](images/relay-wide-shoulders.png)

Other leads slope out from the body rather than bending straight down, as on Toshiba's LF4 lead
form. `LeadAngle` sets the angle the drop makes with the board, in place of the usual 80°. The
bends keep that angle and only tighten to fit; any room left in E − E1 is a level shoulder
before the drop. A shallow angle needs room: the drop runs out about (exit height) ÷ tan(angle).

<!-- example: SlopedLeadCoupler -->
```csharp
// A four-pin photocoupler with Toshiba's LF4 lead form: the leads drop at 45° from the
// body's side to the foot, rather than bending straight down.
Soic coupler = Soic.Narrow(8) with
{
    PinsPerSide = 2, D = 4.58, E1 = 6.4, E = 11.0, A = 3.8, A1 = 0.2,
    Pitch = 2.54, LeadWidth = 0.5, ShoulderWidth = 1.2, LeadThickness = 0.25, L = 0.6,
    ExitHeight = 1.9, LeadAngle = 45,
};
ComponentModel model = coupler.Build();
```

![A photocoupler whose leads slope out at 45°, from six views](images/coupler-sloped-leads.png)

### Different drafts above and below the leads

Some mouldings are drafted steeply above the parting line and almost straight below it, as on
Coto's relays (10° above, 2° below). `DraftBelow` gives the draft below the parting line, and
`Draft` is then the draft above it. The body is two drafted blocks that meet at the parting
line, where both have the outline E1 × D. A corner radius must then be more than each draft
takes the sides in, at the top and the bottom.

## SOJ: J-lead packages

`Soj` has J-bend leads. Each comes out of the side at the parting line and bends down with its
outer face at E/2. It runs down to the board, curls in under the body through half a turn, and
rises as the J's inner leg to 0.05 below the body's underside. The curl's radius comes from E
and `JSpan`, the spacing of the inner legs. On drawings that call the overall span E2 and the
inner legs' spacing E, give E2 as `E` and E as `JSpan`. L is not used.

`ShoulderWidth` (B or b1 on drawings) gives the lead its width from the body down to the body's
underside, where it narrows to b. Each terminal's seating contact is a strip under the curl,
where the lead comes within 0.05 of the board. `BendRadius` is the bend at the top, tightened
if needed so the bend starts outside the body. The leads run along the left and right sides only.

`Soj.Standard(pins)` (300 mil: 20, 24, 26, 28 or 32 leads) and `Soj.Wide(pins)` (400 mil: 32,
36, 40, 42 or 44) give typical memory-maker dimensions, D being the leads' run plus 0.64. Check
them against the part's drawing.

![Alliance's SOJ-28 from six views](images/soj28.png)

<!-- example: AllianceSoj28 -->
```csharp
// Alliance's 28-pin SOJ (300 mil) from its drawing, in inches converted: E2 over the leads
// is the template's E, and the drawing's E (between the J's inner legs) its JSpan.
Soj soj = Soj.Standard(28) with
{
    D = Dim.Range(18.29, 18.54), E1 = Dim.Range(7.49, 7.75), E = Dim.Range(8.38, 8.64), JSpan = Dim.Range(6.48, 6.99),
    A = Dim.Range(3.25, 3.76), A1 = 0.97, LeadWidth = Dim.Range(0.41, 0.51), ShoulderWidth = Dim.Range(0.66, 0.81),
    LeadThickness = Dim.Range(0.18, 0.25),
};
ComponentModel model = soj.Build();
```

### Formed-under leads

Low-standoff packages such as Maxim's TSOC have leads formed under the body without a J's curl:
`Form = LeadForm.FormedUnder`. Each lead leaves the side level at `ExitHeight` (its centre
line) and bends down with its outer face at E/2. It runs down the outside and bends in under
the body to a flat foot on the board, L long from the lead's outer face. Both bends take
`BendRadius` on the centre line, tightened if needed so the top bend starts outside the body.
The foot's underside is the terminal's seating contact. A1 defaults to c + 0.05, clear of the
feet, and must be above c when the feet reach under the body. `ShoulderWidth` and `JSpan` are
not used. The leads run along the left and right sides only.

![ADI (Maxim)'s TSOC-6 with formed-under leads, from six views](images/tsoc6-formed-under.png)

<!-- example: MaximTsoc6 -->
```csharp
// ADI (Maxim) 6L TSOC, 21-0382 Rev E variation A: the leads leave the sides level, bend
// down at the 4.29 span and in under the body to 0.81 feet. The lead's top leaves the
// body 1.016 up (0.889-1.143), so its centre line 0.09 lower.
Soj tsoc = new Soj
{
    Form = LeadForm.FormedUnder, PinsPerSide = 3, Pitch = 1.27,
    D = 3.94, E1 = 3.76, A = 1.40, E = 4.29, L = 0.81, LeadWidth = 0.43, LeadThickness = 0.18,
    A1 = 0.192, ExitHeight = 0.926, BendRadius = 0.20, CornerRadius = 0.25,
};
ComponentModel model = tsoc.Build();
```

## Ceramic flatpacks: straight leads

`Cfp` is a ceramic flatpack as supplied. Its leads run straight and level out of the sides at
`ExitHeight`, in the air, to the tips at E/2, and the body sits on the seating plane. This is the
`LeadForm.Straight` form, which any dual-row template can take. L and `ShoulderWidth` are not
used. The terminals are not seated; each one's contact is its lead's underside, at the lead's
own height. The body is pressed square, with no draft and unrounded edges by default.

`Cfp.W14()` is TI's 14-lead "W" (4040180, MIL-STD-1835 GDFP1-F14). The pin-1 end is marked by a
half-round notch in the cap.

![TI's CFP-14 W with straight leads, from six views](images/cfp14-straight.png)

<!-- example: TiCfpW14 -->
```csharp
// TI's 14-lead ceramic flatpack "W" (4040180) as supplied: the leads straight out of the
// sides in the air, 1.27 apart, the pin-1 end marked by a notch in the cap.
Cfp cfp = Cfp.W14();
ComponentModel model = cfp.Build();
```

The user forms the leads down to the board before soldering. For the part as mounted, set
`Form = LeadForm.GullWing` with the formed span as E and the foot as L:

<!-- example: FormedCfpW14 -->
```csharp
// The same flatpack with its leads formed down to the board: a 10.0 span and 0.8 feet.
Cfp cfp = Cfp.W14() with { Form = LeadForm.GullWing, E = 10.0, L = 0.8 };
ComponentModel model = cfp.Build();
```

## Placing the leads

**Places at a pitch.** `PinsPerSide` places at `Pitch` on each side, centred on the body.

**Omitted places.** `Omit` lists places to leave empty. Places are numbered as though every one
were filled: 1 at the top of the left side, down the left, then up the right. The leads that
remain are numbered in order.

<!-- example: OmittedPlaces -->
```csharp
// A four-lead SOT-23: six places, the middle one on each side left empty.
// Places count 1-3 down the left and 4-6 up the right; the leads left are pins 1-4.
Sot23 sot = Sot23.Standard(6) with { Name = "SOT-23-4", Omit = [2, 5] };
ComponentModel model = sot.Build();
```

**Numbering by place.** Some drawings keep the place numbers where places are empty: Broadcom's
ASSR-601J is an SO-16 with twelve leads, pins 1 to 10, 15 and 16. Set `NumberByPlace` and each lead
takes its place's number. Pin 1 stays at place 1; if place 1 is empty, the first filled place leads.
Everything that names leads by number then uses these numbers: `PinWidths`, `PadJoins` and a pad's
`Joins`, and `LeadCombs`. An exposed pad's terminal follows the highest pin number. Leads placed
with `Leads` are always numbered in order, so `NumberByPlace` is refused with them.

<!-- example: NumberedByPlace -->
```csharp
// An SO-16 with places 11 to 14 empty (as Broadcom's ASSR-601J): the twelve leads keep their
// places' numbers, 1 to 10, 15 and 16, and pin 15 is wider.
Soic so = Soic.Wide(16) with
{
    Omit = [11, 12, 13, 14],
    NumberByPlace = true,
    PinWidths = new Dictionary<int, Dim> { [15] = 0.60 },
};
ComponentModel model = so.Build();
```

**Wider leads.** `PinWidths` gives a different width to particular pins, by pin number (after
omission, or by place with `NumberByPlace`).

<!-- example: WiderPins -->
```csharp
// An SOIC-8 whose pins 4 and 5 are wider (a fused ground lead), by pin number.
Soic soic = Soic.Narrow(8) with { PinWidths = new Dictionary<int, Dim> { [4] = 0.60, [5] = 0.60 } };
ComponentModel model = soic.Build();
```

**Explicit leads.** `Leads` places every lead, in pin order, and overrides `PinsPerSide` and
`Omit`. Each `LeadPlacement` gives a side (`PackageSide.Left` or `Right`), an offset along Y
from the body's centre line, and optionally its own width. Flat leads can also take their own
`StandOut` and `L` (see [unequal stand-outs](sot-flat-lead.md#unequal-stand-outs)).

<!-- example: ExplicitLeads -->
```csharp
// SOT-723: pins 1 and 2 on the left, 0.80 apart; pin 3 opposite them, 0.32 wide.
// Offsets are along Y from the body's centre line; a width overrides LeadWidth.
SotFlatLead sot = SotFlatLead.Sot723() with
{
    Leads =
    [
        new LeadPlacement(PackageSide.Left, 0.40),
        new LeadPlacement(PackageSide.Left, -0.40),
        new LeadPlacement(PackageSide.Right, 0, 0.32),
    ],
};
ComponentModel model = sot.Build();
```

## Exposed pads

Power packages (TI PowerPAD HSOIC, HTSSOP and MSOP-PowerPAD, EPAD SO-8, PSOP-8) show the lead
frame's paddle through the underside of an ordinary small-outline body. Give its size as `D2`
along the rows and `E2` across them. It is centred on the body unless `PadX` and `PadY` place
its centre elsewhere. It is numbered one past the
last lead, with function `"pad"`, and the default name gains `-EP`.

The pad is usually flush with the moulding's underside, A1 above the seating plane, so it does
not touch the plane: its terminal is not seated. Where the drawing has it stand proud, down to
the seating plane, set `PadStandoff` to the height of its underside (0 on the plane). The pad
reaches 0.1 into the moulding, or less where the leads leave the body lower.

<!-- example: ProudPadSop -->
```csharp
// A TSSOP-20 with a 4.2 x 3.0 exposed pad that stands proud of the moulding, down on the
// seating plane.
Sop sop = Sop.Tssop(20) with { Kind = "HTSSOP", D2 = 4.2, E2 = 3.0, PadStandoff = 0 };
ComponentModel model = sop.Build();
```

### A pad that is one piece with a lead

In flat-lead power packages, such as Diodes PowerDI5 and PowerDI-123, Nexperia CFP3 and CFP5,
and Vishay SlimSMA, the pad is usually off-centre and runs out as one of the leads. List
those leads, by pin number, in `PadJoins`. The pad must reach each of them: its edge on or
past the lead's inner end, and across the lead's width. Where the pad is drawn over a joined
lead, it is cut back to the lead. The pad and the lead stay separate bodies, so each keeps
its own contact and terminal number, as with
[`FlatNoLeadPad.Joins`](flat-no-lead.md). The pad must stay clear of every lead it does not join.

![A PowerDI5 from underneath: the exposed pad meets the right-hand tab](images/powerdi5.png)

<!-- example: PowerDi5 -->
```csharp
// Diodes' PowerDI5: two leads on the left, a wide tab on the right, and an off-centre
// exposed pad that is one piece with the tab. The drawing's L (0.85) is measured from the
// lead's tip; 0.57 of that stands out, so each lead runs 0.28 in under the moulding.
var pdi = new SotFlatLead
{
    Kind = "PowerDI5",
    Leads = [new(PackageSide.Left, 0.92), new(PackageSide.Left, -0.92), new(PackageSide.Right, 0, 1.78)],
    D = 3.966, E1 = 5.37, E = 6.51, A = 1.10, Draft = 10,
    Pitch = 1.84, LeadWidth = 0.89, LeadThickness = 0.381, L = 0.28,
    E2 = 3.55, D2 = 3.05, PadX = 0.63, PadJoins = [3],
};
ComponentModel model = pdi.Build();
```

### Pads placed one by one

`Pads` lists the exposed pads instead, for parts with more than one, or with lead-frame ears
showing past the moulding. Each `FlatLeadPad(X, Y, Width, Length)` is a rectangle centred from
the body's centre. Its `Joins` are the leads it is one piece with, as with `PadJoins`. Its
`Tabs` are `FlatNoLeadTab(X, Y, Width, Length)` rectangles one piece with it, each meeting the
pad or an earlier tab.

A listed pad, or a tab of one, may run out past the moulding's outline, on the long sides or
the ends, short of the lead tips. Outside the moulding it is bare lead frame at the pad's level
and thickness, standing out of the side wall. The envelope grows in Y to take it in. Each pad
must lie at least partly under the moulding, and must stay clear of every lead it does not
join.

Pads that touch or overlap are one piece of lead frame and are joined into one body. Each
piece is a body `pad`, or `pad 1`, `pad 2`, … when there are several, and a terminal of
function `"pad"`, numbered after the leads in the order of each piece's first pad.

## Exposed metal on the top

`TopPads` sets exposed metal into the top, as on [flat no-lead packages](flat-no-lead.md#exposed-metal-on-the-top).
Each pad must lie on the top's flat, inside the drafted sides and the top round, and be set in
less than the moulding's height above the leads.

## A bevelled pin-1 edge

NXP marks pin 1 on its SO packages (SOT96-1, SOT108-1) and on many MS-012 drawings
with a bevel instead of a dot. `Pin1Bevel` cuts a 45° bevel along the whole top edge on pin 1's
side (−X), `Pin1Bevel` in across the top from where the top and the drafted side would meet.
Because the body's ends are drafted, the bevel runs out on them a little short of D. It
combines with `Pin1`, for parts that have both a bevel and a dot. The dot then moves in across
the top by the bevel, so it stays on the flat.

![An SO8 with a bevelled pin-1 edge and no dot, from six views](images/so8-pin1-bevel.png)

<!-- example: BevelledSo8 -->
```csharp
// NXP's SO8 (SOT96-1): pin 1 marked by a 0.25 bevel along the top edge over pins 1-4,
// with no dot.
Soic soic = Soic.Narrow(8) with { Pin1Bevel = 0.25, Pin1 = Pin1Mark.None };
ComponentModel model = soic.Build();
```

## A notched pin-1 end

Some wide SOICs, such as Allegro's MA and LA packages, mark pin 1 as a DIP does, with a
half-round notch in the end of the top. `NotchDiameter` cuts one at the end nearer pin 1: the
+Y end for leads on the left and right, centred on the end's edge at the parting line, so the
draft makes it a little narrower on the top. It is `NotchDepth` deep, by default min(0.5, a
quarter of the body above the parting line), and its rim is rounded with the top. It combines
with `Pin1`, but a dot or dimple must keep clear of it.

![An SOIC-16W with a notched pin-1 end and no dot, from six views](images/soic16w-pin1-notch.png)

<!-- example: NotchedSoic16W -->
```csharp
// Allegro's SOIC-16W (MA/LA package): pin 1 marked by an R0.76 half-round notch in the
// end over pin 1, with no dot.
Soic soic = Soic.Wide(16) with { NotchDiameter = 1.52, Pin1 = Pin1Mark.None };
ComponentModel model = soic.Build();
```

`Pin1 = Pin1Mark.Band` marks pin 1 with a band across the whole of the top's flat, at the end
over pin 1's lead, as on two-terminal diodes. The flat is inside the drafted sides and the top
round. The band is `Pin1BandWidth` wide, `Pin1BandOffset` in from the flat's edge (by default
min(0.1, 0.05 × E1)), and moved in by any `Pin1Bevel`. It is printed in the palette's `Marking` colour, as a body face named
`pin-1 band`.

## What the build rejects

- A `CornerRadius` no more than the draft takes the sides in at the top or bottom, (A − parting line) × tan(draft) or (parting line − A1) × tan(draft): the corners would turn sharp part way up, which the drafted outline cannot do. The message gives the least radius.
- A `Pin1At` nearer the top's edges than the corner mark, over a top pad, or with a band or no mark.
- A pin-1 notch half the body's width across its end or more, as deep as the body above the
  parting line, over a top pad, or meeting the pin-1 mark or band; a `NotchDepth` with no
  `NotchDiameter`.
- A pin-1 band that reaches past the middle of the top's flat, has no width, has a negative
  offset, or lies under a top pad, or a `Pin1BandWidth` or `Pin1BandOffset` without
  `Pin1Mark.Band`.
- A top pad off the top's flat, overlapping another, or set in as deep as the leads.
- A lead's own `StandOut` or `L` on gull-wing leads, or a negative stand-out.
- A lead comb on gull-wing leads, joining fewer than two leads, leads on both sides, a lead that
  does not exist, a lead with its own `StandOut` or `L`, or running across a lead it does not
  join; reaching as far as the leads' tips;
  with a `SlotLength`, slots that end beyond the leads' inner ends or a comb running past them;
  without one, no `Length`; or running into the exposed pad.
- E not larger than E1.
- Straight leads that leave the body's side above its top or below its underside, or with a
  `ShoulderWidth`.
- J-bend leads on the top or bottom side; a J curl reaching within 0.05 of the body's underside;
  inner legs (`JSpan`) that leave the curl less than the lead thickness; or a bend that cannot
  start outside the body. `JSpan` on other leads.
- Leads on the top or bottom side.
- Neither `PinsPerSide` nor `Leads`.
- A gull-wing lead too long to fit: its foot shortened below half of what it needs.
- The one pad of `D2` and `E2` not wholly inside the body, a pad with its underside below the
  seating plane or above the moulding's, or `D2` without `E2`.
- `Pads` given with `D2`, `E2`, `PadX`, `PadY` or `PadJoins`. A listed pad with no size, a tab
  with no size or not meeting the pad or an earlier tab, a pad reaching past the lead tips or
  not under the moulding at all, or pads that come within 0.0001 of each other without
  meeting.
- An exposed pad that overlaps or touches a lead it does not join (with flat leads, a lead's
  footprint runs from its inner end out to its tip).
- `PadJoins` or `Joins` with gull-wing leads, naming a lead that does not exist, or naming a
  lead the pad does not reach.
- A pin-1 bevel that would reach down the side to the leads, or past the middle of the top.
