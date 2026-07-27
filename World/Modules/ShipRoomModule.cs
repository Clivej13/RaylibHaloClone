using System.Numerics;
using Raylib_cs;

namespace RaylibHaloClone;

[Flags]
public enum RoomDoorwaySides
{
    None = 0,
    North = 1,
    East = 2,
    South = 4,
    West = 8
}

public enum RoomVisualProfile
{
    Standard,
    Quarters,
    Mess,
    Medical,
    Weapons,
    Training,
    Galley,
    Cargo,
    Lift,
    Reactor,
    Engine,
    Passage
}

public sealed record ShipRoomDefinition(
    string Id,
    string DisplayName,
    float Width,
    float Depth,
    float Height,
    ModuleFacing Facing,
    RoomDoorwaySides DoorwaySides,
    RoomVisualProfile VisualProfile = RoomVisualProfile.Standard,
    Color? DetailColor = null);

/// <summary>A reusable rectangular ship room. Only requested doorway sides are cut out of its walls.</summary>
public sealed class ShipRoomModule
{
    public const float WallThickness = 0.35f;
    public const float DoorWidth = 2.2f;
    public const float DoorHeight = 2.7f;
    private const float FloorThickness = 0.1f;

    private readonly List<ILevelObject> objects = new();
    private readonly Dictionary<RoomDoorwaySides, ModuleConnectionPoint> connectionPoints = new();

    public ShipRoomModule(Vector3 origin, ShipRoomDefinition definition)
    {
        Origin = origin;
        Definition = definition;
        if (definition.Width <= DoorWidth || definition.Depth <= DoorWidth || definition.Height <= DoorHeight)
            throw new ArgumentException("Room dimensions must leave space around and above a doorway.", nameof(definition));
        BuildGeometry();
        BuildPlaceholderDetails();
    }

    public Vector3 Origin { get; }
    public ShipRoomDefinition Definition { get; }
    public IReadOnlyList<ILevelObject> Objects => objects;
    public IReadOnlyDictionary<RoomDoorwaySides, ModuleConnectionPoint> ConnectionPoints => connectionPoints;
    public ModuleConnectionPoint Connection(RoomDoorwaySides side) => connectionPoints[side];

    public Vector3 TransformPoint(Vector3 local) => Origin + TransformDirection(local);
    public Vector3 TransformDirection(Vector3 local) => Definition.Facing switch
    {
        ModuleFacing.North => local,
        ModuleFacing.East => new(local.Z, local.Y, -local.X),
        ModuleFacing.South => new(-local.X, local.Y, -local.Z),
        ModuleFacing.West => new(-local.Z, local.Y, local.X),
        _ => local
    };

    public Vector3 TransformSize(Vector3 local) => Definition.Facing is ModuleFacing.East or ModuleFacing.West
        ? new(local.Z, local.Y, local.X)
        : local;

    private void BuildGeometry()
    {
        float width = Definition.Width;
        float depth = Definition.Depth;
        float height = Definition.Height;
        AddSolid(new(0f, -FloorThickness / 2f, 0f), new(width, FloorThickness, depth), FloorColor());
        AddSolid(new(0f, height + WallThickness / 2f, 0f), new(width, WallThickness, depth));
        AddWall(RoomDoorwaySides.North, width, new(0f, height / 2f, -depth / 2f + WallThickness / 2f), Vector3.UnitX);
        AddWall(RoomDoorwaySides.South, width, new(0f, height / 2f, depth / 2f - WallThickness / 2f), Vector3.UnitX);
        AddWall(RoomDoorwaySides.West, depth, new(-width / 2f + WallThickness / 2f, height / 2f, 0f), Vector3.UnitZ);
        AddWall(RoomDoorwaySides.East, depth, new(width / 2f - WallThickness / 2f, height / 2f, 0f), Vector3.UnitZ);
    }

    private void AddWall(RoomDoorwaySides side, float length, Vector3 center, Vector3 along)
    {
        bool doorway = Definition.DoorwaySides.HasFlag(side);
        if (!doorway)
        {
            AddSolid(center, along == Vector3.UnitX ? new(length, Definition.Height, WallThickness) : new(WallThickness, Definition.Height, length));
            return;
        }

        float segment = (length - DoorWidth) / 2f;
        Vector3 first = center - along * (DoorWidth / 2f + segment / 2f);
        Vector3 second = center + along * (DoorWidth / 2f + segment / 2f);
        Vector3 segmentSize = along == Vector3.UnitX ? new(segment, Definition.Height, WallThickness) : new(WallThickness, Definition.Height, segment);
        AddSolid(first, segmentSize);
        AddSolid(second, segmentSize);

        float lintelHeight = Definition.Height - DoorHeight;
        Vector3 lintelSize = along == Vector3.UnitX ? new(DoorWidth, lintelHeight, WallThickness) : new(WallThickness, lintelHeight, DoorWidth);
        AddSolid(center with { Y = DoorHeight + lintelHeight / 2f }, lintelSize);
        AddConnectionPoint(side, center with { Y = DoorHeight / 2f });
    }

    private void AddConnectionPoint(RoomDoorwaySides side, Vector3 localPosition)
    {
        Vector3 normal = side switch
        {
            RoomDoorwaySides.North => -Vector3.UnitZ,
            RoomDoorwaySides.East => Vector3.UnitX,
            RoomDoorwaySides.South => Vector3.UnitZ,
            RoomDoorwaySides.West => -Vector3.UnitX,
            _ => throw new ArgumentOutOfRangeException(nameof(side))
        };
        Vector3 size = MathF.Abs(normal.X) > 0.5f
            ? new(WallThickness, DoorHeight, DoorWidth)
            : new(DoorWidth, DoorHeight, WallThickness);
        Vector3 buttonOffset = MathF.Abs(normal.X) > 0.5f
            ? new(0f, -DoorHeight / 2f + 1.15f, DoorWidth / 2f + 0.45f)
            : new(DoorWidth / 2f + 0.45f, -DoorHeight / 2f + 1.15f, 0f);
        connectionPoints.Add(side, new ModuleConnectionPoint($"{Definition.Id}-{side.ToString().ToLowerInvariant()}",
            TransformPoint(localPosition), TransformSize(size), TransformDirection(normal), TransformDirection(buttonOffset)));
    }

    private void BuildPlaceholderDetails()
    {
        if (Definition.VisualProfile is RoomVisualProfile.Passage or RoomVisualProfile.Lift) return;
        Color color = Definition.DetailColor ?? new Color(82, 96, 116, 255);
        switch (Definition.VisualProfile)
        {
            case RoomVisualProfile.Quarters:
            case RoomVisualProfile.Medical:
                AddProp(new(-Definition.Width * 0.22f, 0.35f, 0f), new(2.4f, 0.7f, 1.1f), color);
                AddProp(new(Definition.Width * 0.22f, 0.4f, 0f), new(1.2f, 0.8f, 1.2f), color);
                break;
            case RoomVisualProfile.Mess:
                AddProp(new(0f, 0.4f, 0f), new(2.8f, 0.8f, 1.2f), color);
                break;
            case RoomVisualProfile.Weapons:
            case RoomVisualProfile.Galley:
                AddProp(new(0f, 0.7f, -Definition.Depth * 0.3f), new(Definition.Width * 0.55f, 1.4f, 0.7f), color);
                break;
            case RoomVisualProfile.Training:
                AddProp(new(0f, 0.55f, 0f), new(1.2f, 1.1f, 1.2f), color);
                break;
            case RoomVisualProfile.Cargo:
                for (int layer = 0; layer < 3; layer++)
                for (int column = -1; column <= 1; column++)
                    AddProp(new(column * 1.5f, 0.6f + layer * 1.2f, 0f), new(1.35f, 1.15f, 1.8f), color);
                break;
            case RoomVisualProfile.Reactor:
                AddProp(new(0f, 2f, 0f), new(2.5f, 4f, 2.5f), color);
                break;
            case RoomVisualProfile.Engine:
                AddProp(new(0f, 1.3f, 0f), new(4.5f, 2.6f, 2.8f), color);
                break;
            default:
                AddProp(new(0f, 0.5f, 0f), new(1.5f, 1f, 1.5f), color);
                break;
        }
    }

    private Color FloorColor() => Definition.VisualProfile == RoomVisualProfile.Passage
        ? new Color(50, 62, 76, 255)
        : new Color(40, 46, 56, 255);
    private void AddSolid(Vector3 position, Vector3 size, Color? color = null) => objects.Add(new SolidBoxLevelObject(
        "Room geometry", TransformPoint(position), TransformSize(size),
        lightsOn => color ?? (lightsOn ? Level.LitWallColor : Level.DarkWallColor), _ => Color.DarkGray));
    private void AddProp(Vector3 position, Vector3 size, Color color) => objects.Add(new SolidBoxLevelObject(
        $"{Definition.DisplayName} placeholder", TransformPoint(position), TransformSize(size),
        lightsOn => lightsOn ? color : new Color((byte)(color.R / 2), (byte)(color.G / 2), (byte)(color.B / 2), color.A), _ => Color.Black));
}
