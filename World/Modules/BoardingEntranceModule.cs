using System.Numerics;
using Raylib_cs;

namespace RaylibHaloClone;

/// <summary>A short damaged exterior passage between a ship-spine opening and the bespoke boarding pod door.</summary>
public sealed class BoardingEntranceModule
{
    private const float Length = 4f;
    private const float Width = 2.8f;
    private const float Height = 3.2f;
    private const float WallThickness = ShipRoomModule.WallThickness;
    private const float PodDepth = 5f;
    private readonly List<ILevelObject> objects = new();

    public BoardingEntranceModule(ModuleConnectionPoint shipEntrance)
    {
        if (MathF.Abs(shipEntrance.OutwardNormal.Y) > 0.01f)
            throw new ArgumentException("The boarding entrance must be on a horizontal exterior wall.", nameof(shipEntrance));

        ShipEntrance = shipEntrance;
        OutwardDirection = shipEntrance.OutwardNormal;
        InwardDirection = -OutwardDirection;
        Vector3 sideDirection = Vector3.Cross(Vector3.UnitY, OutwardDirection);
        PassageCenter = shipEntrance.Position with { Y = 0f } + OutwardDirection * (Length / 2f + WallThickness / 2f);

        // The pod's local +Z exit faces back through the passage toward the ship.
        PodFacing = FacingForDirection(InwardDirection);
        Vector3 podDoorPosition = shipEntrance.Position + OutwardDirection * (Length + WallThickness);
        PodOrigin = (podDoorPosition - InwardDirection * (PodDepth / 2f - WallThickness / 2f)) with { Y = 0f };
        CrashSiteOrigin = PassageCenter;
        CrashSiteFacing = FacingForNegativeZ(OutwardDirection);

        AddSolid(PassageCenter with { Y = -0.05f }, PassageSize(Length, 0.1f, Width, OutwardDirection), TubeFloorColor);
        AddSolid(PassageCenter with { Y = Height + WallThickness / 2f }, PassageSize(Length, WallThickness, Width, OutwardDirection), TubeCeilingColor);
        AddSolid(PassageCenter + sideDirection * (Width / 2f - WallThickness / 2f) + Vector3.UnitY * (Height / 2f),
            PassageSize(Length, Height, WallThickness, OutwardDirection), TubeWallColor);
        AddSolid(PassageCenter - sideDirection * (Width / 2f - WallThickness / 2f) + Vector3.UnitY * (Height / 2f),
            PassageSize(Length, Height, WallThickness, OutwardDirection), TubeWallColor);
    }

    public ModuleConnectionPoint ShipEntrance { get; }
    public Vector3 OutwardDirection { get; }
    public Vector3 InwardDirection { get; }
    public Vector3 PassageCenter { get; }
    public Vector3 PodOrigin { get; }
    public ModuleFacing PodFacing { get; }
    public Vector3 CrashSiteOrigin { get; }
    public ModuleFacing CrashSiteFacing { get; }
    public IReadOnlyList<ILevelObject> Objects => objects;

    private static Vector3 PassageSize(float length, float height, float width, Vector3 outward) => MathF.Abs(outward.X) > 0.5f
        ? new(length, height, width)
        : new(width, height, length);

    private static ModuleFacing FacingForDirection(Vector3 direction)
    {
        if (direction.X > 0.5f) return ModuleFacing.East;
        if (direction.X < -0.5f) return ModuleFacing.West;
        if (direction.Z > 0.5f) return ModuleFacing.North;
        return ModuleFacing.South;
    }

    private static ModuleFacing FacingForNegativeZ(Vector3 direction)
    {
        if (direction.X > 0.5f) return ModuleFacing.West;
        if (direction.X < -0.5f) return ModuleFacing.East;
        if (direction.Z > 0.5f) return ModuleFacing.South;
        return ModuleFacing.North;
    }

    // The connector uses the pod's charcoal/olive family rather than the cleaner ship
    // corridor colors. Only the renderer changes; these remain the same four solid boxes.
    private static readonly Color TubeFloorColor = new(38, 42, 36, 255);
    private static readonly Color TubeWallColor = new(53, 58, 49, 255);
    private static readonly Color TubeCeilingColor = new(31, 35, 31, 255);
    private static readonly Color TubeWireColor = new(20, 23, 21, 255);

    private void AddSolid(Vector3 position, Vector3 size, Color color) => objects.Add(new SolidBoxLevelObject(
        "Boarding Connector Structure", position, size,
        lightsOn => lightsOn ? color : Dim(color), _ => TubeWireColor));

    private static Color Dim(Color color) => new((byte)(color.R * 0.38f), (byte)(color.G * 0.38f),
        (byte)(color.B * 0.38f), color.A);
}
