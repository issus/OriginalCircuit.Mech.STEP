# Radial electrolytic capacitors: `RadialCapacitor`

Through-hole radial aluminium electrolytic capacitors: a sleeved can with two leads out of its
base. The part can stand on the board, or lie on its side to the left or right of its holes
with its leads bent 90° down. Laying a tall capacitor down is a common way to save height, for
example under an enclosure lid.

Each part is built the way these capacitors are made:

- a printed **sleeve** over the can. It wraps round the rolled top edge and in under the base,
  has a rolled **sealing groove** near the base, and carries a light **polarity stripe** on the
  cathode side;
- an **aluminium top** inside the sleeve's top lip, with a **vent** score: a cross, Y or K;
- a **rubber seal** in the base, set in from the sleeve's bottom lip;
- two **leads** through the seal, straight down through the board, or bent down onto the holes
  when the part lies down.

![A 10 × 20 radial electrolytic standing, from six views](images/radial-vertical.png)

## Mounting and orientation

The origin is midway between the holes. Z = 0 is the top of the board: the body rests on it
(or stands `Standoff` above it), and the leads run on below it for `LeadProtrusion`. Pin 1 is
the anode (`"+"`), pin 2 the cathode (`"-"`).

| `Mounting` | Holes | Body |
| --- | --- | --- |
| `Vertical` (the default) | On the X axis, F apart (or `FormedPitch` apart, with formed leads): the anode (pin 1) at −X, the cathode at +X | Standing on its base, centred on the origin. The stripe faces +X. |
| `Right` | On the Y axis, F apart: the anode (pin 1) north (+Y), the cathode south | Lying along +X, its base `BendOffset` from the holes and its axis at the body's radius above the board. The stripe faces south. |
| `Left` | As `Right` | The mirror image of `Right`: lying along −X |

`Left` and `Right` are mirror images, not one part turned round: both keep the anode to the
north, so the body can go on either side of the same pair of holes. `Rotation` turns any of the
three in quarter turns from there.

```
        LEFT                      RIGHT

  ┌──────────┐ + o          o + ┌──────────┐
  │   body   │═══|          |═══│   body   │
  └──────────┘ - o          o - └──────────┘
```

| Body | Contents |
| --- | --- |
| `sleeve` | The sleeve, less the stripe |
| `stripe` | The polarity stripe: a sector of the sleeve on the cathode side (none with `StripeAngle = 0`) |
| `sleeve 2`, `stripe 2` | With `StripeBothSides`: the second stripe, over the anode, and the sleeve split into two halves between the stripes |
| `top` | The aluminium top, with the vent and any printed polarity mark |
| `seal` | The rubber seal |
| `pin1`, `pin2` | The leads: the anode and the cathode |

Colours come from the palette: `Sleeve`, `SleeveStripe`, `Aluminium` for the top, `CanMarking`
for the vent, `Rubber` for the seal and `Tin` for the leads.

### Terminals

A through-hole lead does not rest on the seating plane; it passes through it. Each terminal's
seating contact is therefore the lead's cross-section at Z = 0: a circle of ϕd (drawn as a
32-sided polygon) centred on its hole. A footprint generator can take the hole positions from
the terminals' positions and the wire size from their contacts.

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Mounting` | | `Vertical`, `Left` or `Right` | `Vertical` |
| `D` | ϕD | Body diameter, over the sleeve | Required |
| `L` | L | Body length, base to the top of the sleeve | Required |
| `F` | F | Lead pitch | Required |
| `LeadDiameter` | ϕd | Lead diameter | Required |
| `LeadProtrusion` | | How far the leads reach below the seating plane | 3.0 (a 1.6 board and 1.4 beyond) |
| `Standoff` | | Gap between the body and the board | 0; 2.5 with formed leads |
| `BendOffset` | | Lying mounts: from the holes' centres to the body's base | max(1.5, 3ϕd) |
| `BendRadius` | | Lying mounts and formed leads: the leads' bend radius, to the wire's centre line | ϕd |
| `FormedPitch` | | Standing mounts: the pitch the leads are formed to, the holes' spacing (see [Formed leads](#formed-leads)) | None: straight leads |
| `FormHeight` | | Formed leads: the height above the board where the joggle ends | Just under the base: `Standoff` less the joggle's drop |
| `JoggleAngle` | | Formed leads: the joggle's lean from vertical, degrees, at most 85 | 45, or steeper where 45 does not fit |
| `StripeAngle` | | Width of the polarity stripe round the sleeve, degrees (0 for none) | 70 |
| `StripeBothSides` | | Print a second stripe opposite the first, as bipolar parts are marked | `false` |
| `PolarityMark` | | `RadialPolarityMark.Stripe`, or `Top` for a can printed on its top instead | `Stripe` |
| `TopMarkInset` | | With `Top`: the distance of the mark's chord from the can's axis | 0.1 × the radius |
| `TopRound` | | Radius of the sleeve's rolled top edge | min(0.4, 0.08ϕD) |
| `TopRim` | | How far the sleeve's top lip reaches in from the outside | max(`TopRound` + 0.15, min(0.8, 0.1ϕD)) |
| `TopRecess` | | How far the aluminium top lies below the lip | min(0.3, 0.04L) |
| `BottomRound` | | Radius of the sleeve's bottom edge | min(0.3, 0.05ϕD) |
| `BottomRim` | | How far the sleeve's bottom lip reaches in from the outside | max(`BottomRound` + 0.1, min(0.6, 0.08ϕD)) |
| `SealRecess` | | How far the rubber seal lies inside the bottom lip | min(0.3, 0.04L) |
| `GrooveRadius` | | Radius of the rolled sealing groove (0 for none) | min(0.3, 0.04ϕD) |
| `GrooveHeight` | | Height of the groove's centre above the base | max(2 × `GrooveRadius` + `BottomRound` + 0.1, min(1.5, 0.2L)) |
| `Vent` | | The vent scored into the top: `VentShape.None`, `Cross`, `Y` or `K` (shaped as on [V-chips](aluminium-electrolytic.md#vents)) | `Cross` for ϕD of 6.3 and more, else `None` |
| `VentWidth` | | Width of the vent's arms | 0.03ϕD, 0.1 to 0.4 |
| `Name` | | The part name | IPC-7351 style: `CAPPRD{F}W{ϕd}D{ϕD}H{L}`, in hundredths, with `-L` or `-R` when lying, for example `CAPPRD250W50D630H1100-R`. With formed leads F is the formed pitch, followed by `-F` and the bulk pitch: `CAPPRD500W50D500H1100-F200` |

The body length is L whichever way the part is mounted: lying down, it reaches from
`BendOffset` to `BendOffset` + L along X and stands ϕD (plus any standoff) high.

Some cans, such as Rubycon's laminated-case radials, carry their polarity printed on the top
instead of a stripe. With `PolarityMark = RadialPolarityMark.Top` the sleeve is plain, and the
top is printed in the palette's `PolarityMark` colour (else `CanMarking`) beyond a chord
`TopMarkInset` from the axis, on the cathode's side: where the stripe would face. Within the
print the vent's score shows bare metal; outside it, it is printed dark.

## Formed leads

Makers sell the same can with its leads formed out to a wider pitch (Rubycon's "TA" forming,
for example), and the can stands above the board on the kinks. Set `FormedPitch` to the holes'
spacing on a standing part. The leads leave the seal at F, joggle across through two bends of
`BendRadius`, and run straight down through the holes. The joggle leans at 45°, or less where
the two bends alone cover the distance. Where a 45° joggle drops too far to fit between
`FormHeight` (or the board) and the base, it leans further, up to 85°, just far enough to fit,
and the report gives the angle as a derived value. `JoggleAngle` sets the lean outright. Forming in, to a pitch narrower than F, works the same
way.

By default the joggle sits just under the base, so the can rests on the kinks, and the can
stands 2.5 above the board. `FormHeight` moves the joggle down towards the board. The terminals
are at the formed pitch, where the holes are.

![A ϕ5 can with its leads formed out to 5.0 from six views](images/radial-formed.png)

<!-- example: FormedLeadElectrolytic -->
```csharp
// A ϕ5 can (bulk pitch 2.0) with its leads formed out to holes 5.0 apart, Rubycon TA style:
// the can rests on the kinks, 2.5 above the board.
RadialCapacitor formed = RadialCapacitor.Electrolytic(5, 11) with { FormedPitch = 5.0, Standoff = 2.5 };
ComponentModel model = formed.Build();
```

## Presets

`RadialCapacitor.Electrolytic(diameter, length, mounting)` builds a standard size with the usual
pitch and wire for its diameter. ϕD may be up to 0.5 over, and L up to 1.5 over (2.0 from 20
long). F is the basic pitch of the holes, so a maximum-material build keeps the holes where
they are and grows the can.

| ϕD | F | ϕd |
| --- | --- | --- |
| 4 | 1.5 | 0.45 |
| 5 | 2.0 | 0.5 |
| 6.3 | 2.5 | 0.5 |
| 8 | 3.5 | 0.6 |
| 10 | 5.0 | 0.6 |
| 12.5 | 5.0 | 0.6 |
| 16 | 7.5 | 0.8 |
| 18 | 7.5 | 0.8 |

![A 10 × 20 radial electrolytic lying to the left of its holes, from six views](images/radial-left.png)

<!-- example: RadialLeft -->
```csharp
// A tall 10 x 20 capacitor laid down to the left of its holes to clear an enclosure lid.
RadialCapacitor capacitor = RadialCapacitor.Electrolytic(10, 20, RadialMounting.Left);
ComponentModel model = capacitor.Build();
```

## Full parameter set: standing

<!-- example: RadialVertical -->
```csharp
// A 10 x 20 radial electrolytic standing on the board, from its drawing.
var capacitor = new RadialCapacitor
{
    Name = "CAPPRD500W60D1000H2000",
    Mounting = RadialMounting.Vertical,
    D = Dim.Range(10.0, 10.5, 10.0),
    L = Dim.Range(20.0, 22.0, 20.0),
    F = 5.0,
    LeadDiameter = Dim.Range(0.55, 0.65, 0.60),
    LeadProtrusion = 3.0,
    Standoff = 0,
    StripeAngle = 70,
    TopRound = 0.40,
    TopRim = 0.80,
    TopRecess = 0.30,
    BottomRound = 0.30,
    BottomRim = 0.60,
    SealRecess = 0.30,
    GrooveRadius = 0.30,
    GrooveHeight = 1.50,
    Vent = VentShape.Cross,
    VentWidth = 0.30,
};
ComponentModel model = capacitor.Build();
```

## Full parameter set: lying to the right

![An 8 × 11.5 radial electrolytic lying to the right of its holes, from six views](images/radial-right.png)

<!-- example: RadialRight -->
```csharp
// An 8 x 11.5 radial electrolytic lying to the right of its holes, the anode to the north,
// its leads bent down 2.0 from the base.
var capacitor = new RadialCapacitor
{
    Name = "CAPPRD350W60D800H1150-R",
    Mounting = RadialMounting.Right,
    D = Dim.Range(8.0, 8.5, 8.0),
    L = Dim.Range(11.5, 13.0, 11.5),
    F = 3.5,
    LeadDiameter = Dim.Range(0.55, 0.65, 0.60),
    LeadProtrusion = 3.0,
    Standoff = 0,
    BendOffset = 2.0,
    BendRadius = 0.60,
    StripeAngle = 70,
    TopRound = 0.40,
    TopRim = 0.80,
    TopRecess = 0.30,
    BottomRound = 0.30,
    BottomRim = 0.60,
    SealRecess = 0.30,
    GrooveRadius = 0.30,
    GrooveHeight = 1.50,
    Vent = VentShape.Cross,
    VentWidth = 0.25,
};
ComponentModel model = capacitor.Build();
```

Each lead leaves the seal at the body's axis height, runs back towards its hole, turns down in
a bend of `BendRadius` that ends over the hole, and goes straight down through the board.

## What the build rejects

- Leads as thick as their pitch, or leads that would come out of the base outside the rubber
  seal (F/2 + ϕd/2 beyond the sleeve's bottom lip).
- Sleeve lips no wider than their rounds, or wider than the body's radius.
- A body too short for its seal, top, rounds and groove.
- A negative standoff, round, recess or groove, or a stripe of 180° or more.
- Lying mounts: a bend no wider than half the wire, or wider than the room between the holes
  and the seal.
- A vent too wide for the top.
- A top mark with a stripe angle or stripes on both sides; a top mark inset with the stripe, or
  whose chord is not on the top.
- Formed leads on a lying mount, formed leads as thick as their formed pitch, or a bend no wider
  than half the wire.
- A joggle that does not fit between the board and the base, even at 85°: `FormHeight` below 0,
  or `FormHeight` plus the joggle's drop above `Standoff`.
- A `JoggleAngle` of 0° or less, or more than 85°.
- A diameter with no standard pitch, in the preset.

## Not yet inputtable

- Formed leads are a smooth joggle; crimped snap-in kinks are not modelled.
- A lying part's leads leave the seal at the body's axis height; leads formed lower (offset
  towards the board) are not modelled.
- The stripe carries no printed minus signs, and the sleeve no printing.
- Only aluminium electrolytics: bipolar parts can be had with no stripe (`StripeAngle = 0`) or a
  stripe on both sides (`StripeBothSides`), but film and ceramic radial capacitors need templates
  of their own.
