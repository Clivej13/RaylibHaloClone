using System.Collections;
using System.Numerics;
using Raylib_cs;

namespace RaylibHaloClone;

public readonly record struct WorldRayHit(float Distance, Vector3 Position, BoundingBox Bounds);

public interface IWorldQuery
{
    bool TryRaycast(Vector3 origin, Vector3 direction, float maximumDistance, out WorldRayHit hit);
}

public static class GeometryMath
{
    private const float DirectionEpsilon = 1e-7f;

    public static bool Intersects(BoundingBox first, BoundingBox second) =>
        first.Min.X <= second.Max.X && first.Max.X >= second.Min.X &&
        first.Min.Y <= second.Max.Y && first.Max.Y >= second.Min.Y &&
        first.Min.Z <= second.Max.Z && first.Max.Z >= second.Min.Z;

    public static bool TryRayBox(Vector3 origin, Vector3 direction, BoundingBox box, float maximumDistance, out float distance)
    {
        distance = 0f;
        if (maximumDistance < 0f || direction.LengthSquared() < DirectionEpsilon) return false;
        direction = Vector3.Normalize(direction);
        float near = 0f;
        float far = maximumDistance;
        if (!ClipAxis(origin.X, direction.X, box.Min.X, box.Max.X, ref near, ref far) ||
            !ClipAxis(origin.Y, direction.Y, box.Min.Y, box.Max.Y, ref near, ref far) ||
            !ClipAxis(origin.Z, direction.Z, box.Min.Z, box.Max.Z, ref near, ref far)) return false;
        distance = near;
        return true;
    }

    private static bool ClipAxis(float origin, float direction, float minimum, float maximum, ref float near, ref float far)
    {
        if (MathF.Abs(direction) < DirectionEpsilon) return origin >= minimum && origin <= maximum;
        float first = (minimum - origin) / direction;
        float second = (maximum - origin) / direction;
        if (first > second) (first, second) = (second, first);
        near = MathF.Max(near, first);
        far = MathF.Min(far, second);
        return near <= far;
    }
}

public readonly struct CollisionBoxEnumerable : IEnumerable<BoundingBox>
{
    private readonly IReadOnlyList<BoundingBox> staticBoxes;
    private readonly IReadOnlyList<Door> doors;

    internal CollisionBoxEnumerable(IReadOnlyList<BoundingBox> staticBoxes, IReadOnlyList<Door> doors)
    {
        this.staticBoxes = staticBoxes;
        this.doors = doors;
    }

    public Enumerator GetEnumerator() => new(staticBoxes, doors);
    IEnumerator<BoundingBox> IEnumerable<BoundingBox>.GetEnumerator() => GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public struct Enumerator : IEnumerator<BoundingBox>
    {
        private readonly IReadOnlyList<BoundingBox> staticBoxes;
        private readonly IReadOnlyList<Door> doors;
        private int index;
        private int doorIndex;

        internal Enumerator(IReadOnlyList<BoundingBox> staticBoxes, IReadOnlyList<Door> doors)
        {
            this.staticBoxes = staticBoxes;
            this.doors = doors;
            index = -1;
            doorIndex = -1;
            Current = default;
        }

        public BoundingBox Current { get; private set; }
        object IEnumerator.Current => Current;
        public bool MoveNext()
        {
            if (++index < staticBoxes.Count)
            {
                Current = staticBoxes[index];
                return true;
            }
            while (++doorIndex < doors.Count)
            {
                if (doors[doorIndex].IsOpen) continue;
                Current = doors[doorIndex].CollisionBox;
                return true;
            }
            return false;
        }
        public void Reset() { index = -1; doorIndex = -1; }
        public void Dispose() { }
    }
}
