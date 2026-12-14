# MELF parts: `Melf`

MELF, MiniMELF (SOD-80) and MicroMELF parts: a cylinder lying on the board with a metal end cap
at each end. Diodes have a glass body with a band next to the cathode's cap; resistors have an
opaque lacquered body and no band.

![A glass MiniMELF diode from six views](images/minimelf.png)

## Orientation and terminals

The part lies along X, centred, its axis at Z = D/2, so the caps rest on the seating plane at
Z = 0. Pin 1 (the cathode on a diode) is the left-hand (−X) cap, and the band, if there is one, is
next to it. With `AnodeFirst = true` the part is turned end for end: pin 1 is the anode on the
left and the band is next to pin 2, on the right. The envelope is L × D × D.

A round cap touches the board only along a line. Each terminal's seating contact is therefore
its cap's outline in plan, T × D: the area its land must cover.

| Body | Contents |
| --- | --- |
| `body` | The body between the caps (and the band) |
| `band` | The band next to the cathode's cap, when `BandWidth` is above 0 |
| `pin1`, `pin2` | The end caps |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `L` | L | Overall length along X, over the caps | Required |
| `D` | D | Diameter of the caps, the largest part | Required |
| `T` | T (F) | Each end cap's length | Required |
| `BodyDiameter` | | The body's diameter between the caps, at most D | D |
| `CapRound` | | Radius rounding each cap's outer end edge (0 for sharp) | min(0.05, 0.05D) |
| `BandWidth` | | The band's width next to the cathode's cap (0 for none) | 0.15L |
| `Body` | | `MelfBody.Glass` or `MelfBody.Plastic` | `Glass` |
| `BodyColour` | | The body's colour | Glass: the palette's `Glass` (translucent amber). Plastic: `Epoxy` |
| `BandColour` | | The band's colour | Glass: the palette's `Epoxy` (black). Plastic: `Band` |
| `AnodeFirst` | | Whether pin 1 is the anode, with the band next to pin 2 | `false` |
| `PinFunctions` | | What each pin is, in pin order | `"K"`, `"A"` (`"A"`, `"K"` with `AnodeFirst`) with a band; none without |
| `Name` | | The part name | `DIOMELF{L}{D}` with a band, `RESMELF{L}{D}` without, for example `DIOMELF3515` |

The palette's `Glass` is 40 % transparent. Readers that do not show transparency show it opaque.
The caps are in the palette's `Tin`.

## Full parameter set

<!-- example: MiniMelf -->
```csharp
var diode = new Melf
{
    L = Dim.Range(3.30, 3.70, 3.50),
    D = Dim.Range(1.40, 1.60, 1.50),
    T = Dim.Range(0.30, 0.50, 0.40),
    BodyDiameter = 1.50,
    CapRound = 0.05,
    BandWidth = 0.50,
    Body = MelfBody.Glass,
    BodyColour = null,
    BandColour = null,
    AnodeFirst = false,
    PinFunctions = ["K", "A"],
};
ComponentModel model = diode.Build();
```

For a MELF resistor, set `Body = MelfBody.Plastic` and `BandWidth = 0`, and give its lacquer as
`BodyColour`, for example `Appearance.FromHex("#3A6EA5", "blue lacquer")`.

## What the build rejects

- Caps that leave 0.05 or less of body between them.
- A body diameter of 0 or less, or larger than D.
- A cap round of half the cap's length or half its radius, or more.
- A band as wide as the body's half (from the cap to the middle) or wider, or narrower than 0.
- `PinFunctions` that do not name two pins.

## Not yet inputtable

- Colour-code rings on resistors.
- Caps are solid cylinders. They are not cups over the body's ends, and they are no wider than D.
