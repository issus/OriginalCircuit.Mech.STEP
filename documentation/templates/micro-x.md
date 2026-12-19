# Micro-X ceramic packages: `MicroX`

Micro-X is a small ceramic RF package, used for parts such as Qorvo (RFMD) NBB-300 and many
RF transistors and amplifiers. It has a ceramic body, octagonal or round in plan, with one flat
strip lead out of each of its four sides in a cross. The leads lie in the body's underside,
flush with it, so the part sits on the board on its leads and its base together. Pin 1's tip has
one corner cut off at 45° as the orientation mark.

![A Qorvo NBB-300 from six views](images/micro-x.png)

## Orientation and terminals

The body is centred on the origin, with Z = 0 on the board. The leads run along the axes, and
are numbered counter-clockwise seen from above, starting at the left: pin 1 runs out along −X,
pin 2 along −Y, pin 3 along +X and pin 4 along +Y. Pin 1's cut is on its tip's corner toward
+Y. To number from another lead, rotate the part.

Each lead is a strip `LeadThickness` thick, from its inner end `LeadReach` from the centre,
hidden under the body, out to its tip. The tips of pins 1 and 3 are `LeadSpan` apart, and those
of pins 2 and 4 are `LeadSpanY` apart. Each terminal's contact is the lead's whole underside,
including the part under the body. The body stands from Z = 0 to `A`, with the leads set into
its underside. An octagon's flats are square to the leads, `BodyAcross` apart. The envelope is
`LeadSpan` × `LeadSpanY` × `A`, centred.

| Body | Contents |
| --- | --- |
| `body` | The ceramic body, or its base under a lid |
| `lid` | The lid, when `LidHeight` is given |
| `pin1` … `pin4` | The leads |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `BodyShape` | | `MicroXBody.Octagon` or `Round` | `Octagon` |
| `BodyAcross` | | The body across its flats, or a round body's diameter | Required |
| `A` | A | Overall height, from the leads' underside to the top | Required |
| `LeadSpan` | | Pins 1 and 3, tip to tip (X) | Required |
| `LeadSpanY` | | Pins 2 and 4, tip to tip (Y) | `LeadSpan` |
| `LeadWidth` | b | The leads' width | Required |
| `PinWidths` | | Lead widths that differ from `LeadWidth`, by pin number (1 to 4) | None |
| `LeadThickness` | c | The leads' thickness | Required |
| `LeadReach` | | The leads' inner ends, from the centre | 0.3 of `BodyAcross`, or half the widest lead + 0.05 if that is more |
| `Pin1Chamfer` | | The leg of the 45° cut on pin 1's tip (0 for none) | 0.4 of pin 1's width |
| `LidHeight` | | A lid this high on the base, drawn as its own body | None: one-piece body |
| `BodyColour` | | The body's colour, or the base's under a lid | The palette's `Alumina` |
| `LidColour` | | The lid's colour | The palette's `CeramicPackage` |
| `Name` | | The part name | `MICROX-{span}X{A}`, e.g. `MICROX-508X140` |

Micro-X drawings rarely dimension the split between base and lid, or how far the leads run in
under the body. Measure them from the side view, or leave them to the defaults.

<!-- example: RoundMicroX -->
```csharp
// A round Micro-X body 2.0 across, its four leads 0.5 wide and 5.0 over the tips.
var part = new MicroX
{
    BodyShape = MicroXBody.Round,
    BodyAcross = 2.0, A = 1.2, LeadSpan = 5.0, LeadWidth = 0.5, LeadThickness = 0.1,
};
ComponentModel model = part.Build();
```

![A round Micro-X from six views](images/micro-x-round.png)

## Full parameter set

<!-- example: MicroXAmplifier -->
```csharp
// Qorvo (RFMD) NBB-300: an octagonal ceramic body 1.78 across the flats, 5.08 over the
// leads, the RF leads (1 and 3) 0.51 wide and the ground leads 1.02; a dark lid on a white base.
var amp = new MicroX
{
    Name = "NBB-300",
    BodyShape = MicroXBody.Octagon,
    BodyAcross = 1.78,
    A = 1.40,
    LeadSpan = 5.08,
    LeadSpanY = 5.08,
    LeadWidth = 1.02,
    PinWidths = new Dictionary<int, Dim> { [1] = 0.51, [3] = 0.51 },
    LeadThickness = 0.13,
    LeadReach = 0.60,
    Pin1Chamfer = 0.20,
    LidHeight = 0.65,
    BodyColour = Appearance.FromHex("#F1EFE8", "white ceramic"),
    LidColour = Appearance.FromHex("#242424", "black lid"),
};
ComponentModel model = amp.Build();
```

The leads are drawn in the palette's `Gold`.

## What the build rejects

- Lead tips that do not reach out past the body, or leads wider than the body.
- Pin widths for pins other than 1 to 4.
- Inner ends that are not under the body, or so far in that neighbouring leads meet.
- A pin 1 chamfer that is negative, as wide as pin 1, or as long as its length outside the body.
- A lid that leaves no base above the leads, or a `LidColour` without a lid.

## Not yet inputtable

- No marking is drawn on the top.
- The leads are flat strips: leads formed down from a raised body are not modelled.
