# Metal-frame MLCCs: `MetalFrameCapacitor`

Multilayer ceramic capacitors held in metal frames, such as TDK's CKG MegaCap, KEMET's KPS and
Murata's KRM. One ceramic chip, or two stacked, sits between two metal frames. Each frame is a
plate up the end of the chips, bent in at the bottom into a foot under the body. The chips stand
off the board above the feet, so the frames take up the board's flexing.

![A TDK CKG45N, two chips stacked, from six views](images/metal-frame-ckg45n.png)

## Orientation and terminals

Along X, centred in X and Y, with Z = 0 the seating plane. Pin 1 is the −X frame and pin 2 the
+X frame. Each terminal's seating contact is its foot's underside. Beside a foot narrower than
its frame, the plate starts at the bend (the foot's top), so only the foot seats. The envelope
is L × W × T.

| Body | Contents |
| --- | --- |
| `chip`, or `chip 1` and `chip 2` | The ceramic of each chip, the lower one first |
| `chip end 1`, `chip end 2` (or `chip 1 end 1`, …) | Each chip's terminations, −X then +X |
| `pin1`, `pin2` | The frames, each plate and foot one piece |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `L` | L | The length over the frames (X) | Required |
| `W` | W | The width (Y) | Required |
| `T` | T | The overall height from the seating plane | Required |
| `FootLength` | E | The foot's length from the outer end inward, under the body | Required |
| `FootWidth` | | The foot's width across Y | `FrameWidth` |
| `FrameWidth` | | The frame's width across Y | W |
| `FrameThickness` | | The frame's sheet thickness | 0.1 |
| `Stack` | | The number of chips, 1 or 2 | 1 |
| `Standoff` | | The lowest chip's underside above the seating plane | The frame's thickness plus 0.1 |
| `ChipGap` | | The gap between stacked chips (two chips only) | 0.1 |
| `ChipBand` | | Each chip's termination length from its ends | min(0.6, 0.2 × the chip's length) |
| `EdgeRound` | | Radius rounding each chip's edges | 6 % of the smaller of the chip's width and height |
| `Name` | | The part name | `CAPMF` + L, W (tenths) + `X` + T (hundredths), e.g. `CAPMF5035X500` |

Each chip fills the length between the frames' inner faces (L less twice the frame's thickness)
and the full width W. The chips share the height from `Standoff` to T, less `ChipGap` between
them. Each frame runs from the board to T.

## Full parameter set

<!-- example: MetalFrameCkg45n -->
```csharp
var megacap = new MetalFrameCapacitor
{
    Name = "CKG45N",
    L = Dim.Range(4.5, 5.5, 5.0),
    W = Dim.Range(3.0, 4.0, 3.5),
    T = Dim.Range(4.5, 5.5, 5.0),
    FootLength = Dim.Range(0.8, 1.4, 1.1),
    FootWidth = 3.5,
    FrameWidth = 3.5,
    FrameThickness = 0.10,
    Stack = 2,
    Standoff = 0.20,
    ChipGap = 0.10,
    ChipBand = 0.60,
    EdgeRound = 0.14,
};
ComponentModel model = megacap.Build();
```

## What the build rejects

- A `Stack` other than 1 or 2, or a `ChipGap` for a single chip.
- Frames with no thickness, too thick to leave room between them in L, or wider than W. Feet
  wider than the frames.
- A foot no longer than the frame is thick, or longer than half of L.
- A standoff below the feet's top or as high as T, or chips with no height left once the gap is
  taken out.
- A chip termination as long as half the chip. An edge round of half the chip's smaller section
  side.

## Not yet inputtable

- The frames' bends are square, not radiused.
- The frames are plain plates. Slots or holes, and frames shorter than the chips, are not drawn.
