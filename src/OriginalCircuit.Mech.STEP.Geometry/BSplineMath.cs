namespace OriginalCircuit.Mech.STEP.Geometry;

/// <summary>
/// Core B-spline / NURBS numerics: knot-vector expansion, knot-span location and the Cox–de Boor
/// basis-function recurrence. These are the standard mathematical recurrences (see e.g. Piegl &amp;
/// Tiller, <i>The NURBS Book</i>); the implementation here is original.
/// </summary>
public static class BSplineMath
{
    /// <summary>Expands distinct <paramref name="knots"/> with their <paramref name="multiplicities"/> into the full knot vector.</summary>
    public static double[] ExpandKnots(IReadOnlyList<double> knots, IReadOnlyList<int> multiplicities)
    {
        int total = 0;
        for (int i = 0; i < multiplicities.Count; i++)
        {
            total += multiplicities[i];
        }

        var u = new double[total];
        int k = 0;
        for (int i = 0; i < knots.Count; i++)
        {
            int m = i < multiplicities.Count ? multiplicities[i] : 1;
            for (int j = 0; j < m; j++)
            {
                u[k++] = knots[i];
            }
        }

        return u;
    }

    /// <summary>
    /// Finds the knot span index containing parameter <paramref name="u"/>. <paramref name="n"/>
    /// is the index of the last control point (count − 1) and <paramref name="p"/> the degree.
    /// </summary>
    public static int FindSpan(int n, int p, double u, double[] knots)
    {
        if (u >= knots[n + 1])
        {
            return n;
        }

        if (u <= knots[p])
        {
            return p;
        }

        int low = p;
        int high = n + 1;
        int mid = (low + high) / 2;
        while (u < knots[mid] || u >= knots[mid + 1])
        {
            if (u < knots[mid])
            {
                high = mid;
            }
            else
            {
                low = mid;
            }

            mid = (low + high) / 2;
        }

        return mid;
    }

    /// <summary>
    /// Evaluates the <paramref name="p"/>+1 non-zero basis functions at <paramref name="u"/> for
    /// the given <paramref name="span"/>. Result index <c>i</c> corresponds to control point
    /// <c>span − p + i</c>.
    /// </summary>
    public static double[] BasisFunctions(int span, double u, int p, double[] knots)
    {
        var n = new double[p + 1];
        var left = new double[p + 1];
        var right = new double[p + 1];
        n[0] = 1.0;

        for (int j = 1; j <= p; j++)
        {
            left[j] = u - knots[span + 1 - j];
            right[j] = knots[span + j] - u;
            double saved = 0.0;
            for (int r = 0; r < j; r++)
            {
                double denom = right[r + 1] + left[j - r];
                double temp = denom == 0 ? 0 : n[r] / denom;
                n[r] = saved + (right[r + 1] * temp);
                saved = left[j - r] * temp;
            }

            n[j] = saved;
        }

        return n;
    }

    /// <summary>The valid parameter domain [knots[p], knots[n+1]] for a curve of degree p with n+1 control points.</summary>
    public static (double Min, double Max) Domain(int n, int p, double[] knots) => (knots[p], knots[n + 1]);
}
