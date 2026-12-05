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

    /// <summary>The part fills its envelope exactly.</summary>
    public static void AssertFillsEnvelope(ComponentModel m, double tolerance = 1e-9)
    {
        Assert.True(m.ActualBounds.Min.ApproximatelyEquals(m.Envelope.Bounds.Min, tolerance) && m.ActualBounds.Max.ApproximatelyEquals(m.Envelope.Bounds.Max, tolerance),
            $"{m.Part.Name}: bounds {m.ActualBounds} vs envelope {m.Envelope.Bounds}");
    }
}
