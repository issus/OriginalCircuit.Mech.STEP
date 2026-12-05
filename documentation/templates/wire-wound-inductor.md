# Wire-wound inductors: `WireWoundInductor`

SMD wire-wound power inductors, L × W × H, with a terminal under each end.

- **Shielded** (`InductorStyle.Shielded`): a ferrite block with chamfered vertical corners.
  L-shaped terminals run under each end and up its end face.
- **Unshielded** (`InductorStyle.Unshielded`): a drum core. It has a square base plate, an
  exposed copper winding, and a round top flange.

![A shielded 4 × 4 × 1.9 inductor from six views](images/shielded-inductor.png)

## Orientation and terminals

L runs along X and W along Y. Pin 1 is on the left and pin 2 on the right. Each terminal is
`TerminalWidth` wide and runs `TerminalLength` in under the body from its end. The envelope is
L × W × H, centred.

| Body | Contents |
| --- | --- |
| `body` | Shielded: the ferrite block |
| `base`, `winding`, `flange` | Unshielded: the ferrite base plate, the copper winding and the ferrite top flange |
| `pin1`, `pin2` | The terminals |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Style` | | `InductorStyle.Shielded` or `Unshielded` | `Shielded` |
| `L` | L (A) | Length over the terminals (X) | Required |
| `W` | W (B) | Width (Y) | Required |
| `H` | H (C) | Height | Required |
| `TerminalWidth` | | Terminal width (Y) | Required |
| `TerminalLength` | | The terminal's contact length under the body, from the end | Required |
| `TerminalThickness` | | Terminal thickness | 0.10 |
| `TerminalHeight` | | Shielded only: how far the terminals run up the end faces | 0.35 H |
| `CornerChamfer` | | Chamfer on the body's or base plate's vertical corners | 0.1 × min(L, W) |
| `BaseHeight` | | Unshielded only: the base plate's height | 0.2 H |
| `FlangeDiameter` | | Unshielded only: the top flange's diameter | 0.95 × min(L, W) |
| `WindingDiameter` | | Unshielded only: the winding's diameter | 0.82 × the flange |
| `TopRound` | | Radius rounding the top edges | min(0.2, 0.04 × min(L, W, H)) |
| `Name` | | The part name | `INDM{L×100}X{W×100}X{H×100}` |

## Presets

| Call | Gives |
| --- | --- |
| `WireWoundInductor.Shielded(size, height)` | A shielded inductor `size` square |
| `WireWoundInductor.Unshielded(length, width, height)` | A drum-core inductor, for example CD54: 5.8 × 5.2 × 4.5 |

The presets give the terminal width and length as `Dim.Assumed` values in proportion to the
body, so their reports list them as assumptions. Take these from the manufacturer's drawing.

## Full parameter set: shielded

<!-- example: ShieldedInductor -->
```csharp
var inductor = new WireWoundInductor
{
    Name = "INDM4040X190N",
    Style = InductorStyle.Shielded,
    L = Dim.Range(3.80, 4.20, 4.00),
    W = Dim.Range(3.80, 4.20, 4.00),
    H = Dim.Range(1.80, 2.00, 1.90),
    TerminalWidth = 1.50,
    TerminalLength = 0.90,
    TerminalThickness = 0.10,
    TerminalHeight = 0.70,
    CornerChamfer = 0.40,
    TopRound = 0.08,
};
ComponentModel model = inductor.Build();
```

`BaseHeight`, `FlangeDiameter` and `WindingDiameter` are ignored for shielded inductors.

## Full parameter set: unshielded

![An unshielded drum-core inductor from six views](images/unshielded-inductor.png)

<!-- example: UnshieldedInductor -->
```csharp
var drum = new WireWoundInductor
{
    Name = "INDM5852X450N",
    Style = InductorStyle.Unshielded,
    L = Dim.Range(5.50, 6.10, 5.80),
    W = Dim.Range(4.90, 5.50, 5.20),
    H = Dim.Range(4.20, 4.50, 4.35),
    TerminalWidth = 2.00,
    TerminalLength = 1.40,
    TerminalThickness = 0.10,
    CornerChamfer = 0.50,
    BaseHeight = 0.90,
    FlangeDiameter = 4.90,
    WindingDiameter = 4.00,
    TopRound = 0.15,
};
ComponentModel model = drum.Build();
```

`TerminalHeight` is ignored for unshielded inductors.

## What the build rejects

- Terminals as wide as the end face between its chamfers, or reaching half of L.
- Unshielded: a base plate and flange taller than the part, or a winding as wide as the flange.

## Not yet inputtable

- Two terminals only: no four-terminal coupled inductors.
- The unshielded drum's top flange is always 0.2 H thick.
