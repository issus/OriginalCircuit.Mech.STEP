using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;
using Xunit.Abstractions;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

/// <summary>
/// Randomised edge treatments on prisms: every result must be valid and match an independent
/// construction (the extruder's own cap treatment, or Steiner's formula for a fully rounded
/// convex prism). The seed is fixed; set STEP_FUZZ_CASES for a longer run.
/// </summary>
public class EdgeTreatmentFuzzTests(ITestOutputHelper output)
{
    private static int Cases(int fallback) =>
        int.TryParse(Environment.GetEnvironmentVariable("STEP_FUZZ_CASES"), out int n) && n > 0 ? n : fallback;

    private static double Uniform(Random r, double lo, double hi) => lo + ((hi - lo) * r.NextDouble());

    /// <summary>A star-shaped polygon (concave corners likely) or a convex one, about the origin.</summary>
    private static List<Vec2> Polygon(Random r, bool convex)
    {
        int n = r.Next(3, 9);
        var angles = Enumerable.Range(0, n).Select(i => (2 * Math.PI * (i + Uniform(r, 0.1, 0.9)) / n)).ToList();
        double radius = Uniform(r, 1.5, 2.5);
        return [.. angles.Select(a => new Vec2(Math.Cos(a), Math.Sin(a)) * (convex ? radius : Uniform(r, 1.2, 2.5)))];
    }

    [Fact]
    public void Treated_caps_of_random_drafted_prisms_match_the_extruder()
    {
        int count = Cases(150), compared = 0;
        var failures = new List<string>();
        for (int i = 0; i < count; i++)
        {
            int seed = 31000 + i;
            var r = new Random(seed);
            Profile outline;
            try
            {
                outline = Profile.Polygon(Polygon(r, convex: false));
                if (r.Next(2) == 0)
                {
                    outline = outline.FilletCorners(CornerQuery.All, Uniform(r, 0.1, 0.4));
                }
            }
            catch (ModelingException)
            {
                continue;
            }

            double h = Uniform(r, 0.6, 2), size = Uniform(r, 0.03, 0.25);
            bool fillet = r.Next(3) != 0;
            EdgeTreatment treatment = fillet ? EdgeTreatment.Fillet(size) : EdgeTreatment.Chamfer(size);
            var plain = new ExtrudeOptions(Draft: Angle.Deg(r.Next(2) == 0 ? 0 : Uniform(r, 1, 10)), Name: "body");

            Solid body, expected;
            try
            {
                body = Feature.Extrude(outline, Workplane.XY, h, plain);
                expected = Feature.Extrude(outline, Workplane.XY, h, plain with { EndEdges = treatment });
                _ = expected.MassProperties.Volume;
            }
            catch (ModelingException)
            {
                // The extruder cannot treat this outline (too tight for the size): nothing to compare.
                continue;
            }

            try
            {
                EdgeQuery cap = Edges.Of(Faces.Of("body").Role(FaceRole.EndCap));
                Solid actual = fillet ? body.Fillet(cap, size) : body.Chamfer(cap, size);
                ValidationReport report = actual.Validate();
                double dv = Math.Abs(actual.MassProperties.Volume - expected.MassProperties.Volume);
                if (!report.IsValid || dv > 1e-9 * expected.MassProperties.Volume)
                {
                    failures.Add($"seed {seed}: valid {report.IsValid}, volume off by {dv:G3}");
                }

                compared++;
            }
            catch (ModelingException e)
            {
                failures.Add($"seed {seed}: {e.GetType().Name}: {e.Message}");
            }
        }

        output.WriteLine($"{compared} of {count} cases compared.");
        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
        Assert.True(compared > count / 2, $"only {compared} of {count} cases compared");
    }

    [Fact]
    public void Fully_chamfered_convex_prisms_match_cuts_by_the_chamfer_planes()
    {
        // A convex solid with every edge chamfered is the solid less the half-space beyond each
        // chamfer plane, so the same body comes from clipping its polygons by those planes.
        int count = Cases(30), compared = 0;
        var failures = new List<string>();
        for (int i = 0; i < count; i++)
        {
            int seed = 61000 + i;
            var r = new Random(seed);
            Solid prism = Feature.Extrude(Profile.Polygon(Polygon(r, convex: true)), Workplane.XY, Uniform(r, 0.8, 2),
                new ExtrudeOptions(Draft: Angle.Deg(r.Next(2) == 0 ? 0 : Uniform(r, 1, 8))));
            double d = Uniform(r, 0.05, 0.2);
            Solid bevel;
            try
            {
                bevel = prism.Chamfer(Edges.All, d);
            }
            catch (UnsupportedGeometryException)
            {
                continue;
            }

            List<List<Vec3>> cut = [.. prism.Faces.Select(f => f.Loops[0].Coedges.Select(c => c.StartVertex.Point).ToList())];
            foreach (Edge e in prism.Edges)
            {
                IReadOnlyList<Face> f = prism.FacesOf(e);
                Vec3 p = e.PointAtFraction(0.5), t = (e.End.Point - e.Start.Point).Normalized();
                Vec3 n0 = Outward(f[0], p), n1 = Outward(f[1], p);
                Vec3 m0 = n0.Cross(t), m1 = n1.Cross(t);
                m0 = m0.Dot(n1) > 0 ? -m0 : m0;
                m1 = m1.Dot(n0) > 0 ? -m1 : m1;
                Vec3 s0 = p + (m0 * d), s1 = p + (m1 * d);
                Vec3 normal = (s1 - s0).Cross(t).Normalized();
                cut = Clip(cut, s0, normal.Dot(n0 + n1) > 0 ? normal : -normal);
            }

            ValidationReport report = bevel.Validate();
            double expected = PolyhedronVolume(cut);
            double dv = Math.Abs(expected - bevel.MassProperties.Volume);
            if (!report.IsValid || dv > 1e-9 * expected || cut.Count != bevel.Faces.Count)
            {
                failures.Add($"seed {seed}: valid {report.IsValid}, volume off by {dv:G3}, faces {bevel.Faces.Count} vs {cut.Count}");
            }

            compared++;
        }

        output.WriteLine($"{compared} of {count} cases compared.");
        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
        Assert.True(compared > count / 2, $"only {compared} of {count} cases compared");
    }

    /// <summary>
    /// Clips a convex polyhedron (faces counter-clockwise seen from outside) to the half-space
    /// (x − p)·n ≤ 0, closing it with the polygon of the cut points.
    /// </summary>
    private static List<List<Vec3>> Clip(List<List<Vec3>> faces, Vec3 p, Vec3 n)
    {
        var result = new List<List<Vec3>>();
        var cap = new List<Vec3>();
        foreach (List<Vec3> f in faces)
        {
            var kept = new List<Vec3>();
            for (int i = 0; i < f.Count; i++)
            {
                Vec3 a = f[i], b = f[(i + 1) % f.Count];
                double da = (a - p).Dot(n), db = (b - p).Dot(n);
                if (da <= 0)
                {
                    kept.Add(a);
                }

                if ((da < 0 && db > 0) || (da > 0 && db < 0))
                {
                    Vec3 x = a + ((b - a) * (da / (da - db)));
                    kept.Add(x);
                    cap.Add(x);
                }
            }

            if (kept.Count >= 3)
            {
                result.Add(kept);
            }
        }

        if (cap.Count >= 3)
        {
            // Order the cut points counter-clockwise about n (the cap's outward normal).
            Vec3 c = cap.Aggregate(Vec3.Zero, (s, x) => s + x) * (1.0 / cap.Count);
            Vec3 u = (cap[0] - c).Normalized(), w = n.Cross(u);
            result.Add([.. cap.Distinct().OrderBy(x => Math.Atan2((x - c).Dot(w), (x - c).Dot(u)))]);
        }

        return result;
    }

    /// <summary>The volume of a closed polyhedron by the divergence theorem over fanned triangles.</summary>
    private static double PolyhedronVolume(List<List<Vec3>> faces) =>
        faces.Sum(f => Enumerable.Range(1, f.Count - 2).Sum(i => f[0].Dot(f[i].Cross(f[i + 1])))) / 6;

    private static Vec3 Outward(Face f, Vec3 p)
    {
        (double u, double v) = f.Surface.Project(p);
        return f.OutwardNormal(u, v);
    }

    [Fact]
    public void Fully_rounded_convex_prisms_satisfy_steiners_formula()
    {
        // The prism is the Minkowski sum of an inner prism (outline offset by −r, height h − 2r)
        // and a ball of radius r: V = V' + S'r + M'r² + 4πr³/3, where S' is the inner surface
        // area and M' = Σ edge length × exterior angle / 2 = π·h' + π·P'/2 (P' the perimeter).
        int count = Cases(80), arcCases = 0;
        for (int i = 0; i < count; i++)
        {
            int seed = 52000 + i;
            var r = new Random(seed);
            List<Vec2> pts = Polygon(r, convex: true);
            double h = Uniform(r, 0.8, 2), rad = Uniform(r, 0.05, 0.3);

            // Odd seeds bulge some sides into arcs: their edges then run along cylinders, and the
            // corners where they meet the caps and the flat sides close with spheres among
            // planes and cylinders.
            Profile outline;
            if (i % 2 == 1)
            {
                ProfileBuilder pb = Profile.Begin(pts[0]);
                for (int k = 0; k < pts.Count; k++)
                {
                    Vec2 p0 = pts[k], p1 = pts[(k + 1) % pts.Count], mid = (p0 + p1) * 0.5;
                    Vec2 outward = new Vec2(p1.Y - p0.Y, p0.X - p1.X) * (1 / (p1 - p0).Length);
                    Vec2 through = mid + (outward * ((p1 - p0).Length * Uniform(r, 0.04, 0.15)));
                    pb = r.Next(2) == 0 ? pb.ArcThrough(through, p1) : (k == pts.Count - 1 ? pb : pb.LineTo(p1));
                }

                outline = pb.Close();
                if (outline.Outer.CornersOf(0).Any(c => !c.IsConvex))
                {
                    continue;
                }
            }
            else
            {
                outline = Profile.Polygon(pts);
            }

            Profile inner;
            try
            {
                inner = outline.Offset(-rad);
            }
            catch (InvalidProfileException)
            {
                continue;
            }

            if (inner.Outer.Segments.Count != outline.Outer.Segments.Count)
            {
                continue;
            }

            Solid prism = Feature.Extrude(outline, Workplane.XY, h);
            Solid round;
            try
            {
                round = prism.Fillet(Edges.All, rad);
            }
            catch (ModelingException e)
            {
                Assert.Fail($"seed {seed}: {e.Message}");
                return;
            }

            ValidationReport report = round.Validate();
            Assert.True(report.IsValid, $"seed {seed}: {report}");
            double hi = h - (2 * rad), a = inner.Area, p = inner.Outer.Length;
            double volume = (a * hi) + (((2 * a) + (p * hi)) * rad) + (((Math.PI * hi) + (Math.PI * p / 2)) * rad * rad) + (4.0 / 3 * Math.PI * Math.Pow(rad, 3));
            Assert.True(Math.Abs(volume - round.MassProperties.Volume) < 1e-9 * volume, $"seed {seed}: {round.MassProperties.Volume} vs {volume}");
            arcCases += outline.Outer.Segments.Any(x => x is ArcSegment) ? 1 : 0;
        }

        output.WriteLine($"{arcCases} cases with arc sides.");
        Assert.True(arcCases > count / 8, $"only {arcCases} cases with arc sides");
    }
}
