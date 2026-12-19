# Land grid arrays: `Lga`

Land grid arrays: flat gold lands on the underside of a sawn block, with no balls or leads. The
lands can be laid out three ways:

- **A grid** named like a BGA: `Rows` × `Columns`, with A1 at the top left. Rings and omitted
  lands are optional.
- **A perimeter row**, numbered like a QFN but inset from the edge (`ND`, `NE`), with an
  optional central pad.
- **An explicit list** (`Lands`).

The body is a single moulded block. If `SubstrateThickness` is given, it is a laminate
substrate under a moulded cap instead.

![A 6 × 6 grid LGA on a substrate from six views](images/lga-grid.png)

## Orientation and naming

D runs along Y and E along X. The envelope is E × D × A, centred.

- **Grid** rows are lettered from the top (A, B, …, skipping I, O, Q, S, X and Z; after Y come
  AA, AB, …). Columns are numbered from the left, so A1 is the top-left land.
- **Perimeter** lands are numbered 1 from the top of the left side, down the left, along the
  bottom, up the right and back along the top. The central pad is the next number, with
  function `"pad"`.
- **Explicit** lands take the names you give them.

| Body | Contents |
| --- | --- |
| `body` | The moulded block (no substrate) |
| `substrate`, `cap` | The laminate substrate and the moulded cap (with `SubstrateThickness`) |
| `land {name}` | Each land, for example `land A2` or `land 17` |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `D` | D | Body length (Y) | Required |
| `E` | E | Body width (X) | Required |
| `A` | A | Height | Required |
| `A1` | A1 | How far the lands stand proud of the underside | 0.02 |
| `SubstrateThickness` | | The laminate substrate's thickness, for a substrate and cap | A single moulded block |
| `Pitch` | e | Land pitch (grid and perimeter) | Required for a grid or perimeter |
| `Pin1` | | `Pin1Mark.None`, `Dimple`, `Dot` or `Square` | `Dot` |
| `Pin1Diameter` | | Diameter of the pin-1 mark | min(0.6, 0.12 × min(E, D)) |
| `Pin1At` | | The centre of a dot, dimple or square pin-1 mark on the top, from the body's centre (top view), e.g. `new Vec2(-1.7, 0)`. It must keep as far in from the top's edges as the corner mark does. | In the corner over pin 1 |
| `Name` | | The part name | `LGA-{lands}`, not counting a central pad |
| **Grid** | | | |
| `Rows`, `Columns` | | Grid size | Both required for a grid |
| `Rings` | | How many outer rings are populated | All |
| `Omit` | | Lands left out, by name (`"A1"`, `"C3"`, …) | None |
| `LandSize` | | Land size: diameter if round, else side | Half the pitch |
| `RoundLands` | | Round or square lands | `true` |
| **Perimeter** | | | |
| `ND`, `NE` | | Lands on each of the left and right sides, and on each of the top and bottom | Required for a perimeter |
| `LeadWidth` | b | Land width | Required for a perimeter |
| `L` | L | Land length | Required for a perimeter |
| `EdgeInset` | | How far the lands stop short of the body's edge | 0.10 |
| `D2`, `E2` | D2, E2 | Central pad size, given together | No pad |
| **Explicit** | | | |
| `Lands` | | Every land: `new LgaLand(name, x, y, width, length, Round: false)`, with the centre at (x, y), width along X and length along Y (a round land's diameter is its width). Overrides the grid and perimeter. | None |

The template uses the explicit list if `Lands` is given, else the grid if `Rows` or `Columns`
is given, else the perimeter.

## Moving the pin-1 mark

The pin-1 mark sits in the corner over pin 1 by default. Some makers place it elsewhere, such as
the middle of a short side on TTM's Xinger couplers. `Pin1At` gives its centre, in the top view
from the body's centre. The mark must stay as far in from the top's edges as the corner mark
does: half its diameter plus min(0.4, 0.08 × min(E, D)).

![An LGA marked in the middle of its left side](images/lga-mid-side-mark.png)

<!-- example: MidSideMarkLga -->
```csharp
// A 4.0 × 2.0 LGA whose pin-1 dot sits in the middle of its left (short) side, as on a
// Xinger coupler, rather than in the corner.
var lga = new Lga
{
    E = 4.0, D = 2.0, A = 0.9,
    Lands =
    [
        new LgaLand("1", -1.4, 0.6, 0.5, 0.5),
        new LgaLand("2", -1.4, -0.6, 0.5, 0.5),
        new LgaLand("3", 1.4, -0.6, 0.5, 0.5),
        new LgaLand("4", 1.4, 0.6, 0.5, 0.5),
    ],
    Pin1At = new Vec2(-1.7, 0),
};
ComponentModel model = lga.Build();
```

## Full parameter set: grid

<!-- example: LgaGrid -->
```csharp
var lga = new Lga
{
    Name = "LGA-35",
    D = Dim.Range(4.90, 5.10, 5.00),
    E = Dim.Range(4.90, 5.10, 5.00),
    A = Dim.Range(0.80, 1.00, 0.90),
    A1 = 0.02,
    SubstrateThickness = 0.30,
    Pitch = 0.80,
    Rows = 6,
    Columns = 6,
    Rings = 3,
    Omit = ["A1"],
    LandSize = 0.40,
    RoundLands = true,
    Pin1 = Pin1Mark.Dot,
    Pin1Diameter = 0.50,
};
ComponentModel model = lga.Build();
```

## Full parameter set: perimeter

![A perimeter LGA from six views](images/lga-perimeter.png)

<!-- example: LgaPerimeter -->
```csharp
var lga = new Lga
{
    Name = "LGA-16",
    D = Dim.Range(2.90, 3.10, 3.00),
    E = Dim.Range(2.90, 3.10, 3.00),
    A = Dim.Range(0.90, 1.10, 1.00),
    A1 = 0.02,
    Pitch = 0.50,
    ND = 4,
    NE = 4,
    LeadWidth = 0.25,
    L = 0.35,
    EdgeInset = 0.10,
    D2 = 1.20,
    E2 = 1.20,
    Pin1 = Pin1Mark.Dot,
    Pin1Diameter = 0.30,
};
ComponentModel model = lga.Build();
```

## Full parameter set: explicit lands

![An LGA with explicit lands from six views](images/lga-explicit.png)

<!-- example: LgaExplicit -->
```csharp
var lga = new Lga
{
    Name = "LGA-3",
    D = Dim.Range(1.90, 2.10, 2.00),
    E = Dim.Range(2.40, 2.60, 2.50),
    A = Dim.Range(0.70, 0.90, 0.80),
    A1 = 0.02,
    Lands =
    [
        new LgaLand("1", -0.60, 0.50, 0.40, 0.60),
        new LgaLand("2", 0.60, 0.50, 0.40, 0.60),
        new LgaLand("GND", 0, -0.45, 0.70, 0.70, Round: true),
    ],
    Pin1 = Pin1Mark.Dot,
    Pin1Diameter = 0.25,
};
ComponentModel model = lga.Build();
```

## What the build rejects

- No grid, perimeter or land list.
- A grid with only one of `Rows` and `Columns`, or lands as large as the pitch.
- Perimeter lands without `LeadWidth` or `L`, or that do not fit the body.
- A central pad that does not clear the perimeter lands: across X when there are lands on the
  left and right, along Y when there are lands on the top and bottom, and the body otherwise.
- A land outside the body, or two lands with the same name.
- A substrate leaving no room for the cap under A.
- A `Pin1At` nearer the top's edges than the corner mark, or with `Pin1 = Pin1Mark.None`.

## Not yet inputtable

- One pitch serves both rows and columns.
- Perimeter lands cannot be left out. An explicit `Lands` list works around this.
- The lands' thickness is fixed at A1 plus 0.02 at most.
