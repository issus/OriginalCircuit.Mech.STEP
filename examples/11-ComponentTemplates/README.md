# 11 · Component templates

Build standard electronic packages from the dimensions on their drawings, write each one as a
STEP file with its build report, and render a contact sheet of the lot.

![The gallery: one of each template](docs/gallery.png)

## What it shows

- **Presets** for the common sizes, carrying the drawing's tolerances: chip resistors,
  capacitors and inductors, chip arrays (convex and concave), moulded tantalum and polymer
  capacitors, aluminium electrolytics (V-chip, and through-hole radial standing and lying
  down), wire-wound inductors, SOD/SMA/SMC diodes, SOT-23, SOT-563,
  SOT-143, SOT-223, SOT-89, DPAK, D²PAK-7, SOIC, TSSOP, MSOP, LQFP, QFN, DFN, a fine-pitch
  BGA, a WLCSP, ceramic crystals and oscillators, top-emitting LEDs (a 2835 on flat pads and
  a PLCC-6 5050 on J-leads), and chip LEDs (a 0603 flat, and a right-angle 1206 standing on
  its edge).
- **Your own dimensions** with `with { … }`: every property is a `Dim`, so a plain number, a
  `Dim.Range(min, max)` or a `Dim.Assumed(value, note)`. The example builds a four-lead SOT-23,
  a QFN with pulled-back rounded terminals, a 6 × 6 land grid array on a substrate, a
  perimeter LGA, a memory-style BGA with its middle columns left out, and a 5.0 × 3.2 TCXO
  entered from its drawing.
- The **`ComponentModel`** each build returns: the part, its envelope, its terminals (contact
  polygons on the seating plane), and a **`BuildReport`** listing every dimension used and every
  value assumed.
- Rendering through STEP, exactly as another tool would read the file.

## Run it

```bash
dotnet run --project examples/11-ComponentTemplates
```

Writes to `output/`: `<part>.step` and `<part>.txt` (the build report) for each part, and
`gallery.png`.

## How it works

```csharp
using OriginalCircuit.Mech.STEP.Components;

// A preset, at nominal or at maximum material.
ComponentModel soic = Soic.Narrow(8).Build();
ComponentModel worst = Soic.Narrow(8).Build(new ComponentBuildOptions(BuildVariant.MaxMaterial));

// Change any dimension; anything left out is assumed and reported.
ComponentModel sot = (Sot23.Standard(6) with { Name = "SOT-23-4", Omit = [2, 5] }).Build();

Console.WriteLine(sot.Report.ToText());
sot.ToStep().Save("sot-23-4.step");
Terminal pin1 = sot.Pin("1");   // contact area and centre on the seating plane
```

Every part uses one convention: the origin at the body centre, Z = 0 on the seating plane and
pin 1 at the top left (IPC-7351 zero orientation). `Rotation` turns a part from there in
quarter turns, for example to match its orientation in the carrier tape. A build checks the
part against its envelope. It fails if the part exceeds the envelope, and records a warning if
it falls short.
Cosmetic details such as rounds, dimples and printed bands are applied softly: if one cannot
be built, the report records it and the part is still made.

## Next

- [Component template reference](../../documentation/templates/README.md) — every template's
  parameters, with an example that sets them all.
- [02 · Creating STEP models](../02-CreatingStepModels) — model a body of your own with the
  kernel the templates are built on.
