using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling.Analysis;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling.Boolean;

/// <summary>
/// A one-to-one map from (the neighbourhood of) a face on its surface to the plane, oriented so
/// that a loop counter-clockwise about the face's outward normal is counter-clockwise in 2D. Loop
/// tracing, containment and interior points of the boolean all work in a face's chart, which is
/// what lets one arrangement algorithm split planar and curved faces alike.
/// </summary>
/// <remarks>
/// <para>The charts used:</para>
/// <list type="bullet">
/// <item>A plane: its own frame.</item>
/// <item>A curved face clear of any singular point: its parameters (u, v), with periodic
/// parameters unwrapped about the middle of the face's range (faces span less than a period, so
/// every point of the face is within half a period of the middle), scaled to roughly unit speed
/// at the middle.</item>
/// <item>A sphere face reaching a pole: stereographic projection from the point diametrically
/// opposite the face's middle, onto the plane through the centre perpendicular to that
/// direction. It is smooth at the poles, and the face (which spans at most 2π/3 around the axis
/// where it reaches a pole) stays well away from the projection point.</item>
/// <item>A cone face reaching the apex: orthographic projection along the axis, one-to-one on a
/// single nappe.</item>
/// </list>
/// <para>
/// Every map but the plane's has its orientation measured once, from the images of the two
/// parameter directions at the face's middle, and is mirrored if needed; each of these maps keeps
/// one orientation over the whole face, so one measurement suffices.
/// </para>
/// </remarks>
internal abstract class SurfaceChart
{
    private bool _mirror;

    /// <summary>The 2D image of a point on (or very near) the surface.</summary>
    public Vec2 To2D(Vec3 p)
    {
        Vec2 q = Map(p);
        return _mirror ? new Vec2(-q.X, q.Y) : q;
    }

    /// <summary>The surface point with a 2D image.</summary>
    public Vec3 To3D(Vec2 q) => Unmap(_mirror ? new Vec2(-q.X, q.Y) : q);

    /// <summary>
    /// False for a point of the surface that the chart cannot map faithfully and that is certainly
    /// not on the face (near a stereographic chart's projection point, or on a cone's other
    /// nappe); such a point is outside the face.
    /// </summary>
    public virtual bool Covers(Vec3 p) => true;

    /// <summary>The same chart with the opposite orientation (for a face that has been reversed).</summary>
    public SurfaceChart Mirrored()
    {
        var copy = (SurfaceChart)MemberwiseClone();
        copy._mirror = !_mirror;
        return copy;
    }

    /// <summary>The chart of a planar face (oriented by its sense).</summary>
    public static SurfaceChart Plane(PlaneGeom plane, bool sameSense) => new PlaneChart(plane, sameSense);

    /// <summary>The chart for a face.</summary>
    public static SurfaceChart For(Face face)
    {
        SurfaceGeom s = face.Surface;
        if (s is PlaneGeom plane)
        {
            return new PlaneChart(plane, face.SameSense);
        }

        // The middle of the face's (unwrapped) parameter range.
        double umin = double.PositiveInfinity, umax = double.NegativeInfinity, vmin = double.PositiveInfinity, vmax = double.NegativeInfinity;
        foreach (Vec2 p in FaceUv.LoopPolygons(face, 64)[0])
        {
            umin = SMath.Min(umin, p.X);
            umax = SMath.Max(umax, p.X);
            vmin = SMath.Min(vmin, p.Y);
            vmax = SMath.Max(vmax, p.Y);
        }

        double uc = (umin + umax) / 2, vc = (vmin + vmax) / 2;
        bool singular = face.Loops.SelectMany(l => l.Coedges).Any(c => FaceUv.IsSingular(s, s.Project(c.StartVertex.Point)));
        SurfaceChart chart = (s, singular) switch
        {
            (SphereGeom sphere, true) => new StereographicChart(sphere, sphere.Evaluate(uc, vc)),
            (ConeGeom cone, true) => new AxialChart(cone, vc),
            _ => new ParameterChart(s, uc, vc),
        };

        chart.Orient(s, face.SameSense, uc, vc);
        return chart;
    }

    protected abstract Vec2 Map(Vec3 p);

    protected abstract Vec3 Unmap(Vec2 q);

    /// <summary>
    /// Mirrors the chart if needed so that it is counter-clockwise about the outward normal: the
    /// parameter directions (∂S/∂u, ∂S/∂v) are counter-clockwise about the natural normal, so the
    /// chart keeps that orientation exactly when their images turn counter-clockwise.
    /// </summary>
    private void Orient(SurfaceGeom s, bool sameSense, double u, double v)
    {
        const double h = 1e-4;
        Vec2 a = Map(s.Evaluate(u, v)), b = Map(s.Evaluate(u + h, v)), c = Map(s.Evaluate(u, v + h));
        _mirror = ((b - a).Cross(c - a) > 0) != sameSense;
    }

    /// <summary>A plane's frame, with Y flipped for a reversed face so that X × Y is the outward normal.</summary>
    private sealed class PlaneChart(PlaneGeom plane, bool sameSense) : SurfaceChart
    {
        private readonly Vec3 _origin = plane.Frame.Origin;
        private readonly Vec3 _x = plane.Frame.X;
        private readonly Vec3 _y = sameSense ? plane.Frame.Y : -plane.Frame.Y;

        protected override Vec2 Map(Vec3 p)
        {
            Vec3 d = p - _origin;
            return new Vec2(d.Dot(_x), d.Dot(_y));
        }

        protected override Vec3 Unmap(Vec2 q) => _origin + (_x * q.X) + (_y * q.Y);
    }

    /// <summary>(u, v) unwrapped about the face's middle and scaled to the surface's speed there.</summary>
    private sealed class ParameterChart : SurfaceChart
    {
        private readonly SurfaceGeom _s;
        private readonly double _uc, _vc, _su, _sv;

        public ParameterChart(SurfaceGeom s, double uc, double vc)
        {
            _s = s;
            _uc = uc;
            _vc = vc;
            (Vec3 du, Vec3 dv) = s.Derivatives(uc, vc);
            _su = SMath.Max(du.Length, 1e-12);
            _sv = SMath.Max(dv.Length, 1e-12);
        }

        protected override Vec2 Map(Vec3 p)
        {
            (double u, double v) = _s.Project(p);
            u = FaceUv.UnwrapNear(u, _uc, _s.PeriodU);
            v = FaceUv.UnwrapNear(v, _vc, _s.PeriodV);
            return new Vec2((u - _uc) * _su, (v - _vc) * _sv);
        }

        protected override Vec3 Unmap(Vec2 q) => _s.Evaluate(_uc + (q.X / _su), _vc + (q.Y / _sv));
    }

    /// <summary>
    /// Stereographic projection from Q = O − R·c (c the unit direction of the face's middle) onto
    /// the plane through the centre O perpendicular to c: the line from Q through P meets it at
    /// X = Q + t·(P − Q) with t = R / ((P − Q)·c). The inverse takes the second meeting point of the
    /// line from Q through X with the sphere: P = Q + s·d, d = X − Q, s = 2R·(c·d)/|d|².
    /// </summary>
    private sealed class StereographicChart : SurfaceChart
    {
        private readonly Vec3 _o, _c, _q, _e1, _e2;
        private readonly double _r;

        public StereographicChart(SphereGeom sphere, Vec3 middle)
        {
            _o = sphere.Frame.Origin;
            _r = sphere.Radius;
            _c = (middle - _o).Normalized();
            _q = _o - (_c * _r);
            Vec3 seed = SMath.Abs(_c.X) < 0.9 ? Vec3.UnitX : Vec3.UnitY;
            _e1 = _c.Cross(seed).Normalized();
            _e2 = _c.Cross(_e1);
        }

        /// <summary>
        /// Every point of the face is within about 90° of c (a face spans at most 2π/3 around the
        /// axis where it reaches a pole), so a point more than 120° away is not on it; the
        /// projection point itself (180°) has no image.
        /// </summary>
        public override bool Covers(Vec3 p) => (p - _o).Dot(_c) > -0.5 * _r;

        protected override Vec2 Map(Vec3 p)
        {
            Vec3 d = p - _q;
            Vec3 x = _q + (d * (_r / d.Dot(_c))) - _o;
            return new Vec2(x.Dot(_e1), x.Dot(_e2));
        }

        protected override Vec3 Unmap(Vec2 q)
        {
            Vec3 d = _o + (_e1 * q.X) + (_e2 * q.Y) - _q;
            return _q + (d * (2 * _r * _c.Dot(d) / d.LengthSquared));
        }
    }

    /// <summary>
    /// A cone seen along its axis: the frame's (x, y); ρ and the polar angle give back (u, v). The
    /// two nappes project onto each other, so the chart covers only the nappe of the face's
    /// middle (v = <paramref name="vc"/>).
    /// </summary>
    private sealed class AxialChart(ConeGeom cone, double vc) : SurfaceChart
    {
        // The apex is at v = −R / tan α; the face lies on the side of it that vc is.
        private readonly double _apex = -cone.Radius / SMath.Tan(cone.SemiAngle);

        public override bool Covers(Vec3 p)
        {
            double v = (p - cone.Frame.Origin).Dot(cone.Frame.Z);
            return (v - _apex) * (vc - _apex) >= -1e-9 * SMath.Max(1, SMath.Abs(_apex));
        }

        protected override Vec2 Map(Vec3 p)
        {
            Vec3 d = p - cone.Frame.Origin;
            return new Vec2(d.Dot(cone.Frame.X), d.Dot(cone.Frame.Y));
        }

        protected override Vec3 Unmap(Vec2 q)
        {
            double rho = q.Length;
            double v = (rho - cone.Radius) / SMath.Tan(cone.SemiAngle);
            return cone.Evaluate(SMath.Atan2(q.Y, q.X), v);
        }
    }
}
