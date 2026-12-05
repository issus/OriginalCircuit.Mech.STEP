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

            List<List<Vec3>> cut = ConvexPolyhedron.Of(prism);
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
                cut = ConvexPolyhedron.Clip(cut, s0, normal.Dot(n0 + n1) > 0 ? normal : -normal);
            }

            ValidationReport report = bevel.Validate();
            double expected = ConvexPolyhedron.Volume(cut);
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

    [Fact]
    public void Treatments_of_random_edges_of_random_convex_polyhedra_match_the_cut_body()
    {
        // A box with corners sliced off has faces meeting at many angles, so the corners of a
        // random selection of edges are run-outs, symmetric and asymmetric mitres and three-edge
        // corners. A chamfered convex body is the body clipped by the chamfer planes; a filleted
        // one is the body less each fillet's wedge and, where three fillets meet, less what lies
        // beyond the sphere past all three fillets' end planes: checked at points near the corners
        // (those within 1e-4 of a surface are skipped, inside the point classifier's own margin).
        int count = Cases(60), compared = 0, asymmetric = 0;
        var failures = new List<string>();
        for (int i = 0; i < count; i++)
        {
            int seed = 73000 + i;
            var r = new Random(seed);
            // Slice until every edge is long enough for the treatments at both its ends.
            List<List<Vec3>> poly = [];
            Solid? body = null;
            for (int attempt = 0; attempt < 50 && body is null; attempt++)
            {
                poly = ConvexPolyhedron.Of(Primitives.Box(new Vec3(-1, -1, -1), new Vec3(1, 1, 1)));
                for (int k = r.Next(2, 6); k > 0; k--)
                {
                    Vec3 n = new Vec3(Uniform(r, -1, 1), Uniform(r, -1, 1), Uniform(r, -1, 1)).Normalized();
                    poly = ConvexPolyhedron.Clip(poly, n * Uniform(r, 0.75, 1.1), n);
                }

                try
                {
                    Solid s = ConvexPolyhedron.ToSolid(poly, "body");
                    if (s.Edges.Min(e => (e.End.Point - e.Start.Point).Length) >= 0.25 && s.Vertices.All(v => s.Edges.Count(e => e.Start == v || e.End == v) == 3))
                    {
                        body = s;
                    }
                }
                catch (ModelingException)
                {
                }
            }

            if (body is null)
            {
                continue;
            }

            HashSet<Edge> picked = [.. body.Edges.Where(_ => r.Next(3) != 0)];
            EdgeQuery edges = Edges.All.Where(picked.Contains);
            bool fillet = r.Next(2) == 0;
            double d1 = Uniform(r, 0.04, 0.1), d2 = fillet ? d1 : Uniform(r, 0.04, 0.1);
            Solid result;
            try
            {
                result = fillet ? body.Fillet(edges, d1) : body.Chamfer(edges, d1, d2);
            }
            catch (UnsupportedGeometryException e)
            {
                output.WriteLine($"seed {seed}: unsupported: {e.Message}");
                continue;
            }
            catch (ModelingException e)
            {
                failures.Add($"seed {seed}: {e.GetType().Name}: {e.Message}");
                continue;
            }

            ValidationReport report = result.Validate();
            if (!report.IsValid)
            {
                failures.Add($"seed {seed}: invalid: {report}");
                continue;
            }

            asymmetric += result.Faces.Count(f => f.Lineage?.Role is FaceRole.Fillet or FaceRole.Chamfer && f.Loops[0].Coedges.Count == 5) > 0 ? 1 : 0;
            if (!fillet)
            {
                List<List<Vec3>> cut = poly;
                foreach (Edge e in picked)
                {
                    IReadOnlyList<Face> f = body.FacesOf(e);
                    Vec3 p = e.PointAtFraction(0.5), t = (e.End.Point - e.Start.Point).Normalized();
                    Vec3 n0 = Outward(f[0], p), n1 = Outward(f[1], p);
                    Vec3 m0 = n0.Cross(t), m1 = n1.Cross(t);
                    m0 = m0.Dot(n1) > 0 ? -m0 : m0;
                    m1 = m1.Dot(n0) > 0 ? -m1 : m1;
                    Vec3 s0 = p + (m0 * d1), s1 = p + (m1 * d2);
                    Vec3 normal = (s1 - s0).Cross(t).Normalized();
                    cut = ConvexPolyhedron.Clip(cut, s0, normal.Dot(n0 + n1) > 0 ? normal : -normal);
                }

                double expected = ConvexPolyhedron.Volume(cut), dv = Math.Abs(expected - result.MassProperties.Volume);
                if (dv > 1e-9 * expected || cut.Count != result.Faces.Count)
                {
                    failures.Add($"seed {seed}: chamfer volume off by {dv:G3}, faces {result.Faces.Count} vs {cut.Count}");
                }
            }
            else
            {
                var inside = new Boolean.SolidClassifier(result.Faces, result.Tolerance.Linear);
                var original = new Boolean.SolidClassifier(body.Faces, body.Tolerance.Linear);
                var wedges = picked.Select(e => Wedge.Of(body, e, d1)).ToList();
                var balls = new List<(Vec3 O, Vec3[] T)>();
                foreach (Vertex v in body.Vertices)
                {
                    List<Edge> at = [.. body.Edges.Where(e => e.Start == v || e.End == v)];
                    if (at.All(picked.Contains))
                    {
                        // O is r inside all three planes: nᵢ·(O − V) = −r.
                        Vec3[] n = [.. body.Faces.Where(f => f.Surface.DistanceTo(v.Point) < 1e-9).Select(f => Outward(f, v.Point))];
                        double det = n[0].Dot(n[1].Cross(n[2]));
                        Vec3 o = v.Point - (((n[1].Cross(n[2])) + (n[2].Cross(n[0])) + (n[0].Cross(n[1]))) * (d1 / det));
                        balls.Add((o, [.. at.Select(e => (v.Point - (e.Start == v ? e.End : e.Start).Point).Normalized())]));
                    }
                }

                bool InBall((Vec3 O, Vec3[] T) b, Vec3 x) => b.T.All(t => (x - b.O).Dot(t) > 0) && (x - b.O).Length > d1;
                bool NearBall((Vec3 O, Vec3[] T) b, Vec3 x) => b.T.Any(t => Math.Abs((x - b.O).Dot(t)) < 1e-4) || Math.Abs((x - b.O).Length - d1) < 1e-4;
                foreach (Vertex v in body.Vertices)
                {
                    for (int k = 0; k < 40; k++)
                    {
                        Vec3 x = v.Point + (new Vec3(Uniform(r, -1, 1), Uniform(r, -1, 1), Uniform(r, -1, 1)) * (2 * d1));
                        if (body.Faces.Any(f => f.Surface.DistanceTo(x) < 1e-4) || wedges.Any(w => w.NearBoundary(x)) || balls.Any(b => NearBall(b, x)))
                        {
                            continue;
                        }

                        bool expected = original.Contains(x) && !wedges.Any(w => w.Contains(x)) && !balls.Any(b => InBall(b, x));
                        if (expected != inside.Contains(x))
                        {
                            failures.Add($"seed {seed}: {x} should be {(expected ? "inside" : "outside")}");
                            break;
                        }
                    }
                }
            }

            compared++;
        }

        output.WriteLine($"{compared} of {count} cases compared, {asymmetric} with asymmetric corners.");
        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
        Assert.True(compared > count / 3 && asymmetric > count / 10, $"only {compared} of {count} cases compared, {asymmetric} asymmetric");
    }

    /// <summary>The material a convex fillet of radius r removes along an edge between two planes, extended along the edge's line.</summary>
    internal sealed record Wedge(Vec3 P, Vec3 T, Vec3 Na, Vec3 Nb, Vec3 C, double R)
    {
        public static Wedge Of(Solid s, Edge e, double r)
        {
            IReadOnlyList<Face> f = s.FacesOf(e);
            Vec3 p = e.Start.Point, na = Outward(f[0], p), nb = Outward(f[1], p);
            return new Wedge(p, (e.End.Point - e.Start.Point).Normalized(), na, nb, p - ((na + nb) * (r / (1 + na.Dot(nb)))), r);
        }

        /// <summary>The coordinates of x − C on (Na, Nb) across the edge, and the distance from the axis.</summary>
        private (double A, double B, double D) Section(Vec3 x)
        {
            Vec3 d = x - C;
            d -= T * d.Dot(T);
            double g = Na.Dot(Nb), det = 1 - (g * g), da = d.Dot(Na), db = d.Dot(Nb);
            return ((da - (g * db)) / det, (db - (g * da)) / det, d.Length);
        }

        public bool Contains(Vec3 x)
        {
            (double a, double b, double d) = Section(x);
            return a > 0 && b > 0 && d > R;
        }

        public bool NearBoundary(Vec3 x)
        {
            (double a, double b, double d) = Section(x);
            return Math.Abs(a) < 1e-4 || Math.Abs(b) < 1e-4 || Math.Abs(d - R) < 1e-4;
        }
    }

    internal static Vec3 Outward(Face f, Vec3 p)
    {
        (double u, double v) = f.Surface.Project(p);
        return f.OutwardNormal(u, v);
    }

    [Fact]
    public void Fully_rounded_bodies_drafted_both_ways_satisfy_steiners_formula()
    {
        // Moulded convex bodies with a parting line: every edge rounded, the corners on the
        // parting line closing in four-sided sphere patches. The reference is Steiner's formula
        // on the inner polytope (every face moved in by r), built by clipping.
        int count = Cases(40), compared = 0;
        for (int i = 0; i < count; i++)
        {
            int seed = 84000 + i;
            var r = new Random(seed);
            double h = Uniform(r, 0.8, 2), rad = Uniform(r, 0.04, 0.15);
            var options = new ExtrudeOptions(Draft: Angle.Deg(Uniform(r, 2, 10)), NeutralOffset: h * Uniform(r, 0.3, 0.7));
            Solid body;
            try
            {
                body = Feature.Extrude(Profile.Polygon(Polygon(r, convex: true)), Workplane.XY, h, options);
            }
            catch (ModelingException)
            {
                continue;
            }

            if (body.Edges.Min(e => (e.End.Point - e.Start.Point).Length) < 4 * rad)
            {
                continue;
            }

            Solid round;
            try
            {
                round = body.Fillet(Edges.All, rad);
            }
            catch (ModelingException e)
            {
                Assert.Fail($"seed {seed}: {e.Message}");
                return;
            }

            List<List<Vec3>> inner = ConvexPolyhedron.Of(Primitives.Box(new Vec3(-9, -9, -9), new Vec3(9, 9, 9)));
            foreach (Face f in body.Faces)
            {
                Vec3 p = f.Loops[0].Coedges[0].StartVertex.Point, n = Outward(f, p);
                inner = ConvexPolyhedron.Clip(inner, p - (n * rad), n);
            }

            double volume = ConvexPolyhedron.Volume(inner) + (ConvexPolyhedron.Area(inner) * rad) + (ConvexPolyhedron.MeanCurvature(inner) * rad * rad) + (4.0 / 3 * Math.PI * Math.Pow(rad, 3));
            Assert.True(round.Validate().IsValid, $"seed {seed}: invalid");
            Assert.True(Math.Abs(volume - round.MassProperties.Volume) < 1e-9 * volume, $"seed {seed}: {round.MassProperties.Volume} vs {volume}");
            compared++;
        }

        output.WriteLine($"{compared} of {count} cases compared.");
        Assert.True(compared > count / 2, $"only {compared} of {count} cases compared");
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
