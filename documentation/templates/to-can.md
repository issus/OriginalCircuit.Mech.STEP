# Metal cans: `ToCan`

Metal-can transistor outlines: TO-18, TO-46, TO-5, TO-39, and many-lead cans such as TO-99 and
TO-100. Each has a round header (the flange) with a key tab, a can welded to it by its rim, and
round leads on a circle running straight down through the board.

![TI's NDV0003H (TO-46) from six views](images/to-can-ndv0003h.png)

## Orientation and terminals

The origin is the centre of the lead circle, and Z = 0 is the top of the board. The header's
underside stands `A1` above the board. `A` is measured from the header's underside to the top
of the can, and the leads reach `L` below the header.

Seen from above, pin 1 is at `Pin1Angle` (default 180°, on −X). The leads are numbered
counter-clockwise from it, each `LeadSpacing` on from the last. The default spacing is 90° for
three leads, else evenly round the circle. The key tab sticks out of the header at `TabAngle`.
By default that is half a spacing clockwise from pin 1: at 135° for three leads, between pin 1
and the empty quarter.

Drawings usually show the leads in a bottom view, which mirrors them. A TO-46 drawn with pin 2
above pins 1 and 3 has it below them seen from above, which is where the template puts it.

Each terminal's seating contact is the lead's round cross-section where it passes through the
seating plane.

| Body | Contents |
| --- | --- |
| `header` | The header (flange) with its key tab |
| `can` | The can and its welded rim |
| `pin1` … `pinN` | The leads |

The header and can are coloured `Lid` (nickel) and the leads `Gold`.

## Parameters

| Property | Symbol | Meaning | If omitted |
| --- | --- | --- | --- |
| `Kind` | | The family name: `"TO-46"`, `"TO-5"`, … | `"TO"` |
| `CanDiameter` | ØD | The can's diameter | Required |
| `A` | A | Height from the header's underside to the top of the can | Required |
| `A1` | | The header's underside above the board | 0 (resting on it) |
| `FlangeDiameter` | ØD1 | The header's diameter; at least the can's | Required |
| `FlangeThickness` | | The header's thickness | min(0.76, 0.1 × its diameter) |
| `RimDiameter` | | The can's welded rim, between the can's and the header's diameters | The can plus 80 % of the room to the header's edge |
| `RimThickness` | | The rim's thickness; 0 for none | min(0.2, half the header's thickness) |
| `TopRound` | | Radius rounding the can's top edge | min(0.4, 0.08 × its diameter) |
| `TabWidth` | | The key tab's width | None: no tab |
| `TabLength` | | How far the tab reaches past the header's edge | Required with a tab |
| `TabAngle` | | The tab's direction seen from above, degrees counter-clockwise from +X | Half a lead spacing clockwise from pin 1 |
| `Leads` | | The number of leads | 3 |
| `PinCircle` | | Diameter of the circle the leads' centres lie on | Required |
| `LeadSpacing` | | Angle between neighbouring leads, degrees | 90 for three leads, else 360 / leads |
| `Pin1Angle` | | Pin 1's direction seen from above, degrees | 180 |
| `LeadDiameter` | b | The leads' diameter | Required |
| `L` | L | The leads' length below the header | Required |
| `Name` | | The part name | `{Kind}-{leads}` |

## Presets

| Preset | What it is |
| --- | --- |
| `ToCan.To46()` | TO-46 (TI NDV0003H): Ø4.55–4.95 can on a Ø5.32–5.56 header, A 2.67 maximum, three Ø0.41–0.48 leads on Ø2.54, the tab 0.92–1.16 wide and 0.72–1.22 long |
| `ToCan.To18()` | TO-18: the TO-46 header and leads under a taller can, A 4.32–5.33 |
| `ToCan.To39()` | TO-39: Ø8.01–8.51 can on a Ø8.51–9.40 header, A 6.10–6.60, three Ø0.41–0.53 leads 12.7 long on Ø5.08, the tab 0.71–0.86 wide and 0.74–1.14 long |
| `ToCan.To5()` | TO-5: TO-39 with 38.1 leads |

Except for TO-46, the presets carry typical JEDEC values, so check them against the part's
drawing. For an eight-lead TO-99, use `ToCan.To5() with { Kind = "TO-99", Leads = 8 }`. The leads
are then 45° apart and the tab sits between pins 8 and 1.

## Full parameter set: TI NDV0003H

<!-- example: TiNdv0003H -->
```csharp
// TI's NDV0003H (TO-46) for the LM134H. The drawing's bottom view has pin 2 above pins 1
// and 3; seen from above it is below them, where the template puts it.
ToCan can = ToCan.To46() with
{
    Name = "NDV0003H",
    CanDiameter = Dim.Range(4.55, 4.95), FlangeDiameter = Dim.Range(5.32, 5.56), A = Dim.Range(2.41, 2.67, 2.54),
    LeadDiameter = Dim.Range(0.407, 0.483), L = 12.7, TabWidth = Dim.Range(0.92, 1.16), TabLength = Dim.Range(0.72, 1.22),
};
ComponentModel model = can.Build();
```

## What the build rejects

- No leads; leads that overlap, or that do not lie under the header.
- A can wider than the header, or a rim outside the can-to-header range.
- A can with no height left above the header and rim, or a top round as large as its radius or
  height.
- Leads that do not reach below the board (L not more than A1).
- A tab as wide as the header's radius, or a tab length or angle without a tab width.

## Not yet inputtable

- A window or lens in the can's top (optical cans), and the cap's welded seam detail.
- Leads of different lengths, a lead joined to the case, and leads formed out to a wider pitch.
