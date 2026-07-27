using System.Numerics;
using Raylib_cs;

namespace RaylibHaloClone;

public enum DoorState
{
    ClosedUnlocked,
    Open,
    Locked
}

public sealed class Door : ISolidLevelObject, IResettableLevelObject
{
    public Door(string name, Vector3 closedPosition, Vector3 size, Color closedColor, Color openColor)
        : this(name, name, closedPosition, size, closedColor, openColor)
    {
    }

    public Door(string id, string name, Vector3 closedPosition, Vector3 size, Color closedColor, Color openColor,
        DoorState initialState = DoorState.ClosedUnlocked)
    {
        Id = id;
        Name = name;
        ClosedPosition = closedPosition;
        Size = size;
        ClosedColor = closedColor;
        OpenColor = openColor;
        InitialState = initialState;
        State = initialState;
    }

    public string Id { get; }
    public string Name { get; }
    public Vector3 ClosedPosition { get; }
    public Vector3 Position => IsOpen ? ClosedPosition + new Vector3(0f, Size.Y + 0.25f, 0f) : ClosedPosition;
    public Vector3 Size { get; }
    public Color ClosedColor { get; }
    public Color OpenColor { get; }
    public DoorState InitialState { get; }
    public DoorState State { get; private set; }
    public bool IsOpen => State == DoorState.Open;
    public BoundingBox CollisionBox => Level.ToBoundingBox(ClosedPosition, Size);

    public void Render(bool lightsOn)
    {
        Raylib.DrawCubeV(Position, Size, IsOpen ? OpenColor : ClosedColor);
        Raylib.DrawCubeWiresV(Position, Size, IsOpen ? Color.SkyBlue : Color.Black);
    }

    public void Open()
    {
        if (State != DoorState.Locked) State = DoorState.Open;
    }

    public bool TryToggle(BoundingBox obstruction)
    {
        if (State == DoorState.Locked) return false;
        if (State == DoorState.Open)
        {
            if (Raylib.CheckCollisionBoxes(CollisionBox, obstruction)) return false;
            State = DoorState.ClosedUnlocked;
        }
        else
        {
            State = DoorState.Open;
        }
        return true;
    }

    public void Reset() => State = InitialState;
}
