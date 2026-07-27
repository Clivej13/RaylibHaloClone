using System.Numerics;
using Raylib_cs;

namespace RaylibHaloClone;

/// <summary>A straight north/south ship spine with data-selected side openings at aligned row centres.</summary>
public sealed class ShipCorridorModule
{
    public const float Width = 4f;
    private const float Height = 3.2f;
    private const float WallThickness = ShipRoomModule.WallThickness;
    private const float DoorWidth = ShipRoomModule.DoorWidth;
    private const float DoorHeight = ShipRoomModule.DoorHeight;
    private readonly List<ILevelObject> objects = new();
    private readonly Dictionary<string, ModuleConnectionPoint> connectionPoints = new();

    public ShipCorridorModule(string id, Vector3 origin, float length, IReadOnlyList<float> rowOffsets,
        IReadOnlySet<int> westDoorRows, IReadOnlySet<int> eastDoorRows, bool northDoor = true, bool southDoor = true)
    {
        Id = id;
        Origin = origin;
        Length = length;
        BuildSide(-1f, "west", westDoorRows, rowOffsets);
        BuildSide(1f, "east", eastDoorRows, rowOffsets);
        BuildEnd(-1f, "north", northDoor);
        BuildEnd(1f, "south", southDoor);
        AddSolid(new(0f, -0.05f, 0f), new(Width, 0.1f, length));
        AddSolid(new(0f, Height + WallThickness / 2f, 0f), new(Width, WallThickness, length));
    }

    public string Id { get; }
    public Vector3 Origin { get; }
    public float Length { get; }
    public IReadOnlyList<ILevelObject> Objects => objects;
    public IReadOnlyDictionary<string, ModuleConnectionPoint> ConnectionPoints => connectionPoints;
    public ModuleConnectionPoint Connection(string side, int? row = null) => connectionPoints[row is null ? side : $"{side}-{row}"];

    private void BuildSide(float sign, string side, IReadOnlySet<int> doorRows, IReadOnlyList<float> offsets)
    {
        float x = sign * (Width / 2f - WallThickness / 2f);
        var openings = doorRows.Select(row => (Row: row, Center: offsets[row])).OrderBy(item => item.Center).ToArray();
        float cursor = -Length / 2f;
        foreach (var opening in openings)
        {
            AddSideSegment(x, cursor, opening.Center - DoorWidth / 2f);
            cursor = opening.Center + DoorWidth / 2f;
            float lintelHeight = Height - DoorHeight;
            AddSolid(new(x, DoorHeight + lintelHeight / 2f, opening.Center), new(WallThickness, lintelHeight, DoorWidth));
            Vector3 normal = sign * Vector3.UnitX;
            connectionPoints.Add($"{side}-{opening.Row}", new ModuleConnectionPoint($"{Id}-{side}-{opening.Row}",
                Origin + new Vector3(x, DoorHeight / 2f, opening.Center), new(WallThickness, DoorHeight, DoorWidth), normal,
                new(0f, -DoorHeight / 2f + 1.15f, DoorWidth / 2f + 0.45f)));
        }
        AddSideSegment(x, cursor, Length / 2f);
    }

    private void AddSideSegment(float x, float start, float end)
    {
        if (end - start <= 0.05f) return;
        AddSolid(new(x, Height / 2f, (start + end) / 2f), new(WallThickness, Height, end - start));
    }

    private void BuildEnd(float sign, string side, bool doorway)
    {
        float z = sign * (Length / 2f - WallThickness / 2f);
        if (!doorway)
        {
            AddSolid(new(0f, Height / 2f, z), new(Width, Height, WallThickness));
            return;
        }
        float segment = (Width - DoorWidth) / 2f;
        AddSolid(new(-Width / 2f + segment / 2f, Height / 2f, z), new(segment, Height, WallThickness));
        AddSolid(new(Width / 2f - segment / 2f, Height / 2f, z), new(segment, Height, WallThickness));
        float lintelHeight = Height - DoorHeight;
        AddSolid(new(0f, DoorHeight + lintelHeight / 2f, z), new(DoorWidth, lintelHeight, WallThickness));
        Vector3 normal = sign * Vector3.UnitZ;
        connectionPoints.Add(side, new ModuleConnectionPoint($"{Id}-{side}", Origin + new Vector3(0f, DoorHeight / 2f, z),
            new(DoorWidth, DoorHeight, WallThickness), normal, new(DoorWidth / 2f + 0.45f, -DoorHeight / 2f + 1.15f, 0f)));
    }

    private void AddSolid(Vector3 localPosition, Vector3 size) => objects.Add(new WallObject(Origin + localPosition, size));
}
