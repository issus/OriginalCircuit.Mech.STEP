# Stacked capacitors: `StackedCapacitor`

Stacks of moulded chip capacitors held in metal frames, such as Vishay's T54 M2, E2, E3, E4,
E6, 3E and 6E. `Rows` high by `Columns` across, discrete chips stand between two frames. Each
frame is a plate F wide up the end, folded S long under the bottom and over the top. The
anode (pin 1, `+`) is the frame on the left.

![A Vishay E6 (8089-133): 3 × 2 plated-cap chips](images/stacked-capacitor-e6.png)

## Orientation and terminals

L runs along X and W along Y, centred, with Z = 0 on the board. L × W × H is the overall size,
and the envelope. The frames are pin 1 (`+`, left) and pin 2 (`−`, right). Each one's seating
contact is its bottom fold, S × F.

The frames are `FrameThickness` thick. The chips stand `EndGap` in from them along X, sit on
the bottom folds and reach the top folds, and share the room left: `RowGap` apart in height
and `ColumnGap` apart across. With `Chips = StackedChip.PlatedCap`, each chip is an MLCC-style
chip with a plated cap `ChipCapLength` long over each end, as `MouldedCapacitor`'s
`PlatedCap` form is (Vishay's E stacks hold EE chips). With `StackedChip.Plain`, each is a plain
moulded block, its end plates hidden under the frames (the M2 holds M1 chips).

Each frame's end plate has a dimple pressed over each chip it covers: a disc `DimpleDiameter`
across, pressed `DimpleDepth` in from the outside and standing as far proud inside. A chip
whose dimple would come within 0.05 of the plate's edge, or not fit its height, has none. Each
top-row chip has the anode band printed on its top at the anode end, starting 0.05 clear of
the frame's top fold.

| Body | Contents |
| --- | --- |
| `chip 1`, `chip 2`, … | Each chip's moulding, numbered across each row from −Y, bottom row first; the top row's with the band |
| `chip 1 cap 1`, `chip 1 cap 2`, … | Plated-cap chips: each chip's caps, anode end first |
| `pin1`, `pin2` | The frames |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Dielectric` | | `CapacitorDielectric.Polymer`, `Tantalum` or `Niobium`: the colours | `Polymer` |
| `L` | L | Overall length over the frames (X) | Required |
| `W` | W | Overall width (Y) | Required |
| `H` | H | Overall height, over the folds | Required |
| `F` | W2 | The frames' width | Required |
| `S` | P | The folds' length under the bottom and over the top, from the end | Required |
| `Rows` | | Chips stacked in height | 1 |
| `Columns` | | Chips side by side across Y | 1 |
| `Chips` | | `StackedChip.PlatedCap` or `Plain` | `PlatedCap` |
| `FrameThickness` | | The frames' thickness | 0.15 |
| `EndGap` | | Between each frame and the chips' ends, along X | 0.20 |
| `RowGap` | | Between rows (two rows or more) | 0.10 |
| `ColumnGap` | | Between columns (two columns or more) | 0.20 |
| `ChipCapLength` | | Plated-cap chips: each cap's length | min(1.3, 0.2 × the chip's length) |
| `ChipCapThickness` | | Plated-cap chips: the caps' plating thickness | 0.05 |
| `DimpleDiameter` | | The frames' dimples' diameter | 1.5 |
| `DimpleDepth` | | How far each dimple is pressed in (0 for none) | 0.05 |
| `TopRound` | | Radius rounding each chip's top perimeter | 0.05 |
| `BandWidth` | | Width of the anode band on each top chip (0 for none) | 15 % of the chip's moulding |
| `Name` | | The part name | `CAPMP-{L}x{W}x{H}-{Rows}x{Columns}` |

![A Vishay M2 (8060-45): two plain chips](images/stacked-capacitor-m2.png)

<!-- example: StackedM2 -->
```csharp
// Vishay T54 M2 (8060-45): two plain M1 chips stacked between the frames.
var stack = new StackedCapacitor
{
    L = 8.0, W = 6.0, H = 4.5, F = 4.5, S = 2.2,
    Rows = 2, Chips = StackedChip.Plain,
};
ComponentModel model = stack.Build();
```

## Full parameter set

<!-- example: StackedE6 -->
```csharp
// Vishay T54 E6 (8089-133): 3 × 2 EE chips between two frames.
var stack = new StackedCapacitor
{
    Name = "T54-E6",
    Dielectric = CapacitorDielectric.Polymer,
    L = Dim.Range(7.62, 8.38, 8.0),
    W = Dim.Range(8.6, 9.2, 8.9),
    H = Dim.Range(12.92, 13.68, 13.3),
    F = Dim.Range(7.1, 7.7, 7.4),
    S = Dim.Range(1.52, 2.28, 1.9),
    Rows = 3,
    Columns = 2,
    Chips = StackedChip.PlatedCap,
    FrameThickness = 0.15,
    EndGap = 0.20,
    RowGap = 0.10,
    ColumnGap = 0.20,
    ChipCapLength = 1.30,
    ChipCapThickness = 0.05,
    DimpleDiameter = 1.50,
    DimpleDepth = 0.05,
    TopRound = 0.05,
    BandWidth = 0.70,
};
ComponentModel model = stack.Build();
```

## What the build rejects

- No rows or no columns, or a `RowGap` or `ColumnGap` with only one row or column.
- Frames with no thickness, folds no longer than the frame is thick or meeting, a frame wider
  than W, or frames whose folds fill the height.
- Gaps that are negative or leave no room for the chips.
- Plated-cap chips whose caps are no longer than they are thick or meet; cap sizes given for
  plain chips.
- A dimple as deep as the frame or the end gap, or with no diameter.
- An anode band that does not fit on the top chips clear of the frame's fold.

## Not yet inputtable

- The "+" marks Vishay prints near the anode end are drawn as the anode band.
- The chips' own end plates under the frames (plain chips), and any adhesive between the chips
  and the frames.
