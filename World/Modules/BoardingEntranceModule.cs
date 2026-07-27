using System.Numerics;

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

        AddSolid(PassageCenter with { Y = -0.05f }, PassageSize(Length, 0.1f, Width, OutwardDirection));
        AddSolid(PassageCenter with { Y = Height + WallThickness / 2f }, PassageSize(Length, WallThickness, Width, OutwardDirection));
        AddSolid(PassageCenter + sideDirection * (Width / 2f - WallThickness / 2f) + Vector3.UnitY * (Height / 2f),
            PassageSize(Length, Height, WallThickness, OutwardDirection));
        AddSolid(PassageCenter - sideDirection * (Width / 2f - WallThickness / 2f) + Vector3.UnitY * (Height / 2f),
            PassageSize(Length, Height, WallThickness, OutwardDirection));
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

    private void AddSolid(Vector3 position, Vector3 size) => objects.Add(new WallObject(position, size));
}
