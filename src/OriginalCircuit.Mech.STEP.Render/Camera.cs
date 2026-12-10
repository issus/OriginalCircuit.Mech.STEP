using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Render;

/// <summary>
/// A camera: a view transform plus a projection (perspective or orthographic). Projects world
/// points to screen pixels with an NDC depth in [0, 1] for z-buffering.
/// </summary>
public sealed class Camera
{
    private readonly Matrix4 _viewProj;

    /// <summary>Creates a camera from explicit view and projection matrices.</summary>
    public Camera(Matrix4 view, Matrix4 projection)
    {
        View = view;
        Projection = projection;
        _viewProj = projection * view;

        Matrix4 invView = view.Inverse();
        Eye = invView.TransformPoint(Vec3.Zero);
        Forward = invView.TransformDirection(new Vec3(0, 0, -1)).Normalized();

        // An orthographic projection leaves w alone; a perspective one sets it from the depth.
        IsOrthographic = System.Math.Abs(projection.Transform4(new Vec3(0, 0, -1)).W - projection.Transform4(new Vec3(0, 0, -2)).W) < 1e-12;
    }

    /// <summary>Whether the projection is orthographic (parallel rays along <see cref="Forward"/>).</summary>
    public bool IsOrthographic { get; }

    /// <summary>The direction from <paramref name="point"/> towards the viewer: back along the rays.</summary>
    public Vec3 TowardViewer(Vec3 point) => IsOrthographic ? -Forward : Eye - point;

    /// <summary>The world→view transform.</summary>
    public Matrix4 View { get; }

    /// <summary>The view→clip transform.</summary>
    public Matrix4 Projection { get; }

    /// <summary>The camera position in world space.</summary>
    public Vec3 Eye { get; }

    /// <summary>The world-space view direction (from the eye toward the scene).</summary>
    public Vec3 Forward { get; }

    /// <summary>A right-handed look-at view matrix (camera looks from <paramref name="eye"/> toward <paramref name="target"/>).</summary>
    public static Matrix4 LookAt(Vec3 eye, Vec3 target, Vec3 up)
    {
        Vec3 f = (target - eye).Normalized();
        Vec3 s = f.Cross(up).Normalized();
        Vec3 u = s.Cross(f);
        return new Matrix4(
            s.X, s.Y, s.Z, -s.Dot(eye),
            u.X, u.Y, u.Z, -u.Dot(eye),
            -f.X, -f.Y, -f.Z, f.Dot(eye),
            0, 0, 0, 1);
    }

    /// <summary>A right-handed perspective projection (NDC z in [-1, 1]).</summary>
    public static Matrix4 Perspective(double fovYRadians, double aspect, double near, double far)
    {
        double t = 1.0 / SMath.Tan(fovYRadians / 2);
        return new Matrix4(
            t / aspect, 0, 0, 0,
            0, t, 0, 0,
            0, 0, (far + near) / (near - far), 2 * far * near / (near - far),
            0, 0, -1, 0);
    }

    /// <summary>A centred orthographic projection with the given half-extents.</summary>
    public static Matrix4 Orthographic(double halfWidth, double halfHeight, double near, double far) =>
        new(
            1.0 / halfWidth, 0, 0, 0,
            0, 1.0 / halfHeight, 0, 0,
            0, 0, -2.0 / (far - near), -(far + near) / (far - near),
            0, 0, 0, 1);

    /// <summary>
    /// Builds a perspective camera that frames the world bounding box, viewed from
    /// <paramref name="viewDirection"/> (pointing toward the box).
    /// </summary>
    public static Camera FitPerspective(Vec3 min, Vec3 max, Vec3 viewDirection, Vec3 up, double aspect, double fovYRadians = 0.6)
    {
        Vec3 center = (min + max) * 0.5;
        double radius = SMath.Max((max - min).Length * 0.5, 1e-6);
        double distance = radius / SMath.Sin(fovYRadians / 2) * 1.25;

        Vec3 dir = viewDirection.Normalized();
        Vec3 eye = center - (dir * distance);
        double near = SMath.Max(distance - (radius * 2), radius * 0.01);
        double far = distance + (radius * 2);
        return new Camera(LookAt(eye, center, up), Perspective(fovYRadians, aspect, near, far));
    }

    /// <summary>Builds an orthographic camera framing the bounding box from a direction.</summary>
    public static Camera FitOrthographic(Vec3 min, Vec3 max, Vec3 viewDirection, Vec3 up, double aspect)
    {
        Vec3 center = (min + max) * 0.5;
        double radius = SMath.Max((max - min).Length * 0.5, 1e-6);
        Vec3 dir = viewDirection.Normalized();
        Vec3 eye = center - (dir * radius * 3);

        double half = radius * 1.1;
        double hw = aspect >= 1 ? half * aspect : half;
        double hh = aspect >= 1 ? half : half / aspect;
        return new Camera(LookAt(eye, center, up), Orthographic(hw, hh, radius * 0.01, radius * 6));
    }

    /// <summary>
    /// Projects a world point to screen space. Returns false if the point is behind the camera.
    /// Screen origin is top-left; depth is in [0, 1].
    /// </summary>
    public bool Project(Vec3 world, int width, int height, out double sx, out double sy, out double depth)
    {
        (double x, double y, double z, double w) = _viewProj.Transform4(world);
        if (w <= 1e-9)
        {
            sx = sy = depth = 0;
            return false;
        }

        double ndcX = x / w;
        double ndcY = y / w;
        double ndcZ = z / w;
        sx = (ndcX * 0.5 + 0.5) * width;
        sy = (1 - (ndcY * 0.5 + 0.5)) * height;
        depth = (ndcZ * 0.5) + 0.5;
        return true;
    }
}
