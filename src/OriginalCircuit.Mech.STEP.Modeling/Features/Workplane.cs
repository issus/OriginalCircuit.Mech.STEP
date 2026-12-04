using OriginalCircuit.Mech.STEP.Geometry;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// A sketch plane: a right-handed <see cref="Geometry.Frame"/> whose X and Y axes carry 2D
/// profile coordinates into 3D and whose Z axis is the plane normal (the default extrusion
/// direction).
/// </summary>
public readonly struct Workplane : IEquatable<Workplane>
{
    /// <summary>Creates a workplane from a frame (its axes must be orthonormal and right-handed).</summary>
    public Workplane(Frame frame) => Frame = frame;

    /// <summary>The world XY plane (normal +Z): the seating plane of a component.</summary>
    public static Workplane XY => new(new Frame(Vec3.Zero, Vec3.UnitX, Vec3.UnitY, Vec3.UnitZ));

    /// <summary>The world XZ plane: profile X → world X, profile Y → world Z, normal −Y.</summary>
    public static Workplane XZ => new(new Frame(Vec3.Zero, Vec3.UnitX, Vec3.UnitZ, -Vec3.UnitY));

    /// <summary>The world YZ plane: profile X → world Y, profile Y → world Z, normal +X.</summary>
    public static Workplane YZ => new(new Frame(Vec3.Zero, Vec3.UnitY, Vec3.UnitZ, Vec3.UnitX));

    /// <summary>The plane's frame.</summary>
    public Frame Frame { get; }

    /// <summary>The plane's origin.</summary>
    public Vec3 Origin => Frame.Origin;

    /// <summary>The plane's unit normal (its Z axis).</summary>
    public Vec3 Normal => Frame.Z;

    /// <summary>The plane moved <paramref name="distance"/> along its normal.</summary>
    public Workplane Offset(double distance) => Translated(Frame.Z * distance);

    /// <summary>The plane moved by a world vector.</summary>
    public Workplane Translated(Vec3 offset) => new(new Frame(Frame.Origin + offset, Frame.X, Frame.Y, Frame.Z));

    /// <summary>The plane with its origin moved within the plane to local point <paramref name="localOrigin"/>.</summary>
    public Workplane MovedTo(Vec2 localOrigin) => new(new Frame(PointAt(localOrigin), Frame.X, Frame.Y, Frame.Z));

    /// <summary>The plane rotated by <paramref name="angle"/> about a world axis through its origin.</summary>
    public Workplane Rotated(Vec3 axis, Angle angle)
    {
        Matrix4 r = Matrix4.Rotation(axis, angle, Frame.Origin);
        return new Workplane(new Frame(Frame.Origin, r.TransformDirection(Frame.X), r.TransformDirection(Frame.Y), r.TransformDirection(Frame.Z)));
    }

    /// <summary>The same plane facing the other way (X kept, Y and the normal reversed).</summary>
    public Workplane Flipped() => new(new Frame(Frame.Origin, Frame.X, -Frame.Y, -Frame.Z));

    /// <summary>
    /// A workplane on a planar face, with its normal pointing out of the solid. The origin is the
    /// face's surface origin, optionally shifted within the plane by <paramref name="origin"/>.
    /// </summary>
    /// <exception cref="ArgumentException">The face is not planar.</exception>
    public static Workplane OnFace(Face planarFace, Vec2? origin = null)
    {
        ArgumentNullException.ThrowIfNull(planarFace);
        if (planarFace.Surface is not PlaneGeom plane)
        {
            throw new ArgumentException($"A workplane needs a planar face, not {planarFace}.", nameof(planarFace));
        }

        Frame f = plane.Frame;
        var wp = new Workplane(planarFace.SameSense ? f : new Frame(f.Origin, f.X, -f.Y, -f.Z));
        return origin is { } o ? wp.MovedTo(o) : wp;
    }

    /// <summary>The world point of local coordinates (x, y) at height <paramref name="z"/> above the plane.</summary>
    public Vec3 PointAt(Vec2 p, double z = 0) => Frame.PointAt(p.X, p.Y, z);

    /// <summary>The world point of local coordinates (x, y, z).</summary>
    public Vec3 PointAt(double x, double y, double z = 0) => Frame.PointAt(x, y, z);

    /// <summary>The world direction of a local in-plane direction.</summary>
    public Vec3 DirectionOf(Vec2 d) => Frame.DirectionAt(d.X, d.Y, 0);

    /// <summary>The local in-plane coordinates of a world point (its projection onto the plane).</summary>
    public Vec2 ToLocal(Vec3 point)
    {
        Vec3 d = point - Frame.Origin;
        return new Vec2(d.Dot(Frame.X), d.Dot(Frame.Y));
    }

    /// <inheritdoc/>
    public bool Equals(Workplane other) =>
        Frame.Origin.Equals(other.Frame.Origin) && Frame.X.Equals(other.Frame.X) && Frame.Y.Equals(other.Frame.Y) && Frame.Z.Equals(other.Frame.Z);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Workplane w && Equals(w);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Frame.Origin, Frame.X, Frame.Y, Frame.Z);

    /// <summary>Equality.</summary>
    public static bool operator ==(Workplane a, Workplane b) => a.Equals(b);

    /// <summary>Inequality.</summary>
    public static bool operator !=(Workplane a, Workplane b) => !a.Equals(b);
}
