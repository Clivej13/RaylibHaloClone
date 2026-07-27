using System.Numerics;
using Raylib_cs;

namespace RaylibHaloClone;

public sealed record ShipLayoutRow(string LeftConnection, string LeftRoom, string CentralConnection, string RightRoom, string RightConnection);
public sealed record ShipBottomLayout(string LeftDestination, string LeftConnection, string CentreDestination, string RightConnection, string RightDestination);

/// <summary>Data-driven assembly of the initial three-spine ship; room art deliberately remains reusable placeholder geometry.</summary>
public sealed class ShipLayoutBuilder
{
    public const float CorridorSpacing = 16f;
    public const float RowSpacing = 8f;
    private const float CorridorLength = 80f;
    private const float RoomWidth = CorridorSpacing - ShipCorridorModule.Width;
    private const float RoomDepth = 7.4f;

    public static readonly IReadOnlyList<ShipLayoutRow> LayoutRows = new[]
    {
        new ShipLayoutRow("X", "Officer Quarters", "YY", "Officer Mess", "X"),
        new ShipLayoutRow("X", "Medical Clinic", "YY", "Weapons Room", "X"),
        new ShipLayoutRow("Y", "Corridor", "YY", "Corridor", "Y"),
        new ShipLayoutRow("X", "Training Room", "XY", "Galley", "X"),
        new ShipLayoutRow("Y", "Crew Quarters", "XX", "Crew Quarters", "Y"),
        new ShipLayoutRow("Y", "Crew Mess", "YY", "Crew Mess", "Y"),
        new ShipLayoutRow("Y", "Cargo Bay", "YY", "Cargo Bay", "Y"),
        new ShipLayoutRow("Y", "Cargo Bay", "YY", "Lift to Boarding Ramp", "X"),
        new ShipLayoutRow("Y", "Corridor", "YY", "Corridor", "Y")
    };

    public static readonly ShipBottomLayout BottomLayout = new("Engine Room", "YX", "Reactor", "XY", "Engine Room");

    private readonly List<ILevelObject> objects = new();
    private readonly List<ModuleConnection> connections = new();
    private readonly List<ShipRoomModule> rooms = new();

    /// <summary>
    /// Builds outward from an existing north-side entrance. The entrance joins the north end of the
    /// left spine, so the damaged corridor and cargo bay remain the only route into the ship.
    /// </summary>
    public ShipLayoutBuilder(ModuleConnectionPoint entrance)
    {
        Entrance = entrance;
        // Keep the two wall slabs adjacent rather than coincident. Their connection points remain within
        // ModuleConnection's tolerance and the door is centred on the shared module boundary.
        Vector3 corridorJoin = entrance.Position + entrance.OutwardNormal * ShipRoomModule.WallThickness;
        Vector3 leftSpineOrigin = corridorJoin - new Vector3(0f, ShipRoomModule.DoorHeight / 2f,
            -CorridorLength / 2f + ShipRoomModule.WallThickness / 2f);
        Origin = leftSpineOrigin + Vector3.UnitX * CorridorSpacing;
        Build();
    }

    public Vector3 Origin { get; }
    public ModuleConnectionPoint Entrance { get; }
    public IReadOnlyList<ILevelObject> Objects => objects;
    public IReadOnlyList<ModuleConnection> Connections => connections;
    public IReadOnlyList<ShipRoomModule> Rooms => rooms;

    private void Build()
    {
        float[] rowOffsets = Enumerable.Range(0, LayoutRows.Count).Select(i => -32f + i * RowSpacing).ToArray();
        HashSet<int> leftEast = RowsWhere((row, _) => IsYes(row.LeftConnection));
        HashSet<int> centreWest = RowsWhere((row, _) => IsYes(row.CentralConnection[0]));
        HashSet<int> centreEast = RowsWhere((row, _) => IsYes(row.CentralConnection[1]));
        HashSet<int> rightWest = RowsWhere((row, _) => IsYes(row.RightConnection));

        var left = new ShipCorridorModule("left-corridor", Origin + new Vector3(-CorridorSpacing, 0f, 0f), CorridorLength,
            rowOffsets, new HashSet<int>(), leftEast);
        var centre = new ShipCorridorModule("central-corridor", Origin, CorridorLength,
            rowOffsets, centreWest, centreEast);
        var right = new ShipCorridorModule("right-corridor", Origin + new Vector3(CorridorSpacing, 0f, 0f), CorridorLength,
            rowOffsets, rightWest, new HashSet<int>());
        objects.AddRange(left.Objects);
        objects.AddRange(centre.Objects);
        objects.AddRange(right.Objects);
        Connect("cargo-to-left-corridor", Entrance, left.Connection("north"));

        for (int rowIndex = 0; rowIndex < LayoutRows.Count; rowIndex++)
        {
            ShipLayoutRow row = LayoutRows[rowIndex];
            float z = rowOffsets[rowIndex];
            RoomDoorwaySides leftDoors = (IsYes(row.LeftConnection) ? RoomDoorwaySides.West : 0) |
                                             (IsYes(row.CentralConnection[0]) ? RoomDoorwaySides.East : 0);
            RoomDoorwaySides rightDoors = (IsYes(row.CentralConnection[1]) ? RoomDoorwaySides.West : 0) |
                                              (IsYes(row.RightConnection) ? RoomDoorwaySides.East : 0);
            ShipRoomModule leftRoom = CreateRoom(row.LeftRoom, "left", rowIndex, Origin + new Vector3(-CorridorSpacing / 2f, 0f, z), leftDoors);
            ShipRoomModule rightRoom = CreateRoom(row.RightRoom, "right", rowIndex, Origin + new Vector3(CorridorSpacing / 2f, 0f, z), rightDoors);

            if (IsYes(row.LeftConnection)) Connect($"row-{rowIndex}-left-outer", left.Connection("east", rowIndex), leftRoom.Connection(RoomDoorwaySides.West));
            if (IsYes(row.CentralConnection[0])) Connect($"row-{rowIndex}-left-central", leftRoom.Connection(RoomDoorwaySides.East), centre.Connection("west", rowIndex));
            if (IsYes(row.CentralConnection[1])) Connect($"row-{rowIndex}-right-central", centre.Connection("east", rowIndex), rightRoom.Connection(RoomDoorwaySides.West));
            if (IsYes(row.RightConnection)) Connect($"row-{rowIndex}-right-outer", rightRoom.Connection(RoomDoorwaySides.East), right.Connection("west", rowIndex));
        }

        BuildTerminations(left, centre, right);
        SealUnused(left, centre, right);
    }

    private ShipRoomModule CreateRoom(string name, string side, int row, Vector3 position, RoomDoorwaySides doorways)
    {
        RoomVisualProfile profile = ProfileFor(name);
        float height = profile is RoomVisualProfile.Cargo or RoomVisualProfile.Reactor or RoomVisualProfile.Engine ? 5.5f : 3.6f;
        var definition = new ShipRoomDefinition($"row-{row}-{side}-{Slug(name)}", name, RoomWidth, RoomDepth, height,
            ModuleFacing.North, doorways, profile, ColorFor(profile));
        var room = new ShipRoomModule(position, definition);
        rooms.Add(room);
        objects.AddRange(room.Objects);
        return room;
    }

    private void BuildTerminations(ShipCorridorModule left, ShipCorridorModule centre, ShipCorridorModule right)
    {
        // The bridge lift caps the central spine. The three southern destinations validate end connections;
        // the YX/XY bottom notation means the outer engines have no undesigned doorway toward the reactor.
        float terminationOffset = CorridorLength / 2f + 4f;
        ShipRoomModule bridgeLift = EndRoom("lift-bridge", "Lift to Bridge", Origin + new Vector3(0f, 0f, -terminationOffset),
            8f, 8f, RoomDoorwaySides.South, RoomVisualProfile.Lift);
        Connect("central-to-bridge-lift", centre.Connection("north"), bridgeLift.Connection(RoomDoorwaySides.South));

        ShipRoomModule leftEngine = EndRoom("left-engine", BottomLayout.LeftDestination, Origin + new Vector3(-CorridorSpacing, 0f, terminationOffset),
            12f, 8f, RoomDoorwaySides.North, RoomVisualProfile.Engine);
        ShipRoomModule reactor = EndRoom("reactor", BottomLayout.CentreDestination, Origin + new Vector3(0f, 0f, terminationOffset),
            12f, 8f, RoomDoorwaySides.North, RoomVisualProfile.Reactor);
        ShipRoomModule rightEngine = EndRoom("right-engine", BottomLayout.RightDestination, Origin + new Vector3(CorridorSpacing, 0f, terminationOffset),
            12f, 8f, RoomDoorwaySides.North, RoomVisualProfile.Engine);
        Connect("left-corridor-to-engine", left.Connection("south"), leftEngine.Connection(RoomDoorwaySides.North));
        Connect("central-corridor-to-reactor", centre.Connection("south"), reactor.Connection(RoomDoorwaySides.North));
        Connect("right-corridor-to-engine", right.Connection("south"), rightEngine.Connection(RoomDoorwaySides.North));
    }

    private ShipRoomModule EndRoom(string id, string name, Vector3 position, float width, float depth, RoomDoorwaySides doors, RoomVisualProfile profile)
    {
        var room = new ShipRoomModule(position, new ShipRoomDefinition(id, name, width, depth, 5.5f, ModuleFacing.North, doors, profile, ColorFor(profile)));
        rooms.Add(room);
        objects.AddRange(room.Objects);
        return room;
    }

    private void Connect(string id, ModuleConnectionPoint first, ModuleConnectionPoint second) => connections.Add(ModuleConnection.Connect(id, first, second));

    private void SealUnused(params ShipCorridorModule[] corridors)
    {
        foreach (ModuleConnectionPoint point in corridors.SelectMany(corridor => corridor.ConnectionPoints.Values).Where(point => !point.IsResolved))
            connections.Add(ModuleConnection.Seal($"sealed-{point.Id}", point));
    }

    private static HashSet<int> RowsWhere(Func<ShipLayoutRow, int, bool> predicate) => LayoutRows
        .Select((row, index) => (row, index)).Where(value => predicate(value.row, value.index)).Select(value => value.index).ToHashSet();
    private static bool IsYes(string value) => value == "Y";
    private static bool IsYes(char value) => value == 'Y';
    private static string Slug(string value) => value.ToLowerInvariant().Replace(' ', '-');

    private static RoomVisualProfile ProfileFor(string name) => name switch
    {
        "Officer Quarters" or "Crew Quarters" => RoomVisualProfile.Quarters,
        "Officer Mess" or "Crew Mess" => RoomVisualProfile.Mess,
        "Medical Clinic" => RoomVisualProfile.Medical,
        "Weapons Room" => RoomVisualProfile.Weapons,
        "Training Room" => RoomVisualProfile.Training,
        "Galley" => RoomVisualProfile.Galley,
        "Cargo Bay" => RoomVisualProfile.Cargo,
        "Lift to Boarding Ramp" => RoomVisualProfile.Lift,
        "Corridor" => RoomVisualProfile.Passage,
        _ => RoomVisualProfile.Standard
    };

    private static Color ColorFor(RoomVisualProfile profile) => profile switch
    {
        RoomVisualProfile.Medical => new(104, 142, 150, 255),
        RoomVisualProfile.Weapons => new(116, 94, 74, 255),
        RoomVisualProfile.Cargo => new(128, 96, 56, 255),
        RoomVisualProfile.Reactor => new(72, 130, 160, 255),
        RoomVisualProfile.Engine => new(116, 82, 62, 255),
        RoomVisualProfile.Lift => new(82, 104, 132, 255),
        _ => new(82, 96, 116, 255)
    };
}
