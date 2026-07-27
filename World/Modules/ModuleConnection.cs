using System.Numerics;
using Raylib_cs;

namespace RaylibHaloClone;

/// <summary>Owns the shared door and controls for a normal module-to-module join.</summary>
public sealed class ModuleConnection
{
    private const float PositionTolerance = 0.5f;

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

        Vector3 size = Vector3.Max(first.Size, second.Size);
        Vector3 position = (first.Position + second.Position) / 2f;
        Door door = CreateDoor(id, position, size, initialState);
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
