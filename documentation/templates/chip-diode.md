# Chip diodes: `ChipDiode`

Lead-less chip diodes: Schottky and switching diodes in chip outlines from 0201 to 1206. They
have no lens. Each is an opaque black block (coated laminate or moulding) with a termination at
each end and a cathode band printed on the top.

- The **terminations** are plating wrapped round each end: along the underside, up the end (and
  round a castellation, if there is one) and along the top. Or they are flat pads on the
  underside only.
- **Castellations** are half rounds plated through the middle of each end. Plain ends are the
  default.
- The **cathode band** is printed on the top at the cathode's end. A printed bar, a triangle or
  a tab of plating can mark the underside too.

![A castellated 0805 chip diode from six views](images/chip-diode-0805.png)

## Orientation and terminals

`L` runs along X and `W` along Y. The origin is the body's centre and Z = 0 its underside. Pin 1
is the cathode (`"K"`) on the left (−X) and pin 2 the anode (`"A"`). Some makers number the
anode 1: with `AnodeFirst = true` the part is turned end for end, so pin 1 is the anode on the
left and the band is at the right-hand end. The envelope is L × W × A, centred, from Z = 0 up.

| Body | Contents |
| --- | --- |
| `body` | The black block, with its castellations, the cathode band and any printed bottom mark |
| `pin1`, `pin2` | The terminations, in pin order |

Colours come from the palette: `Epoxy` for the body, `Band` for the cathode band, `CathodeMark`
for a printed bottom mark, and `Tin` for the terminations.

## Parameters

| Property | Meaning | If omitted |
| --- | --- | --- |
| `L`, `W` | Length over the terminations (X) and width (Y) | Required |
| `A` | Height | Required |
| `WrapRound` | Whether the terminations wrap round the ends; otherwise they are pads on the underside only | `true` |
| `TerminalLength` | How far each termination reaches along the underside from its end | Required |
| `TopTerminalLength` | How far each wrap-round termination reaches along the top | `TerminalLength` |
| `TerminalWidth` | The terminations' extent across the width (Y), centred, on the underside, the end and the top | `W` |
| `NotchDiameter` | The castellations' diameter (0 for plain ends; wrap-round terminations only) | 0 |
| `CoatThickness` | The plating's thickness, and an underside pad's | min(0.03, 0.1A) |
| `BandWidth` | The cathode band's width along X (0 for none) | 0.15L |
| `BandOffset` | The gap from the cathode's end of the body to the band's near edge | `TopTerminalLength` + 0.05 (0.05 with underside pads) |
| `BottomMark` | `ChipLedBottomMark.None`, `Bar`, `Triangle` or `Tab` | `None` |
| `BottomMarkSize` | The bar's width along X, the triangle's length, or the tab's side | As for [chip LEDs](chip-led.md) |
| `AnodeFirst` | Whether pin 1 is the anode | `false` |
| `PinFunctions` | What each pin is, in pin order | `"K"`, `"A"` (`"A"`, `"K"` with `AnodeFirst`) |
| `Name` | The part name | `DIOC{L}{W}X{A}` in the IPC-7351 style, for example `DIOC2012X100` |

The cathode band runs across the full width. By default it starts 0.05 inside the cathode's top
termination, or 0.05 in from the cathode's end when the terminations are underside pads only.
`BandOffset` places it from the drawing instead. A termination narrower than `W` is set into
the body, centred, with the body showing either side of it.
The bottom marks are placed as on a [chip LED](chip-led.md): with the default orientation the
bar sits in the cathode's half of the gap, the triangle points to the cathode and the tab is on
the cathode's termination.

## Full parameter set

<!-- example: ChipDiode0805 -->
```csharp
var diode = new ChipDiode
{
    L = Dim.Range(1.90, 2.10, 2.00),
    W = Dim.Range(1.15, 1.35, 1.25),
    A = Dim.Range(0.90, 1.10, 1.00),
    WrapRound = true,
    TerminalLength = Dim.Range(0.30, 0.50, 0.40),
    TopTerminalLength = Dim.Range(0.25, 0.45, 0.35),
    TerminalWidth = 1.25,
    NotchDiameter = 0.30,
    CoatThickness = 0.03,
    BandWidth = 0.30,
    BandOffset = 0.40,
    BottomMark = ChipLedBottomMark.None,
    AnodeFirst = false,
    PinFunctions = ["K", "A"],
};
ComponentModel model = diode.Build();
```

For a moulded part soldered by pads on its underside, set `WrapRound = false` and leave
`NotchDiameter` out.

## What the build rejects

- Terminations, underneath or on top, that leave less than 0.05 between them.
- Plating as thick as a third of `A` or half the shorter termination.
- A castellation that, with its plating and 0.05 to spare, does not fit inside its termination
  (its length, and half its width).
- A castellation without wrap-round terminations.
- A `TerminalWidth` of 0 or less, or wider than `W`.
- A cathode band that starts over the cathode's top termination or reaches past the middle of
  the top.
- A bottom mark too large for the gap between the terminations.
- `PinFunctions` that do not name two pins.

## Not yet inputtable

- Only two terminations, one on each end, centred across the width.
- The body is a plain block: no drafted or rounded moulding, and no separate substrate under it.
