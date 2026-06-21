using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Schema;

namespace OriginalCircuit.Mech.STEP.Geometry;

/// <summary>
/// Builds <see cref="NurbsCurve"/>/<see cref="NurbsSurface"/> evaluators from STEP B-spline
/// entities — both the simple non-rational typed forms and the rational complex instances
/// (<c>(... B_SPLINE_CURVE(..) B_SPLINE_CURVE_WITH_KNOTS(..) RATIONAL_B_SPLINE_CURVE(..) ...)</c>),
/// whose data is spread across several records.
/// </summary>
public static class NurbsBuilder
{
    /// <summary>Builds a curve evaluator from a curve geometry instance, or null if not a B-spline.</summary>
    public static NurbsCurve? TryCurve(StepInstance? geometry, StepModel model)
    {
        switch (geometry)
        {
            case BSplineCurveWithKnots bsk:
            {
                Vec3[] ctrl = bsk.ControlPointsList.Select(Placements.ToVec3).ToArray();
                double[] knots = BSplineMath.ExpandKnots(bsk.Knots, bsk.KnotMultiplicities);
                return new NurbsCurve(bsk.Degree, ctrl, knots);
            }

            case StepComplexInstance complex when Record(complex, "B_SPLINE_CURVE_WITH_KNOTS") is { } withKnots
                                                  && Record(complex, "B_SPLINE_CURVE") is { } basic:
            {
                int degree = ReadInt(basic.Parameters, 0);
                Vec3[] ctrl = ReadPointRefs(basic.Parameters, 1, model);
                int[] mults = ReadInts(withKnots.Parameters, 0);
                double[] knotValues = ReadDoubles(withKnots.Parameters, 1);
                double[] knots = BSplineMath.ExpandKnots(knotValues, mults);
                double[]? weights = Record(complex, "RATIONAL_B_SPLINE_CURVE") is { } rational
                    ? ReadDoubles(rational.Parameters, 0)
                    : null;
                return new NurbsCurve(degree, ctrl, knots, weights);
            }

            default:
                return null;
        }
    }

    /// <summary>Builds a surface evaluator from a surface geometry instance, or null if not a B-spline.</summary>
    public static NurbsSurface? TrySurface(StepInstance? geometry, StepModel model)
    {
        switch (geometry)
        {
            case BSplineSurfaceWithKnots bss:
            {
                Vec3[][] ctrl = bss.ControlPointsList.Select(row => row.Select(Placements.ToVec3).ToArray()).ToArray();
                double[] uKnots = BSplineMath.ExpandKnots(bss.UKnots, bss.UMultiplicities);
                double[] vKnots = BSplineMath.ExpandKnots(bss.VKnots, bss.VMultiplicities);
                return new NurbsSurface(
                    bss.UDegree, bss.VDegree, ctrl, uKnots, vKnots,
                    uClosed: bss.UClosed == StepLogical.True, vClosed: bss.VClosed == StepLogical.True);
            }

            case StepComplexInstance complex when Record(complex, "B_SPLINE_SURFACE_WITH_KNOTS") is { } withKnots
                                                  && Record(complex, "B_SPLINE_SURFACE") is { } basic:
            {
                int uDeg = ReadInt(basic.Parameters, 0);
                int vDeg = ReadInt(basic.Parameters, 1);
                Vec3[][] ctrl = ReadPointGrid(basic.Parameters, 2, model);
                int[] uMults = ReadInts(withKnots.Parameters, 0);
                int[] vMults = ReadInts(withKnots.Parameters, 1);
                double[] uKnots = BSplineMath.ExpandKnots(ReadDoubles(withKnots.Parameters, 2), uMults);
                double[] vKnots = BSplineMath.ExpandKnots(ReadDoubles(withKnots.Parameters, 3), vMults);
                double[][]? weights = Record(complex, "RATIONAL_B_SPLINE_SURFACE") is { } rational
                    ? ReadDoubleGrid(rational.Parameters, 0)
                    : null;
                // In the complex form the B_SPLINE_SURFACE record has no leading name, so
                // u_closed/v_closed are parameters 4 and 5.
                return new NurbsSurface(
                    uDeg, vDeg, ctrl, uKnots, vKnots, weights,
                    uClosed: ReadLogicalTrue(basic.Parameters, 4), vClosed: ReadLogicalTrue(basic.Parameters, 5));
            }

            default:
                return null;
        }
    }

    private static StepSimpleRecord? Record(StepComplexInstance complex, string keyword)
    {
        foreach (StepSimpleRecord r in complex.Records)
        {
            if (string.Equals(r.Keyword, keyword, StringComparison.Ordinal))
            {
                return r;
            }
        }

        return null;
    }

    private static int ReadInt(IReadOnlyList<StepValue> p, int i) =>
        i < p.Count && p[i] is StepInteger v ? (int)v.Value : 0;

    private static bool ReadLogicalTrue(IReadOnlyList<StepValue> p, int i) =>
        i < p.Count && p[i] is StepEnumeration e && string.Equals(e.Name, "T", StringComparison.Ordinal);

    private static int[] ReadInts(IReadOnlyList<StepValue> p, int i) =>
        i < p.Count && p[i] is StepList list
            ? list.Items.Select(x => x is StepInteger n ? (int)n.Value : 0).ToArray()
            : [];

    private static double[] ReadDoubles(IReadOnlyList<StepValue> p, int i) =>
        i < p.Count && p[i] is StepList list
            ? list.Items.Select(ToDouble).ToArray()
            : [];

    private static double[][] ReadDoubleGrid(IReadOnlyList<StepValue> p, int i) =>
        i < p.Count && p[i] is StepList outer
            ? outer.Items.Select(row => row is StepList inner ? inner.Items.Select(ToDouble).ToArray() : []).ToArray()
            : [];

    private static Vec3[] ReadPointRefs(IReadOnlyList<StepValue> p, int i, StepModel model) =>
        i < p.Count && p[i] is StepList list
            ? list.Items.Select(x => Resolve(x, model)).ToArray()
            : [];

    private static Vec3[][] ReadPointGrid(IReadOnlyList<StepValue> p, int i, StepModel model) =>
        i < p.Count && p[i] is StepList outer
            ? outer.Items.Select(row => row is StepList inner ? inner.Items.Select(x => Resolve(x, model)).ToArray() : []).ToArray()
            : [];

    private static Vec3 Resolve(StepValue v, StepModel model) =>
        v is StepReference r ? Placements.ToVec3(model.Resolve<CartesianPoint>(r.Id)) : Vec3.Zero;

    private static double ToDouble(StepValue v) => v switch
    {
        StepReal r => r.Value,
        StepInteger n => n.Value,
        _ => 0.0,
    };
}
