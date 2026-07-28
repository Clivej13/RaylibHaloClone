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

        BuildFloorDetails(sideDirection);
        BuildWallDetails(sideDirection);
        BuildCeilingDetails(sideDirection);
        BuildDamageProgression(sideDirection);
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
    private static readonly Color ReinforcementColor = new(72, 78, 65, 255);
    private static readonly Color PanelColor = new(64, 70, 58, 255);
    private static readonly Color ExposedMetalColor = new(91, 86, 67, 255);
    private static readonly Color ScorchColor = new(17, 16, 14, 255);
    private static readonly Color ConduitColor = new(83, 65, 42, 255);

    private void BuildFloorDetails(Vector3 sideDirection)
    {
        // Shallow plates sit above the structural floor. Their narrow gaps and divider bars
        // make the passage read as a fabricated deck without affecting player collision.
        const int segmentCount = 8;
        float segmentLength = Length / segmentCount - 0.06f;
        for (int index = 0; index < segmentCount; index++)
        {
            float along = -Length / 2f + (index + 0.5f) * (Length / segmentCount);
            AddDetail("Connector Floor Plate", DetailPosition(sideDirection, along, 0.035f, 0f),
                PassageSize(segmentLength, 0.03f, Width - WallThickness * 2f - 0.12f, OutwardDirection), TubeFloorColor);
        }

        for (int index = 1; index < segmentCount; index++)
        {
            float along = -Length / 2f + index * (Length / segmentCount);
            AddDetail("Floor Divider", DetailPosition(sideDirection, along, 0.065f, 0f),
                PassageSize(0.035f, 0.025f, Width - WallThickness * 2f - 0.08f, OutwardDirection), ExposedMetalColor);
        }
    }

    private void BuildWallDetails(Vector3 sideDirection)
    {
        float innerWall = Width / 2f - WallThickness;
        const float detailDepth = 0.07f;

        // Continuous lower reinforcement rails protect both sides while leaving the walkway clear.
        foreach (float side in new[] { -1f, 1f })
        {
            AddDetail("Lower Wall Reinforcement", DetailPosition(sideDirection, 0f, 0.38f, side * (innerWall - detailDepth / 2f - 0.02f)),
                PassageSize(Length - 0.16f, 0.22f, detailDepth, OutwardDirection), ReinforcementColor);

            // Panels are increasingly incomplete toward negative local distance (the ship).
            AddWallPanel(sideDirection, side, 1.48f, 1.43f, 0.62f, 1.25f, innerWall, detailDepth, PanelColor);
            AddWallPanel(sideDirection, side, 0.76f, 1.43f, 0.57f, 1.25f, innerWall, detailDepth, PanelColor);
            AddWallPanel(sideDirection, side, 0.08f, 1.48f, 0.48f, 1.05f, innerWall, detailDepth, ReinforcementColor);
            AddWallPanel(sideDirection, side, -0.51f, 1.32f, 0.33f, 0.72f, innerWall, detailDepth, ExposedMetalColor);

            // Side-wall service runs break up as they approach the torn ship end.
            AddDetail("Wall Conduit", DetailPosition(sideDirection, 0.72f, 2.47f, side * (innerWall - 0.075f)),
                PassageSize(2.35f, 0.055f, 0.055f, OutwardDirection), ConduitColor);
            AddDetail("Exposed Wall Conduit", DetailPosition(sideDirection, -0.78f, 2.47f, side * (innerWall - 0.075f)),
                PassageSize(0.48f, 0.055f, 0.055f, OutwardDirection), ExposedMetalColor);

            // Closely spaced pod-end clamps emphasize that this end remains firmly mounted.
            foreach (float along in new[] { 1.25f, 1.62f })
                AddDetail("Pod Mounting Clamp", DetailPosition(sideDirection, along, 2.47f, side * (innerWall - 0.115f)),
                    PassageSize(0.09f, 0.18f, 0.13f, OutwardDirection), ReinforcementColor);
        }

        // Four transverse ribs: paired uprights and an overhead cross member.
        foreach (float along in new[] { 1.65f, 0.62f, -0.42f, -1.38f })
        {
            foreach (float side in new[] { -1f, 1f })
                AddDetail("Connector Rib", DetailPosition(sideDirection, along, Height / 2f, side * (innerWall - 0.06f)),
                    PassageSize(0.13f, Height - 0.14f, 0.12f, OutwardDirection), ReinforcementColor);
            AddDetail("Connector Rib", DetailPosition(sideDirection, along, Height - 0.09f, 0f),
                PassageSize(0.13f, 0.14f, Width - WallThickness * 2f - 0.04f, OutwardDirection), ReinforcementColor);
        }
    }

    private void BuildCeilingDetails(Vector3 sideDirection)
    {
        foreach (float along in new[] { 1.13f, 0.12f, -0.78f })
            AddDetail("Ceiling Brace", DetailPosition(sideDirection, along, Height - 0.12f, 0f),
                PassageSize(0.22f, 0.16f, Width - WallThickness * 2f - 0.22f, OutwardDirection), ExposedMetalColor);

        // The shipward brace is split around a dark, battered ceiling patch.
        float clearWidth = Width - WallThickness * 2f;
        AddDetail("Damaged Ceiling", DetailPosition(sideDirection, -1.43f, Height - 0.055f, 0f),
            PassageSize(0.72f, 0.07f, clearWidth - 0.16f, OutwardDirection), ScorchColor);
        foreach (float side in new[] { -1f, 1f })
            AddDetail("Broken Ceiling Brace", DetailPosition(sideDirection, -1.43f, Height - 0.15f, side * clearWidth * 0.31f),
                PassageSize(0.18f, 0.18f, clearWidth * 0.25f, OutwardDirection), ExposedMetalColor);
    }

    private void BuildDamageProgression(Vector3 sideDirection)
    {
        float innerWall = Width / 2f - WallThickness;
        // Empty panel bays at the ship end are described by exposed studs and blackened backing.
        foreach (float side in new[] { -1f, 1f })
        {
            float wallSide = side * (innerWall - 0.065f);
            AddDetail("Scorched Panel Bay", DetailPosition(sideDirection, -1.23f, 1.47f, side * (innerWall - 0.035f)),
                PassageSize(1.18f, 1.65f, 0.03f, OutwardDirection), ScorchColor);
            foreach (float along in new[] { -0.78f, -1.28f, -1.72f })
                AddDetail("Exposed Internal Frame", DetailPosition(sideDirection, along, 1.47f, wallSide),
                    PassageSize(0.09f, 1.78f, 0.09f, OutwardDirection), ExposedMetalColor);
            AddDetail("Exposed Internal Frame", DetailPosition(sideDirection, -1.25f, 0.64f, wallSide),
                PassageSize(1.12f, 0.09f, 0.09f, OutwardDirection), ExposedMetalColor);
            AddDetail("Exposed Internal Frame", DetailPosition(sideDirection, -1.25f, 2.28f, wallSide),
                PassageSize(1.12f, 0.09f, 0.09f, OutwardDirection), ExposedMetalColor);

            AddDetail("Broken Ship-End Frame", DetailPosition(sideDirection, -1.82f, 1.5f, side * (innerWall - 0.13f)),
                PassageSize(0.24f, 2.35f, 0.22f, OutwardDirection), ReinforcementColor);
            AddDetail("Scorch Block", DetailPosition(sideDirection, -1.66f, 0.3f, side * (innerWall - 0.2f)),
                PassageSize(0.38f, 0.42f, 0.28f, OutwardDirection), ScorchColor);
            AddDetail("Ship-End Debris", DetailPosition(sideDirection, -1.42f, 0.13f, side * (innerWall - 0.32f)),
                PassageSize(0.46f, 0.18f, 0.34f, OutwardDirection), ExposedMetalColor);
        }
    }

    private void AddWallPanel(Vector3 sideDirection, float side, float along, float y, float length, float height,
        float innerWall, float depth, Color color) => AddDetail("Connector Wall Panel",
        DetailPosition(sideDirection, along, y, side * (innerWall - depth / 2f - 0.02f)),
        PassageSize(length, height, depth, OutwardDirection), color);

    private Vector3 DetailPosition(Vector3 sideDirection, float along, float y, float side) =>
        PassageCenter + OutwardDirection * along + sideDirection * side + Vector3.UnitY * y;

    private void AddDetail(string name, Vector3 position, Vector3 size, Color color) => objects.Add(new BoxLevelObject(
        name, position, size, lightsOn => lightsOn ? color : Dim(color), _ => TubeWireColor));

    private void AddSolid(Vector3 position, Vector3 size, Color color) => objects.Add(new SolidBoxLevelObject(
        "Boarding Connector Structure", position, size,
        lightsOn => lightsOn ? color : Dim(color), _ => TubeWireColor));

    private static Color Dim(Color color) => new((byte)(color.R * 0.38f), (byte)(color.G * 0.38f),
        (byte)(color.B * 0.38f), color.A);
}
