# Top-emitting LEDs: `PlccLed`

Moulded top-emitting LEDs: a white (or black) housing with a drafted reflector cavity in its top,
filled with phosphor or silicone, on flat lead-frame pads or folded J-leads. One template covers
the EMC parts on flat pads (2835, 3030, 5630 and their kind) and the PLCC parts on J-leads
(PLCC-2 3528, PLCC-4, PLCC-6 5050).

Each part is built the way these LEDs are made:

- a moulded **housing**, its top edges rounded, white for a reflector or black for display parts;
- a **reflector cavity** cut into the top: round, a rounded rectangle or a chamfered rectangle at
  its opening, its walls drafted;
- a **lens** filling the cavity, flush with the top or set below it: phosphor for a white LED,
  clear or diffused silicone for coloured and RGB parts;
- the **terminals**: flat pads of any outline set into the underside, flush with it (and showing
  at the ends where they reach them), or J-leads that leave slots in the housing's ends, run down
  them flush with the end and fold back under the housing;
- a **polarity mark**: a cut corner, or a printed dot.

![A 2835 white LED on two flat pads, from six views](images/plcc-led-2835.png)

## Orientation and terminals

The origin is the body's centre, Z = 0 the seating plane. `L` runs along X and `W` along Y; both
are the overall plan size, J-leads included, since they lie in slots flush with the ends.

**Pads** are entered as seen from above, in pin order. A drawing usually shows them in a bottom
view: mirror it left to right. For IPC-7351 zero orientation put pin 1 on the left. Each pad is a
rectangle by its centre and size (or `LedPad.FromCorners`), or any polygon as its `Outline`.

**J-leads** are numbered as on any dual-row part: down the left end from the top, then up the
right. Pin 1 is at the top left.

With two terminals, pin 1 is the cathode (`"K"`) and pin 2 the anode (`"A"`), unless
`PinFunctions` says otherwise. Each terminal's contact is its pad, or the flat of its J-lead's
foot under the housing (from the end of the bend inwards).

| Body | Contents |
| --- | --- |
| `housing` | The moulded housing, with the cavity, the slots or pad recesses, and the mark |
| `lens` | The cavity's fill (none with `Fill = LedFill.None`); with several `Emitters` colours, its bands `lens1`, `lens2`, … |
| `pin1`, `pin2`, … | The pads or J-leads |

Colours come from the palette: `LedHousing` (or `Epoxy` for a black housing), `Phosphor`,
`ClearLens` or `DiffusedLens` for the lens, `CathodeMark` for a printed dot, and `Silver` for the
lead frame. With `Emitters`, the lens takes its emitters' colours instead, striped for a
multi-colour part: see [LED lens colours](led-lens-colours.md).

## Parameters

| Property | Meaning | If omitted |
| --- | --- | --- |
| `Terminals` | `LedTerminals.Pads` or `LedTerminals.JLeads` | `Pads` |
| `L`, `W` | Overall length (X) and width (Y) | Required |
| `A` | Height, seating plane to the top of the housing | Required |
| `Housing` | `White` or `Black` | `White` |
| `TopRound` | Radius rounding the housing's top edges (0 for sharp) | min(0.05, 0.08A) |
| `Pads` | Pad parts: the pads, in pin order, seen from above | Required for pads |
| `PadThickness` | Pad parts: the lead frame's thickness | min(0.20, 0.3A) |
| `LeadsPerSide` | J-lead parts: leads on each end | 1 |
| `LeadPitch` | J-lead parts: their centre pitch along each end | Required with more than one |
| `LeadWidth` | J-lead parts: lead width | Required for J-leads |
| `LeadThickness` | J-lead parts: lead thickness | 0.10 |
| `LeadExit` | J-lead parts: height of the lead's centre line where it leaves the housing | max(0.3A, 2.5 × thickness + 0.05) |
| `FootLength` | J-lead parts: how far the foot reaches under the housing from its end | min(0.8, 0.2L) |
| `Cavity` | `Round`, `RoundedRect` or `ChamferedRect` | Round on J-lead parts, a rounded rectangle on pad parts |
| `CavityLength` | The opening along X; its diameter when round | The body less a proportional wall |
| `CavityWidth` | The opening along Y (not when round) | The body less a proportional wall |
| `CavityCorner` | The opening's corner radius (rounded) or chamfer (chamfered) | A quarter (rounded) or a fifth (chamfered) of its smaller side |
| `CavityDepth` | Depth from the top | 0.8 of the height above the pads; half the height on J-lead parts |
| `CavityDraft` | The walls' slope from vertical, degrees | 20, less where the floor would be under half the opening |
| `Fill` | `Phosphor`, `Clear`, `Diffused` or `None` | `Phosphor` |
| `Emitters` | The emitters' colours (`LedColour`), in order across the lens: see [LED lens colours](led-lens-colours.md) | None: the lens is coloured by `Fill` alone |
| `EmitterAxis` | `LedEmitterAxis.X` or `Y`: the axis the emitters sit along | The lens's longer side, X when they are equal |
| `FillRecess` | How far the fill lies below the top | 0 (flush) |
| `Mark` | `LedMark.Corner`, `LedMark.Dot` or `LedMark.None` | `Corner` |
| `MarkCorner` | The marked corner | The corner nearest pin 1 (the top one if pin 1 is centred) |
| `MarkSize` | The cut corner's leg along each side, or the dot's diameter | A cut corner a quarter of the smaller side on pad parts and 0.15 of it on J-lead parts; a dot min(0.4, 0.12 × the smaller side); made smaller to clear the cavity |
| `MarkDepth` | How deep the cut corner goes from the top | Pad parts: min(0.2, 0.3A), a step in the rim. J-lead parts: the full height where it clears the leads, else down to just above their slots |
| `PinFunctions` | What each pin is, in pin order | `"K"`, `"A"` with two terminals, else none |
| `Name` | The part name | `LED{L}X{W}X{A}-{pins}` in hundredths, for example `LED350X280X70-2` |

A cut corner as deep as the housing is part of its outline, so the top round follows it round the
corner. Shallower, it is cut down from the top. A cut corner and a dot are both kept clear of the
cavity.

## Presets

`PlccLed.Standard(size)` gives a representative part:

| Size | Terminals | Body | Cavity |
| --- | --- | --- | --- |
| `"2835"` | Two flat pads: the cathode 2.02 × 1.90, the anode 0.96 × 1.90 | 3.5 × 2.8 × 0.7 | Chamfered, 2.85 × 2.33, 0.40 deep |
| `"3030"` | Two flat pads: the cathode 1.30 × 2.40, the anode 0.90 × 2.40 | 3.0 × 3.0 × 0.6 | Round, ϕ2.60, 0.35 deep |
| `"3528"` | PLCC-2: one J-lead each end, 2.20 wide | 3.5 × 2.8 × 1.9 | Round, ϕ2.40, 0.90 deep |
| `"5050"` | PLCC-6: three J-leads each end, 0.90 wide at 1.60 | 5.0 × 5.0 × 1.6 | Round, ϕ4.20, 0.80 deep |

These are representative values, not a standard. Pad layouts in particular differ between makers,
and so does which pad is the cathode. For a library, enter the maker's drawing, as the examples
below do.

![A PLCC-2 3528 with a clear fill, from six views](images/plcc-led-3528.png)

<!-- example: Led3528 -->
```csharp
// A PLCC-2 3528 with a clear fill: a coloured indicator LED.
PlccLed led = PlccLed.Standard("3528") with { Fill = LedFill.Clear };
ComponentModel model = led.Build();
```

## Full parameter set: flat pads

<!-- example: Led2835 -->
```csharp
// A 2835 white LED on two flat pads, from its drawing. The pads are entered as seen from
// above (the drawing's bottom view mirrored), pin 1 the cathode on the left.
var led = new PlccLed
{
    Name = "LED350X280X70-2",
    Terminals = LedTerminals.Pads,
    L = Dim.Range(3.4, 3.6, 3.5),
    W = Dim.Range(2.7, 2.9, 2.8),
    A = Dim.Range(0.6, 0.8, 0.7),
    Housing = LedHousing.White,
    TopRound = 0.05,
    Pads =
    [
        LedPad.FromCorners(-1.75, -0.95, 0.27, 0.95),  // pin 1, cathode
        LedPad.FromCorners(0.79, -0.95, 1.75, 0.95),   // pin 2, anode
    ],
    PadThickness = 0.20,
    Cavity = LedCavity.ChamferedRect,
    CavityLength = 2.85,
    CavityWidth = 2.33,
    CavityCorner = 0.46,
    CavityDepth = 0.40,
    CavityDraft = 20,
    Fill = LedFill.Phosphor,
    FillRecess = 0,
    Mark = LedMark.Corner,
    MarkCorner = PackageCorner.TopLeft,
    MarkSize = 0.70,
    MarkDepth = 0.20,
    PinFunctions = ["K", "A"],
};
ComponentModel model = led.Build();
```

## Full parameter set: J-leads

![A 5050 RGB LED with a black face and a diffused fill, from six views](images/plcc-led-5050.png)

<!-- example: Led5050 -->
```csharp
// A 5050 RGB LED (PLCC-6): three J-leads each end, a black face and a diffused fill.
var led = new PlccLed
{
    Name = "LED500X500X160-6",
    Terminals = LedTerminals.JLeads,
    L = Dim.Range(4.8, 5.2, 5.0),
    W = Dim.Range(4.8, 5.2, 5.0),
    A = Dim.Range(1.4, 1.8, 1.6),
    Housing = LedHousing.Black,
    TopRound = 0.05,
    LeadsPerSide = 3,
    LeadPitch = 1.60,
    LeadWidth = Dim.Range(0.8, 1.0, 0.9),
    LeadThickness = 0.10,
    LeadExit = 0.50,
    FootLength = 0.80,
    Cavity = LedCavity.Round,
    CavityLength = 4.20,
    CavityDepth = 0.80,
    CavityDraft = 20,
    Fill = LedFill.Diffused,
    FillRecess = 0.05,
    Mark = LedMark.Corner,
    MarkCorner = PackageCorner.TopLeft,
    MarkSize = 0.60,
    MarkDepth = 1.00,
    PinFunctions = ["R-", "G-", "B-", "B+", "G+", "R+"],
};
ComponentModel model = led.Build();
```

## What the build rejects

- Pad parts with no pads, a pad outside the body, or pads that overlap.
- J-leads that overlap or do not fit along the end, an exit too low for the lead's bends or too
  near the top, or feet too short for the bend or long enough to meet.
- A cavity that leaves less than 0.05 (plus the top round) of wall, closes up before its depth, or
  whose floor would break into a terminal under it. A rounded cavity's corner radius must be more
  than its depth × tan(draft), and a chamfered one's chamfer large enough to survive the draft.
- A cut corner or dot that reaches the cavity, or a cut corner deep enough to break into the
  terminals under it.
- A pin function list of the wrong length, and an unknown preset size.
- An empty `Emitters` list, or `Emitters` with `Fill = LedFill.None`.

## Not yet inputtable

- Domed lenses: the fill is flat, flush with the top or below it.
- The die, bond wires and the lead frame inside the cavity; renders do not show through the fill.
- Drafted outer walls: the housing's sides are vertical, as on sawn EMC parts.
- Side-emitting and reverse-mount (through-board) moulded LEDs, and ceramic high-power packages
  (3535, 5050 ceramic) with a separate thermal pad on a ceramic substrate. Chip LEDs mounted
  these ways are covered by [`ChipLed`](chip-led.md).
