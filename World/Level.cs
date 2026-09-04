using System.Numerics;
using Raylib_cs;

namespace RaylibHaloClone;

public sealed partial class Level : IWorldQuery
{

    internal static readonly Color DarkFloorColor = new(34, 39, 48, 255);
    internal static readonly Color DarkWallColor = new(45, 52, 64, 255);
    internal static readonly Color DarkCoverColor = new(54, 61, 72, 255);
    internal static readonly Color LitFloorColor = new(64, 72, 82, 255);
    internal static readonly Color LitWallColor = new(82, 92, 108, 255);
    internal static readonly Color LitCoverColor = new(100, 111, 128, 255);
    internal static readonly Color SpawnMarkerColor = new(88, 190, 118, 165);
    internal static readonly Color InactiveExitFillColor = new(115, 72, 72, 55);
    internal static readonly Color InactiveExitWireColor = new(170, 82, 82, 255);
    internal static readonly Color ActiveExitFillColor = new(60, 220, 210, 75);
    internal static readonly Color ActiveExitWireColor = new(100, 255, 220, 255);

    private const string BoardingPodDoorName = "Boarding Pod Door";
    private const bool LogShipLayoutIntegration = true;

    public Vector3 PlayerSpawnPosition { get; }
    public Vector3 PlayerSpawnLookDirection { get; }
    public Vector3 ExitPosition => exitZone.Position;
    public Vector3 ExitSize => exitZone.Size;
    public BoundingBox ExitBox => exitZone.ExitBox;
    public IReadOnlyList<InteractableSwitch> Switches => switches;
    public IEnumerable<IInteractable> Interactables => interactables.Where(obj => obj.IsActive);
    public IReadOnlyList<Door> Doors => doors;
    public IReadOnlyList<EnemySpawnDefinition> EnemySpawns => enemySpawns;
    public IReadOnlyList<PickupSpawnDefinition> PickupSpawns => pickupSpawns;
    public bool ExitSwitchActivated { get; private set; }
    public bool LightsOn { get; private set; }
    public CollisionBoxEnumerable CollisionBoxes => new(staticCollisionBoxes, doors);

    private readonly List<ILevelObject> levelObjects = new();
    private readonly List<ISolidLevelObject> solidObjects = new();
    private readonly List<IInteractable> interactables = new();
    private readonly List<Door> doors = new();
    private readonly List<InteractableSwitch> switches = new();
    private readonly List<WorldInteractable> worldObjects = new();
    private readonly BoardingPodModule boardingPod;
    private readonly BoardingEntranceModule boardingEntrance;
    private readonly ShipLayoutBuilder shipLayout;
    private readonly List<ModuleConnection> moduleConnections = new();
    private readonly SpawnPointObject spawnPoint;
    private readonly ExitZoneObject exitZone;
    private BoundingBox[] staticCollisionBoxes = Array.Empty<BoundingBox>();
    private readonly EnemySpawnDefinition[] enemySpawns =
    [
        new(new Vector3(-16f, 0f, -22f), Vector3.UnitZ),
        new(new Vector3(-16f, 0f, -10f), Vector3.UnitZ),
        new(new Vector3(-16f, 0f, 2f), Vector3.UnitZ),
        new(new Vector3(-16f, 0f, 14f), Vector3.UnitZ),
        new(new Vector3(-16f, 0f, 26f), -Vector3.UnitZ)
    ];
    private readonly PickupSpawnDefinition[] pickupSpawns =
    [
        new(PickupKind.Medkit, new Vector3(-16f, 0.25f, -18f)),
        new(PickupKind.Shotgun, new Vector3(-8f, 0.35f, 8f)),
        new(PickupKind.Rifle, new Vector3(0f, 0.35f, 8f))
    ];

    public Level()
    {
        shipLayout = new ShipLayoutBuilder();
        moduleConnections.AddRange(shipLayout.Connections);
        boardingEntrance = new BoardingEntranceModule(shipLayout.BoardingEntrance);
        boardingPod = new BoardingPodModule(boardingEntrance.PodOrigin, boardingEntrance.PodFacing);
        if (LogShipLayoutIntegration)
            Console.WriteLine($"[Ship Layout] Origin: {shipLayout.Origin}; boarding entrance: {shipLayout.BoardingEntrance.Position}");
        spawnPoint = new SpawnPointObject(boardingPod.SpawnPosition, boardingPod.SpawnLookDirection);
        exitZone = new ExitZoneObject(new Vector3(-16f, 0.95f, 35f), new Vector3(3f, 2.1f, 3f));
        PlayerSpawnPosition = spawnPoint.Position;
        PlayerSpawnLookDirection = spawnPoint.LookDirection;
        AddLevelObject(spawnPoint);
        AddLevelObject(exitZone);

        AddLevelObjects(boardingPod.Objects);
        AddLevelObjects(boardingEntrance.Objects);
        AddLevelObjects(shipLayout.Objects);
        BuildInteractiveObjects();
        staticCollisionBoxes = solidObjects.Where(obj => obj is not Door).Select(obj => obj.CollisionBox).ToArray();
        AddInitialPickups();
    }

    public Color BackgroundColor => LightsOn ? new Color(16, 18, 24, 255) : new Color(6, 8, 13, 255);

    public void ActivateSwitch(InteractableSwitch interactableSwitch, Player player)
    {
        if (!interactableSwitch.CanUse)
        {
            return;
        }

        if (interactableSwitch.ControlledDoor is Door controlledDoor)
        {
            controlledDoor.TryToggle(player.CollisionBox);
            return;
        }

        interactableSwitch.Activate();
        switch (interactableSwitch.Type)
        {
            case SwitchType.ExitActivation:
                ExitSwitchActivated = true;
                break;
            case SwitchType.Lights:
                LightsOn = true;
                break;
            case SwitchType.LinkedDoor:
                OpenTargetDoor(interactableSwitch);
                break;
        }
    }

    private void OpenTargetDoor(InteractableSwitch interactableSwitch, string? fallbackDoorName = null)
    {
        string? targetDoorName = interactableSwitch.TargetDoorName ?? fallbackDoorName;
        if (targetDoorName is null)
        {
            return;
        }

        doors.FirstOrDefault(door => door.Id == targetDoorName)?.Open();
    }

    public void ResetInteractiveState()
    {
        ExitSwitchActivated = false;
        LightsOn = false;
        foreach (IResettableLevelObject resettable in levelObjects.OfType<IResettableLevelObject>()) resettable.Reset();
        foreach (WorldInteractable worldObject in worldObjects) RemoveLevelObject(worldObject);
        worldObjects.Clear();
        AddInitialPickups();
    }

    public void Render(bool exitActive)
    {
        foreach (ILevelObject levelObject in levelObjects)
        {
            if (levelObject == exitZone)
            {
                exitZone.Render(exitActive);
                continue;
            }

            levelObject.Render(LightsOn);
        }
    }

    public void Update(float deltaTime)
    {
        foreach (IUpdatableLevelObject levelObject in levelObjects.OfType<IUpdatableLevelObject>())
            levelObject.Update(deltaTime);
    }

    private void BuildInteractiveObjects()
    {
        AddDoor(new Door(BoardingPodDoorName, boardingPod.DoorPosition, boardingPod.DoorSize, new Color(58, 64, 52, 255), new Color(151, 142, 72, 150)));
        foreach (ModuleConnection connection in moduleConnections) AddDoor(connection.Door);

        AddSwitch(new InteractableSwitch(SwitchType.LinkedDoor, boardingPod.SwitchPosition, boardingPod.SwitchSize, boardingPod.SwitchFaceDirection, BoardingPodDoorName));
        foreach (ModuleConnection connection in moduleConnections)
            foreach (InteractableSwitch interactableSwitch in connection.Switches) AddSwitch(interactableSwitch);

        // Preserve the original global light and extraction interactions in the active ship layout.
        // Both controls are mounted on the outer wall of the left spine and face into its clear walkway.
        AddSwitch(new InteractableSwitch(SwitchType.Lights, new Vector3(-17.55f, 0.55f, -25f), new Vector3(0.45f, 1.1f, 0.8f), Vector3.UnitX));
        AddSwitch(new InteractableSwitch(SwitchType.ExitActivation, new Vector3(-17.55f, 0.55f, 32.5f), new Vector3(0.45f, 1.1f, 0.8f), Vector3.UnitX));
    }


    public bool IntersectsSolid(BoundingBox bounds)
    {
        foreach (BoundingBox collisionBox in CollisionBoxes)
            if (GeometryMath.Intersects(bounds, collisionBox)) return true;
        return false;
    }

    public bool TryRaycast(Vector3 origin, Vector3 direction, float maximumDistance, out WorldRayHit hit)
    {
        Vector3 normalized = MathUtils.SafeNormalize(direction, Vector3.UnitZ);
        float closest = maximumDistance;
        BoundingBox closestBox = default;
        bool found = false;
        foreach (BoundingBox collisionBox in CollisionBoxes)
        {
            if (!GeometryMath.TryRayBox(origin, normalized, collisionBox, closest, out float distance)) continue;
            closest = distance;
            closestBox = collisionBox;
            found = true;
        }

        hit = found
            ? new WorldRayHit(closest, origin + normalized * closest, closestBox)
            : default;
        return found;
    }

    public static BoundingBox ToBoundingBox(Vector3 center, Vector3 size)
    {
        Vector3 halfSize = size / 2f;
        return new BoundingBox(center - halfSize, center + halfSize);
    }
}
