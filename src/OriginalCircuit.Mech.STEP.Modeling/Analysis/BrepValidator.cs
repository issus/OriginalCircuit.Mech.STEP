using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling.Analysis;

/// <summary>
/// Checks that a solid is a valid closed, manifold, outward-oriented B-rep whose geometry agrees
/// with its topology to within the model tolerance. Structural checks run first; the checks that
/// need a sound structure (orientation in parameter space, Euler characteristic, volume) run only
/// when the structure passed, so one root cause does not produce a cascade of reports.
/// </summary>
internal static class BrepValidator
{
    private const int EdgeSamples = 9;

    public static ValidationReport Validate(Solid solid)
    {
        var issues = new List<ValidationIssue>();
        double tol = solid.Tolerance.Linear;

        void Fail(ValidationCheck check, string message, params object[] subjects) =>
            issues.Add(new ValidationIssue(check, message, subjects));

        if (solid.Faces.Count == 0)
        {
            Fail(ValidationCheck.NoFaces, "The solid has no faces.");
            return new ValidationReport(issues, null, null);
        }

        // ---- per-face structure --------------------------------------------------------------
        var uses = new Dictionary<Edge, List<(Face Face, bool Sense)>>(ReferenceEqualityComparer.Instance);
        int innerLoops = 0;
        foreach (Face face in solid.Faces)
        {
            CheckSurface(face, tol, Fail);

            if (face.Loops.Count == 0 || !face.Loops[0].IsOuter || face.Loops.Skip(1).Any(l => l.IsOuter))
            {
                Fail(ValidationCheck.LoopStructure, $"{face} must have exactly one outer loop, listed first.", face);
            }

            innerLoops += face.Loops.Count(l => !l.IsOuter);
            var inFace = new HashSet<Edge>(ReferenceEqualityComparer.Instance);
            foreach (Loop loop in face.Loops)
            {
                if (loop.Coedges.Count < 2)
                {
                    Fail(ValidationCheck.LoopClosed, $"{face} has a loop with {loop.Coedges.Count} coedge(s); at least two are required.", face);
                }

                for (int i = 0; i < loop.Coedges.Count; i++)
                {
                    Coedge ce = loop.Coedges[i];
                    Coedge next = loop.Coedges[(i + 1) % loop.Coedges.Count];
                    if (!ReferenceEquals(ce.EndVertex, next.StartVertex))
                    {
                        Fail(ValidationCheck.LoopClosed, $"{face}: coedge {i} ends at {ce.EndVertex.Point} but the next starts at {next.StartVertex.Point}.", face, ce.Edge);
                    }

                    if (!inFace.Add(ce.Edge))
                    {
                        Fail(ValidationCheck.SeamEdgePresent, $"{face} uses {ce.Edge} twice; closed surfaces must be split instead of seamed.", face, ce.Edge);
                    }

                    if (!uses.TryGetValue(ce.Edge, out List<(Face, bool)>? list))
                    {
                        list = [];
                        uses[ce.Edge] = list;
                    }

                    list.Add((face, ce.SameSense));

                    if (face.Surface.DistanceTo(ce.StartVertex.Point) > tol)
                    {
                        Fail(ValidationCheck.VertexOnSurface, $"{face}: vertex {ce.StartVertex.Point} is {face.Surface.DistanceTo(ce.StartVertex.Point):G3} from the surface.", face, ce.StartVertex);
                    }
                }
            }
        }

        // ---- per-edge checks -----------------------------------------------------------------
        foreach ((Edge edge, List<(Face Face, bool Sense)> list) in uses)
        {
            if (list.Count != 2)
            {
                Fail(ValidationCheck.EdgeUseCount, $"{edge} is used {list.Count} time(s); a closed manifold shell uses every edge exactly twice.", edge);
            }
            else if (list[0].Sense == list[1].Sense)
            {
                Fail(ValidationCheck.CoedgeSenseOpposite, $"{edge} is traversed in the same direction by {list[0].Face} and {list[1].Face}.", edge);
            }

            CheckEdgeGeometry(edge, list.Select(u => u.Face), tol, Fail);
        }

        // ---- whole-shell checks (need sound structure) ---------------------------------------
        if (issues.Count > 0)
        {
            return new ValidationReport(issues, null, null);
        }

        if (!IsConnected(solid, uses))
        {
            Fail(ValidationCheck.Connectivity, "The faces form more than one connected shell.");
        }

        int chi = solid.Vertices.Count - solid.Edges.Count + solid.Faces.Count - innerLoops;
        int? genus = null;
        if (chi > 2 || (2 - chi) % 2 != 0)
        {
            Fail(ValidationCheck.EulerCharacteristic, $"V − E + F − R = {chi} is not 2 − 2g for a whole genus g ≥ 0.");
        }
        else
        {
            genus = (2 - chi) / 2;
        }

        foreach (Face face in solid.Faces)
        {
            List<List<Vec2>> polys = FaceUv.LoopPolygons(face);
            double sense = face.SameSense ? 1 : -1;
            for (int i = 0; i < polys.Count; i++)
            {
                double a = FaceUv.SignedArea(polys[i]) * sense;
                bool outer = face.Loops[i].IsOuter;
                if ((outer && a <= 0) || (!outer && a >= 0))
                {
                    Fail(ValidationCheck.LoopOrientation, $"{face}: the {(outer ? "outer" : "hole")} loop runs the wrong way about the outward normal.", face);
                }
            }
        }

        double? volume = null;
        if (issues.Count == 0)
        {
            volume = solid.MassProperties.Volume;
            if (volume <= 0)
            {
                Fail(ValidationCheck.PositiveVolume, $"The enclosed volume is {volume:G6}; the shell must face outward.");
            }
        }

        return new ValidationReport(issues, genus, volume);
    }

    private static void CheckSurface(Face face, double tol, Action<ValidationCheck, string, object[]> fail)
    {
        string? problem = face.Surface switch
        {
            CylinderGeom c when c.Radius <= tol => "cylinder radius",
            ConeGeom c when c.Radius < 0 => "negative cone radius",
            ConeGeom c when SMath.Abs(c.SemiAngle) <= 0 || SMath.Abs(c.SemiAngle) >= SMath.PI / 2 => "cone semi-angle outside (0, π/2)",
            SphereGeom s when s.Radius <= tol => "sphere radius",
            TorusGeom t when t.MinorRadius <= tol => "torus minor radius",
            TorusGeom t when t.MajorRadius <= t.MinorRadius => "self-intersecting torus (major ≤ minor radius)",
            _ => null,
        };

        if (problem is not null)
        {
            fail(ValidationCheck.DegenerateGeometry, $"{face} has a degenerate surface: {problem}.", [face]);
        }
    }

    private static void CheckEdgeGeometry(Edge edge, IEnumerable<Face> faces, double tol, Action<ValidationCheck, string, object[]> fail)
    {
        if (ReferenceEquals(edge.Start, edge.End))
        {
            fail(ValidationCheck.DegenerateGeometry, $"{edge} is closed (starts and ends at one vertex); split it in two.", [edge]);
            return;
        }

        if (edge.Curve is CircleGeom { Radius: var r } && r <= tol)
        {
            fail(ValidationCheck.DegenerateGeometry, $"{edge} has radius {r:G3}.", [edge]);
            return;
        }

        if (edge.Start.Point.DistanceTo(edge.End.Point) <= tol && edge.Curve is LineGeom)
        {
            fail(ValidationCheck.DegenerateGeometry, $"{edge} has zero length.", [edge]);
            return;
        }

        if (edge.Curve.Period == 0 && !(edge.T1 > edge.T0))
        {
            fail(ValidationCheck.DegenerateGeometry, $"{edge} runs against its curve's parameter (t {edge.T0:G6} → {edge.T1:G6}).", [edge]);
            return;
        }

        double d0 = edge.PointAt(edge.T0).DistanceTo(edge.Start.Point);
        double d1 = edge.PointAt(edge.T1).DistanceTo(edge.End.Point);
        if (d0 > tol || d1 > tol)
        {
            fail(ValidationCheck.VertexOnCurve, $"{edge}: vertices are {d0:G3} / {d1:G3} from the curve ends.", [edge]);
        }

        foreach (Face face in faces)
        {
            double worst = 0;
            for (int i = 0; i < EdgeSamples; i++)
            {
                worst = SMath.Max(worst, face.Surface.DistanceTo(edge.PointAtFraction((double)i / (EdgeSamples - 1))));
            }

            if (worst > tol)
            {
                fail(ValidationCheck.CurveOnSurface, $"{edge} leaves the surface of {face} by up to {worst:G3}.", [edge, face]);
            }
        }
    }

    private static bool IsConnected(Solid solid, Dictionary<Edge, List<(Face Face, bool Sense)>> uses)
    {
        var seen = new HashSet<Face>(ReferenceEqualityComparer.Instance) { solid.Faces[0] };
        var stack = new Stack<Face>();
        stack.Push(solid.Faces[0]);
        while (stack.Count > 0)
        {
            Face f = stack.Pop();
            foreach (Coedge ce in f.Loops.SelectMany(l => l.Coedges))
            {
                foreach ((Face other, _) in uses[ce.Edge])
                {
                    if (seen.Add(other))
                    {
                        stack.Push(other);
                    }
                }
            }
        }

        return seen.Count == solid.Faces.Count;
    }
}
