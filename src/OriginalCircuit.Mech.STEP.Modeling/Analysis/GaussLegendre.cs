using System.Collections.Concurrent;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling.Analysis;

/// <summary>
/// Gauss–Legendre quadrature rules on [−1, 1]. An n-point rule integrates polynomials of degree
/// 2n − 1 exactly. Nodes are the roots of the Legendre polynomial Pₙ, found by Newton iteration
/// on the three-term recurrence (j·Pⱼ = (2j − 1)·x·Pⱼ₋₁ − (j − 1)·Pⱼ₋₂); weights are
/// wᵢ = 2 / ((1 − xᵢ²)·Pₙ'(xᵢ)²).
/// </summary>
internal static class GaussLegendre
{
    private static readonly ConcurrentDictionary<int, (double[] Nodes, double[] Weights)> Cache = new();

    /// <summary>The n-point rule: ascending nodes and their weights.</summary>
    public static (double[] Nodes, double[] Weights) Rule(int n) => Cache.GetOrAdd(n, Compute);

    private static (double[] Nodes, double[] Weights) Compute(int n)
    {
        var x = new double[n];
        var w = new double[n];
        int m = (n + 1) / 2;
        for (int i = 1; i <= m; i++)
        {
            double z = SMath.Cos(SMath.PI * (i - 0.25) / (n + 0.5));
            double pp;
            while (true)
            {
                double p1 = 1, p2 = 0;
                for (int j = 1; j <= n; j++)
                {
                    double p3 = p2;
                    p2 = p1;
                    p1 = (((2 * j) - 1) * z * p2 - ((j - 1) * p3)) / j;
                }

                pp = n * ((z * p1) - p2) / ((z * z) - 1);
                double z1 = z;
                z = z1 - (p1 / pp);
                if (SMath.Abs(z - z1) < 1e-15)
                {
                    break;
                }
            }

            x[i - 1] = -z;
            x[n - i] = z;
            w[i - 1] = 2 / ((1 - (z * z)) * pp * pp);
            w[n - i] = w[i - 1];
        }

        return (x, w);
    }
}
