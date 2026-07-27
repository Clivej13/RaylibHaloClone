using System.Numerics;
using Raylib_cs;

namespace RaylibHaloClone;

/// <summary>Owns the shared door and controls for a normal module-to-module join.</summary>
public sealed class ModuleConnection
{
    private const float PositionTolerance = 0.5f;
    private const float OperationalDoorHeightClearance = 0.08f;
    private const float OperationalDoorThickness = 0.16f;

    private ModuleConnection(string id, Door door, IReadOnlyList<InteractableSwitch> switches)
    {
        Id = id;
        Door = door;
        Switches = switches;
    }

    public string Id { get; }
    public Door Door { get; }
    public IReadOnlyList<InteractableSwitch> Switches { get; }

    public static ModuleConnection Connect(string id, ModuleConnectionPoint first, ModuleConnectionPoint second, DoorState initialState = DoorState.ClosedUnlocked)
    {
        ValidateAvailable(first);
        ValidateAvailable(second);
        if (Vector3.Distance(first.Position, second.Position) > PositionTolerance || Vector3.Dot(first.OutwardNormal, second.OutwardNormal) > -0.95f)
        {
            throw new InvalidOperationException($"Connection points '{first.Id}' and '{second.Id}' are not aligned face-to-face.");
        }

        Vector3 openingSize = Vector3.Max(first.Size, second.Size);
        Vector3 position = (first.Position + second.Position) / 2f;
        Door door = CreateOperationalDoor(id, position, openingSize, first.OutwardNormal, initialState);
        var switches = new[]
        {
            CreateSwitch(first, door),
            CreateSwitch(second, door)
        };
        first.IsResolved = second.IsResolved = true;
        return new ModuleConnection(id, door, switches);
    }

    public static ModuleConnection Seal(string id, ModuleConnectionPoint point)
    {
        ValidateAvailable(point);
        point.IsResolved = true;
        return new ModuleConnection(id, CreateDoor(id, point.Position, point.Size, DoorState.Locked), Array.Empty<InteractableSwitch>());
    }

    private static Door CreateOperationalDoor(string id, Vector3 openingPosition, Vector3 openingSize, Vector3 normal, DoorState initialState)
    {
        Vector3 doorSize = openingSize;
        doorSize.Y -= OperationalDoorHeightClearance;
        if (MathF.Abs(normal.X) > MathF.Abs(normal.Z))
            doorSize.X = MathF.Min(doorSize.X, OperationalDoorThickness);
        else
            doorSize.Z = MathF.Min(doorSize.Z, OperationalDoorThickness);

        // Keep the bottom flush with the opening while leaving clearance beneath the lintel.
        Vector3 doorPosition = openingPosition - Vector3.UnitY * (OperationalDoorHeightClearance / 2f);
        return CreateDoor(id, doorPosition, doorSize, initialState);
    }

    private static Door CreateDoor(string id, Vector3 position, Vector3 size, DoorState initialState) =>
        new(id, "Module Door", position, size, new Color(84, 92, 112, 255), new Color(72, 150, 190, 130), initialState);

    private static InteractableSwitch CreateSwitch(ModuleConnectionPoint point, Door door) =>
        new(SwitchType.LinkedDoor, point.Position - point.OutwardNormal * 0.28f + point.ButtonOffset,
            MathF.Abs(point.OutwardNormal.X) > 0.5f ? new Vector3(0.35f, 0.8f, 0.65f) : new Vector3(0.65f, 0.8f, 0.35f),
            -point.OutwardNormal, controlledDoor: door);

    private static void ValidateAvailable(ModuleConnectionPoint point)
    {
        if (point.IsResolved) throw new InvalidOperationException($"Connection point '{point.Id}' is already connected or sealed.");
    }
}
