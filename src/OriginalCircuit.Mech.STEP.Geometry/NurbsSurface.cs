using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Geometry;

/// <summary>
/// A (possibly rational) tensor-product B-spline surface evaluator. Points are computed in
/// homogeneous coordinates and divided through by weight; normals come from numerically
/// differentiated partial derivatives; parameter inversion (<see cref="ProjectToUv"/>) uses a
/// coarse grid seed refined by Newton iteration.
/// </summary>
public sealed class NurbsSurface : ISurfaceEvaluator
{
    private readonly int _pu;
    private readonly int _pv;
    private readonly double[] _uKnots;
    private readonly double[] _vKnots;
    private readonly Vec3[,] _points;
    private readonly double[,] _weights;
    private readonly int _nu; // last u control-point index
    private readonly int _nv; // last v control-point index
    private readonly bool _uClosed;
    private readonly bool _vClosed;

    /// <summary>Creates a B-spline surface. <paramref name="weights"/> may be null (non-rational).
    /// <paramref name="uClosed"/>/<paramref name="vClosed"/> mark the STEP <c>u_closed</c>/
    /// <c>v_closed</c> flags: a closed direction is periodic, so its boundary seam must be unwrapped
    /// and stitched when tessellating.</summary>
    public NurbsSurface(
        int degreeU,
        int degreeV,
        IReadOnlyList<IReadOnlyList<Vec3>> controlPoints,
        double[] uKnots,
        double[] vKnots,
        IReadOnlyList<IReadOnlyList<double>>? weights = null,
        bool uClosed = false,
        bool vClosed = false)
    {
        _pu = degreeU;
        _pv = degreeV;
        _uKnots = uKnots;
        _vKnots = vKnots;
        _uClosed = uClosed;
        _vClosed = vClosed;

        int rows = controlPoints.Count;
        int cols = rows > 0 ? controlPoints[0].Count : 0;
        _points = new Vec3[rows, cols];
        _weights = new double[rows, cols];
        for (int i = 0; i < rows; i++)
        {
            for (int j = 0; j < cols; j++)
            {
                _points[i, j] = controlPoints[i][j];
                _weights[i, j] = weights is not null && i < weights.Count && j < weights[i].Count ? weights[i][j] : 1.0;
            }
        }

        _nu = rows - 1;
        _nv = cols - 1;
    }

    /// <summary>The valid (u, v) domain.</summary>
    public ((double Min, double Max) U, (double Min, double Max) V) Domain =>
        (BSplineMath.Domain(_nu, _pu, _uKnots), BSplineMath.Domain(_nv, _pv, _vKnots));

    /// <summary>
    /// The number of non-empty knot spans in each direction (a measure of how much the surface can
    /// curve — useful for choosing a tessellation grid resolution).
    /// </summary>
    public (int U, int V) SpanCounts => (SpanCount(_uKnots, _pu, _nu), SpanCount(_vKnots, _pv, _nv));

    private static int SpanCount(double[] knots, int p, int n)
    {
        int spans = 0;
        for (int i = p; i <= n; i++)
        {
            if (knots[i + 1] > knots[i] + 1e-12)
            {
                spans++;
            }
        }

        return System.Math.Max(1, spans);
    }

    /// <inheritdoc/>
    public Vec3 Evaluate(double u, double v)
    {
        ((double uMin, double uMax), (double vMin, double vMax)) = Domain;
        u = SMath.Clamp(u, uMin, uMax);
        v = SMath.Clamp(v, vMin, vMax);

        int uspan = BSplineMath.FindSpan(_nu, _pu, u, _uKnots);
        int vspan = BSplineMath.FindSpan(_nv, _pv, v, _vKnots);
        double[] nu = BSplineMath.BasisFunctions(uspan, u, _pu, _uKnots);
        double[] nv = BSplineMath.BasisFunctions(vspan, v, _pv, _vKnots);

        double x = 0, y = 0, z = 0, w = 0;
        for (int i = 0; i <= _pu; i++)
        {
            int ui = uspan - _pu + i;
            for (int j = 0; j <= _pv; j++)
            {
                int vj = vspan - _pv + j;
                double wij = _weights[ui, vj];
                double b = nu[i] * nv[j] * wij;
                x += b * _points[ui, vj].X;
                y += b * _points[ui, vj].Y;
                z += b * _points[ui, vj].Z;
                w += b;
            }
        }

        return w == 0 ? new Vec3(x, y, z) : new Vec3(x / w, y / w, z / w);
    }

    /// <inheritdoc/>
    public Vec3 Normal(double u, double v)
    {
        ((double uMin, double uMax), (double vMin, double vMax)) = Domain;
        double hu = SMath.Max((uMax - uMin) * 1e-5, 1e-9);
        double hv = SMath.Max((vMax - vMin) * 1e-5, 1e-9);

        Vec3 du = Evaluate(SMath.Min(u + hu, uMax), v) - Evaluate(SMath.Max(u - hu, uMin), v);
        Vec3 dv = Evaluate(u, SMath.Min(v + hv, vMax)) - Evaluate(u, SMath.Max(v - hv, vMin));
        Vec3 n = du.Cross(dv).Normalized();
        return n;
    }

    /// <inheritdoc/>
    public (double U, double V) ProjectToUv(Vec3 worldPoint)
    {
        ((double uMin, double uMax), (double vMin, double vMax)) = Domain;

        // Coarse grid seed. The grid must be fine enough to land in the right knot span before
        // Newton refines: a many-span surface (e.g. a thread, which oscillates once per turn)
        // aliases badly under a fixed 8x8 grid, so Newton starts in the wrong basin and converges
        // to a point on the wrong turn. Scale the seed density to the span count in each direction.
        int gridU = System.Math.Clamp((_nu + 1 - _pu) * 4, 8, 400);
        int gridV = System.Math.Clamp((_nv + 1 - _pv) * 4, 8, 400);
        double bestU = uMin, bestV = vMin, bestDist = double.MaxValue;
        for (int i = 0; i <= gridU; i++)
        {
            double u = uMin + ((uMax - uMin) * i / gridU);
            for (int j = 0; j <= gridV; j++)
            {
                double v = vMin + ((vMax - vMin) * j / gridV);
                double d = (Evaluate(u, v) - worldPoint).LengthSquared;
                if (d < bestDist)
                {
                    bestDist = d;
                    bestU = u;
                    bestV = v;
                }
            }
        }

        // Newton refinement minimising squared distance.
        double hu = SMath.Max((uMax - uMin) * 1e-6, 1e-9);
        double hv = SMath.Max((vMax - vMin) * 1e-6, 1e-9);
        for (int iter = 0; iter < 12; iter++)
        {
            Vec3 s = Evaluate(bestU, bestV);
            Vec3 r = s - worldPoint;
            Vec3 su = (Evaluate(SMath.Min(bestU + hu, uMax), bestV) - Evaluate(SMath.Max(bestU - hu, uMin), bestV)) / (2 * hu);
            Vec3 sv = (Evaluate(bestU, SMath.Min(bestV + hv, vMax)) - Evaluate(bestU, SMath.Max(bestV - hv, vMin))) / (2 * hv);

            double f = r.Dot(su);
            double g = r.Dot(sv);
            double a11 = su.Dot(su);
            double a12 = su.Dot(sv);
            double a22 = sv.Dot(sv);
            double det = (a11 * a22) - (a12 * a12);
            if (SMath.Abs(det) < 1e-18)
            {
                break;
            }

            double du = -((a22 * f) - (a12 * g)) / det;
            double dv = -((a11 * g) - (a12 * f)) / det;
            bestU = SMath.Clamp(bestU + du, uMin, uMax);
            bestV = SMath.Clamp(bestV + dv, vMin, vMax);
            if ((SMath.Abs(du) * a11) + (SMath.Abs(dv) * a22) < 1e-12)
            {
                break;
            }
        }

        return (bestU, bestV);
    }

    /// <inheritdoc/>
    public bool IsPeriodicU(out double period)
    {
        if (!_uClosed)
        {
            period = 0;
            return false;
        }

        ((double uMin, double uMax), _) = Domain;
        period = uMax - uMin;
        return true;
    }

    /// <inheritdoc/>
    public bool IsPeriodicV(out double period)
    {
        if (!_vClosed)
        {
            period = 0;
            return false;
        }

        (_, (double vMin, double vMax)) = Domain;
        period = vMax - vMin;
        return true;
    }
}
