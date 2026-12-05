# Diodes: `Sod`

Moulded two-terminal diodes:

- **SOD-123, SOD-323** with gull-wing leads.
- **SOD-123F, SOD-323F, SOD-523** with flat leads lying on the seating plane.
- **SMA, SMB, SMC** (JEDEC DO-214AC/AA/AB) with J-bend leads, which run down the body's ends
  and fold under it.

Pin 1 is the cathode, on the left, marked with a band. The dimensions follow the dual-row
convention: E1 and E run across the leads (X), and D runs along the body's width (Y).

![A SOD-123 from six views](images/sod123.png)

## Orientation and terminals

Pin 1 (function `K`) is on the left and pin 2 (`A`) on the right. Each lead is centred on the
body's width. The envelope spans E along X, the wider of D and the lead width along Y, and A in
height.

| Body | Contents |
| --- | --- |
| `body` | The moulding, with the cathode band printed on its top |
| `pin1`, `pin2` | The leads |

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Kind` | | The family name, which is also the default part name | `"SOD"` |
| `Form` | | `LeadForm.GullWing`, `Flat` or `JBend` | `GullWing` |
| `E1` | E1 (L1) | Body length between its ends (X) | Required |
| `D` | D (E) | Body width (Y) | Required |
| `E` | E (HE) | Overall length from lead end to lead end (X) | Required |
| `A` | A | Seated height | Required |
| `A1` | A1 | The body's standoff | Gull-wing 0.05; flat 0; J-bend the lead thickness |
| `LeadWidth` | b | Lead width | Required |
| `LeadThickness` | c | Lead thickness | Required |
| `L` | L | Gull-wing: JEDEC's L, measured to the 0.25 gauge plane. Flat: the lead's length on the seating plane. J-bend: the contact length under the body, from the outer end. | Required |
| `Draft` | | Draft of the body's sides, degrees | 8 |
| `ExitHeight` | | Height of the leads' centre line where they leave the body. Ignored for flat leads. | A1 + 0.4 (A − A1) gull-wing; A1 + 0.35 (A − A1) J-bend |
| `TopRound` | | Radius rounding the body's top perimeter | min(0.1, 0.05 × min(E1, D, 2 (A − A1))) |
| `BandWidth` | | Width of the cathode band (0 for none) | 15 % of E1 |
| `Name` | | The part name | `Kind` |

The bend radius of gull-wing leads is fixed at the larger of the lead thickness and 0.1.

## Presets

| Call | Package |
| --- | --- |
| `Sod.Sod123()`, `Sod.Sod323()` | Gull-wing |
| `Sod.Sod123F()`, `Sod.Sod323F()`, `Sod.Sod523()` | Flat leads |
| `Sod.Sma()`, `Sod.Smb()`, `Sod.Smc()` | DO-214AC/AA/AB, J-bend |

## Full parameter set: gull-wing

<!-- example: Sod123 -->
```csharp
var diode = new Sod
{
    Name = "SOD-123",
    Kind = "SOD-123",
    Form = LeadForm.GullWing,
    E1 = Dim.Range(2.55, 2.85, 2.70),
    D = Dim.Range(1.40, 1.80, 1.60),
    E = Dim.Range(3.55, 3.85, 3.70),
    A = Dim.Range(0.95, 1.35, 1.15),
    A1 = Dim.Range(0.00, 0.10, 0.05),
    LeadWidth = Dim.Range(0.45, 0.65, 0.55),
    LeadThickness = Dim.Range(0.10, 0.20, 0.15),
    L = Dim.Range(0.25, 0.50, 0.35),
    Draft = 8,
    ExitHeight = 0.50,
    TopRound = 0.08,
    BandWidth = 0.40,
};
ComponentModel model = diode.Build();
```

## Full parameter set: J-bend

![An SMB from six views](images/smb.png)

<!-- example: Smb -->
```csharp
var diode = new Sod
{
    Name = "SMB",
    Kind = "SMB",
    Form = LeadForm.JBend,
    E1 = Dim.Range(4.06, 4.57, 4.30),
    D = Dim.Range(3.30, 3.94, 3.60),
    E = Dim.Range(5.21, 5.59, 5.40),
    A = Dim.Range(1.96, 2.44, 2.30),
    A1 = 0.20,
    LeadWidth = Dim.Range(1.96, 2.21, 2.00),
    LeadThickness = Dim.Range(0.15, 0.31, 0.20),
    L = Dim.Range(0.76, 1.52, 1.00),
    Draft = 8,
    ExitHeight = 0.95,
    TopRound = 0.10,
    BandWidth = 0.65,
};
ComponentModel model = diode.Build();
```

For flat leads, set `Form = LeadForm.Flat` and `A1 = 0`. `ExitHeight` is then ignored.

## What the build rejects

- E shorter than E1.
- J-bend: leads too thick to fit between the body and E, or a standoff less than the lead
  thickness (the leads must fold under the body).
- Gull-wing: a lead that cannot bend down and still reach the seating plane before E.

## Not yet inputtable

- The gull-wing bend radius.
