using OriginalCircuit.Mech.STEP.Build;
using OriginalCircuit.Mech.STEP.Build.Tests;
using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;
using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Tessellation;
using OriginalCircuit.Mech.STEP.Topology;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

/// <summary>Checks every template's output must pass.</summary>
internal static class Checks
{
    private static readonly TessellationOptions Mesh = new() { ChordTolerance = 2e-4, MaxCurveSegments = 2000 };

    /// <summary>
    /// The model is clean: no degradations or warnings, every terminal touches the seating plane
    /// (unless built to stand off it), and the part exports, reads back byte-identically, and
    /// meshes watertight with the kernel's volume.
    /// </summary>
    public static ComponentModel AssertClean(ComponentModel m, bool export = true)
    {
        Assert.True(m.Report.Degradations.Count == 0, $"{m.Part.Name} degraded:\n{m.Report.ToText()}");
        Assert.True(m.Report.Warnings.Count == 0, $"{m.Part.Name} warnings:\n{m.Report.ToText()}");
        Assert.All(m.Terminals, t => Assert.True(t.ContactArea > 0 || t.Function == "pad", $"{m.Part.Name} terminal {t.Name} has no contact"));
        if (export)
        {
            AssertExports(m.Part);
        }

        return m;
    }

    public static void AssertExports(Part part)
    {
        string text = StepExporter.Export(part).ToText();
        StepFile reparsed = StepFile.Parse(text);
        Assert.Equal(text, reparsed.ToText());
        var model = new StepModel(reparsed);
        var tess = new Tessellator(model, Mesh);
        ManifoldSolidBrep[] breps = [.. model.OfType<ManifoldSolidBrep>()];
        Assert.Equal(part.Bodies.Count, breps.Length);
        foreach (ManifoldSolidBrep brep in breps)
        {
            Solid solid = part.Bodies.Single(b => b.Name == brep.Name).Solid;
            TriangleMesh mesh = tess.TessellateShell(brep.Outer!);
            Assert.Equal(0, tess.UnsupportedFaceCount);
            Assert.True(MeshChecks.IsWatertight(mesh), $"{part.Name}/{brep.Name} is not watertight");
            MassProperties exact = solid.MassProperties;
            Assert.True(Math.Abs(MeshChecks.Volume(mesh) - exact.Volume) <= exact.SurfaceArea * Mesh.ChordTolerance,
                $"{part.Name}/{brep.Name}: mesh volume {MeshChecks.Volume(mesh)} vs exact {exact.Volume}");
        }
    }

    /// <summary>The terminal's contact centre is at (x, y) where given.</summary>
    public static void AssertPinAt(ComponentModel m, string pin, double? x, double? y, double tolerance = 1e-9)
    {
        Vec3 p = m.Pin(pin).Position;
        Assert.True((x is null || Math.Abs(p.X - x.Value) < tolerance) && (y is null || Math.Abs(p.Y - y.Value) < tolerance),
            $"{m.Part.Name} pin {pin} at {p}, expected ({x}, {y})");
    }

    /// <summary>
    /// A gull-wing lead leaves the body level and bends only once clear of its side (at ±<paramref name="bodyHalf"/>,
    /// allowing the quarter-thickness the tightest leads may close to), and its underside crosses the
    /// JEDEC gauge plane L in from the tip (at ±<paramref name="tip"/>).
    /// </summary>
    public static void AssertGullWing(ComponentModel m, string pin, double bodyHalf, double thickness, double tip, double l)
    {
        // Measured on the lead's mesh (its vertices lie on the exact surfaces): booleans against a
        // thin slab are not robust enough for a test probe.
        string body = m.Pin(pin).Body;
        StepModel model = new(StepFile.Parse(StepExporter.Export(new Part(body).Add(body, m.Body(body), Palette.Default.Tin)).ToText()));
        TriangleMesh mesh = new Tessellator(model, Mesh).TessellateShell(model.OfType<ManifoldSolidBrep>().Single().Outer!);
        double s = Math.Sign(m.Pin(pin).Position.X);
        Vec3[] pts = [.. mesh.Positions.Select(p => new Vec3(s * p.X, p.Y, p.Z))];

        double top = pts.Max(p => p.Z), underside = top - thickness, edge = bodyHalf + Math.Max(thickness / 4, 0.02) - 1e-6;
        double lowest = pts.Where(p => p.X < edge).Min(p => p.Z);
        Assert.True(lowest >= underside - 1e-6, $"{m.Part.Name} pin {pin} bends down to {lowest:0.####} inside x = {edge:0.####} (level at {underside:0.####})");

        // Where the mesh's edges cross the gauge plane: the innermost crossing is on the underside.
        double gauge = Math.Min(0.25, underside / 2), crossing = double.PositiveInfinity;
        for (int i = 0; i < mesh.Indices.Count; i += 3)
        {
            for (int k = 0; k < 3; k++)
            {
                Vec3 p = pts[mesh.Indices[i + k]], q = pts[mesh.Indices[i + ((k + 1) % 3)]];
                if ((p.Z - gauge) * (q.Z - gauge) < 0)
                {
                    crossing = Math.Min(crossing, p.X + ((q.X - p.X) * (gauge - p.Z) / (q.Z - p.Z)));
                }
            }
        }

        Assert.True(Math.Abs(crossing - (tip - l)) < 2e-3, $"{m.Part.Name} pin {pin} crosses the gauge plane {tip - crossing:0.####} from the tip, expected L = {l}");
    }

    /// <summary>
    /// The report gives every dimension its unit: drafts and angles in degrees, turns as a count,
    /// everything else in millimetres.
    /// </summary>
    public static void AssertUnits(ComponentModel m) => Assert.All(m.Report.Dimensions, d =>
        Assert.True(d.Unit == (d.Name.Contains("draft", StringComparison.Ordinal) || d.Name.Contains("angle", StringComparison.Ordinal) ? DimensionUnit.Degree
            : d.Name == "turns" ? DimensionUnit.Count : DimensionUnit.Millimetre), $"{m.Part.Name}: {d.Name} is in {d.Unit}"));

    /// <summary>The part fills its envelope exactly.</summary>
    public static void AssertFillsEnvelope(ComponentModel m, double tolerance = 1e-9)
    {
        Assert.True(m.ActualBounds.Min.ApproximatelyEquals(m.Envelope.Bounds.Min, tolerance) && m.ActualBounds.Max.ApproximatelyEquals(m.Envelope.Bounds.Max, tolerance),
            $"{m.Part.Name}: bounds {m.ActualBounds} vs envelope {m.Envelope.Bounds}");
    }
}
