# Power tab packages: `PowerTabPackage`

Power packages with a heat-sink tab: DPAK (TO-252), D²PAK (TO-263), their multi-lead forms, and
LFPAK.
Gull-wing leads leave the body on the left. The metal tab lies on the seating plane under the
body and stands out of the right side. A lead can be cut to a stub, as the centre lead of the
three-lead forms is. The tab then takes that lead's number.

![A DPAK (TO-252-3) from six views](images/dpak.png)

## Orientation and terminals

The symbols follow the JEDEC drawings, which measure D in the lead direction. So D and H run
along X (leads on the left, tab on the right), and E runs across, along Y. The origin is the
body's centre. The lead places are numbered 1 from the top. A cut lead has no terminal. The tab
is the terminal named `TabPin`.

| Body | Contents |
| --- | --- |
| `body` | The moulding |
| `pin1`, `pin3`, … | The leads |
| `stub2` | A cut lead's stub (no terminal) |
| `tab` | The tab, whose whole underside is a contact |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Kind` | | The family name: `"TO-252"`, `"TO-263"` | `"TO-252"` |
| `Leads` | | The number of lead places | 3 |
| `CutLead` | | The place (1 at the top) whose lead is cut to a stub | None |
| `TabPin` | | The tab's terminal name | The cut lead's number, else one past the last lead |
| `D` | D | Body length from the lead side to the tab side (X) | Required |
| `E` | E | Body width along the row of leads (Y) | Required |
| `H` | H | Overall length from the lead tips to the tab's end (X) | Required |
| `A` | A | Height | Required |
| `Pitch` | e | Lead pitch | Required |
| `LeadWidth` | b | Lead width | Required |
| `LeadThickness` | c | Lead thickness | Required |
| `L` | L | JEDEC's L: from the tip to where the lead's underside crosses the 0.25 gauge plane | Required |
| `TabWidth` | b3 (E1) | The tab's width (Y) | Required |
| `TabThickness` | c2 | The tab's thickness | Required |
| `TabProtrusion` | L3 | How far the tab stands out of the body's right side (0 allowed) | Required |
| `TabLength` | D1 | Length of the tab's exposed underside, from its end inwards | L3 + 0.7 D |
| `TabPlateWidth` | | The tab plate's width out of the body and under it, where it is wider than its exposed underside (b3) | b3 |
| `TabEndWidth` | | Width of the tab's outer end: narrower than the plate, its corners are chamfered in to it | The plate's width (square) |
| `TabChamferAngle` | | Degrees between each corner chamfer and the tab's end (only with `TabEndWidth`) | 15 |
| `StubLength` | | How far a cut lead's stub stands out of the body | min(1.0, 0.3 × (H − D − L3)) |
| `ExitHeight` | | Height of the leads' centre line where they leave the body | max(0.4 A, c2 + c) |
| `BendRadius` | | Lead bend radius, to the centre line | c |
| `Draft` | | Draft of the body's sides, degrees | 7 |
| `TopRound` | | Radius rounding the body's top perimeter | min(0.2, 0.05 × min(D, A)) |
| `TabSlots` | | Slots through the tab, each a `TabSlot(X, Y, Width, Length) { CornerRadius }` (see [LFPAK](#lfpak-a-slotted-mounting-base)) | None |
| `Pin1` | | How pin 1 is marked on the top: `None`, `Dot`, `Square`, `Dimple`, … | None |
| `Pin1Diameter` | | The pin-1 mark's diameter | min(1.0, 0.15 × min(D, E)) |
| `Name` | | The part name | `{Kind}-{Leads}` |

The leads stand out of the body by H − D − L3. They have the gull-wing shape described under
[dual-row packages](dual-row-packages.md#how-a-gull-wing-lead-is-shaped).

## Presets

| Call | Gives |
| --- | --- |
| `PowerTabPackage.Dpak()` | TO-252AA: three places at 2.29, the centre cut, the tab pin 2. 6.10 × 6.54 body, 2.29 tall, 9.91 overall, a 5.21 tab standing out 1.02. |
| `PowerTabPackage.Dpak(5)` | TO-252AD: five leads at 1.14, the tab pin 6 |
| `PowerTabPackage.D2pak()` | TO-263AB: three places at 2.54, the centre cut, the tab pin 2. 9.15 × 10.16 body, 4.45 tall, 15.24 overall. |
| `PowerTabPackage.D2pak(5)`, `D2pak(7)` | TO-263BA/CA: five at 1.70 or seven at 1.27, all leads, the tab one past the last |

The D²PAK presets give the tab width and protrusion as `Dim.Assumed`, because the JEDEC drawing
leaves them to the manufacturer. Take them from the manufacturer's drawing.

## Full parameter set

<!-- example: Dpak -->
```csharp
var dpak = new PowerTabPackage
{
    Name = "TO-252-3",
    Kind = "TO-252",
    Leads = 3,
    CutLead = 2,
    TabPin = "2",
    D = Dim.Range(5.97, 6.22, 6.10),
    E = Dim.Range(6.35, 6.73, 6.54),
    H = Dim.Range(9.40, 10.41, 9.91),
    A = Dim.Range(2.18, 2.39, 2.29),
    Pitch = 2.29,
    LeadWidth = Dim.Range(0.64, 0.89, 0.76),
    LeadThickness = Dim.Range(0.46, 0.61, 0.51),
    L = Dim.Range(1.40, 1.78, 1.59),
    TabWidth = Dim.Range(4.95, 5.46, 5.21),
    TabThickness = Dim.Range(0.46, 0.61, 0.51),
    TabProtrusion = Dim.Range(0.89, 1.27, 1.02),
    TabLength = 5.30,
    StubLength = 0.80,
    ExitHeight = 1.02,
    BendRadius = 0.51,
    Draft = 7,
    TopRound = 0.11,
};
ComponentModel model = dpak.Build();
```

## A chamfered tab end

Some drawings (LTC's DD-Pak, for one) chamfer the tab's outer corners, narrowing it to
`TabEndWidth` at its end. `TabChamferAngle` is the angle between each chamfer and the end, as
those drawings give it (15° TYP), so each chamfer runs back (plate width − `TabEndWidth`) / 2 ·
tan(`TabChamferAngle`) from the end. That must be no further than the tab stands out of the
body (L3), so the chamfers stay outside the moulding.

![A five-lead D²PAK whose tab narrows to a chamfered end, from six views](images/d2pak5-chamfered-tab.png)

<!-- example: ChamferedTabD2pak -->
```csharp
// A five-lead D2PAK whose 8.0 wide tab narrows at 15 degrees to a 6.50 end, as on LTC's
// DD-Pak drawings.
PowerTabPackage ddpak = PowerTabPackage.D2pak(5) with
{
    TabEndWidth = 6.50,
    TabChamferAngle = 15,
};
ComponentModel model = ddpak.Build();
```

## A tab plate wider than its exposed underside

On some drawings (TI's KTT, LTC's DD-Pak) the tab plate is nearly as wide as the body where it
leaves the moulding, but only a narrower strip of its underside shows under the body. The
moulding covers the rest. Give that strip's width as `TabWidth` (b3) and the plate's as
`TabPlateWidth`. Under the body, the plate's sides beyond b3 are stepped up half its thickness
with the moulding below them. Out of the body, the plate is its full width and thickness. A
chamfered end narrows from the plate's width.

![A five-lead D²PAK whose wide tab plate shows only a strip under the body, from below](images/d2pak5-wide-plate.png)

<!-- example: WidePlateD2pak -->
```csharp
// A five-lead D2PAK whose tab plate is 9.80 wide out of the body, as on TI's KTT, but whose
// underside shows only 6.22 wide under it: the moulding covers the rest.
PowerTabPackage ktt = PowerTabPackage.D2pak(5) with
{
    TabWidth = 6.22,
    TabPlateWidth = 9.80,
    TabLength = 7.00,
};
ComponentModel model = ktt.Build();
```

## LFPAK: a slotted mounting base

Nexperia's LFPAK56 (SOT669, SOT1023) has a mounting base: the drain tab, flush with the
underside, wider out of the body than the strip it shows under it, and slotted across the body's
edge. Give the slots as `TabSlots`. Each `TabSlot(X, Y, Width, Length)` is a rectangle `Width`
along X and `Length` along Y, centred from the body's centre, its corners rounded by
`CornerRadius`. It cuts right through the tab. Under the body the moulding fills it, and outside
the body it is open. `Pin1` marks pin 1 on the top, near the top-left corner.

![An LFPAK56 from underneath: the slotted mounting base on the right](images/lfpak56.png)

<!-- example: Lfpak56 -->
```csharp
// Nexperia's LFPAK56 (SOT669): a 4.60 x 5.10 body 1.00 tall, four gull-wing leads at 1.27
// on the left, and the mounting base flush with the underside, 3.60 of it exposed and 4.015
// wide out of the body, slotted three times across the body's edge. A dimple marks pin 1.
var lfpak = new PowerTabPackage
{
    Name = "LFPAK56",
    Kind = "LFPAK56",
    Leads = 4,
    D = 4.60,
    E = 5.10,
    H = 6.05,
    A = Dim.Range(0.95, 1.10, 1.00),
    Pitch = 1.27,
    LeadWidth = 0.425,
    LeadThickness = 0.22,
    L = 0.60,
    ExitHeight = 0.61,
    BendRadius = 0.15,
    TabWidth = 3.60,
    TabPlateWidth = 4.015,
    TabThickness = 0.27,
    TabProtrusion = 0.40,
    TabLength = 3.70,
    TabSlots =
    [
        new TabSlot(2.12, 1.27, 0.56, 0.85) { CornerRadius = 0.15 },
        new TabSlot(2.12, 0, 0.56, 0.85) { CornerRadius = 0.15 },
        new TabSlot(2.12, -1.27, 0.56, 0.85) { CornerRadius = 0.15 },
    ],
    Draft = 5,
    TopRound = 0.10,
    Pin1 = Pin1Mark.Dimple,
    Pin1Diameter = 0.80,
};
ComponentModel model = lfpak.Build();
```

## What the build rejects

- A tab slot with no size, a corner radius over half its smaller side, or reaching off the tab.
- A pin-1 mark too big to fit on the top.

- A `CutLead` outside the lead places.
- Leads standing out (H − D − L3) no more than L, or a negative L3.
- Leads leaving the body below the tab's top (ExitHeight − c/2 must exceed c2) or above the
  body's top.
- A tab underside that does not end inside the body (L3 < D1 < D + L3).
- A tab plate narrower than b3 or wider than E.
- A tab end width of zero or wider than the plate, a chamfer angle without an end width or
  outside 0° to 90°, or chamfers that run back further than L3.

## Not yet inputtable

- No standoff A1: the tab's underside is the seating plane.
- No lead shoulder width b2.
- The tab is a slab, its end square or chamfered, its exposed underside a strip b3 wide under the
  body, cut only by rectangular slots: no other underside outline, notch or exposed top step.
