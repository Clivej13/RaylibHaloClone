using System.Numerics;
using Raylib_cs;

namespace RaylibHaloClone;

public sealed class CargoStorageBayModule
{
    private const float Width = 12f;
    private const float Depth = 12f;
    private const float Height = 6f;
    private const float WallThickness = 0.35f;
    private const float DoorWidth = 2.2f;
    private const float DoorHeight = 2.7f;
    private readonly List<ILevelObject> objects = new();

    public CargoStorageBayModule(Vector3 origin)
    {
        Origin = origin;
        Entrance = new ModuleConnectionPoint("cargo-entrance",
            origin + new Vector3(0f, DoorHeight / 2f, -Depth / 2f + WallThickness / 2f),
            new Vector3(DoorWidth, DoorHeight, WallThickness), -Vector3.UnitZ,
            new Vector3(DoorWidth / 2f + 0.45f, -DoorHeight / 2f + 1.15f, 0f));
        Exit = new ModuleConnectionPoint("cargo-ship-exit",
            origin + new Vector3(0f, DoorHeight / 2f, Depth / 2f - WallThickness / 2f),
            new Vector3(DoorWidth, DoorHeight, WallThickness), Vector3.UnitZ,
            new Vector3(-DoorWidth / 2f - 0.45f, -DoorHeight / 2f + 1.15f, 0f));
        BuildGeometry();
    }

    public Vector3 Origin { get; }
    public ModuleConnectionPoint Entrance { get; }
    public ModuleConnectionPoint Exit { get; }
    public IReadOnlyList<ILevelObject> Objects => objects;

    private void BuildGeometry()
    {
        AddDetail(new(0f, -0.05f, 0f), new(Width, 0.1f, Depth));
        AddSolid(new(0f, Height + WallThickness / 2f, 0f), new(Width, WallThickness, Depth));
        AddSolid(new(-Width / 2f + WallThickness / 2f, Height / 2f, 0f), new(WallThickness, Height, Depth));
        AddSolid(new(Width / 2f - WallThickness / 2f, Height / 2f, 0f), new(WallThickness, Height, Depth));
        AddDoorwayWall(Depth / 2f - WallThickness / 2f);
        float side = (Width - DoorWidth) / 2f;
        AddSolid(new(-Width / 2f + side / 2f, Height / 2f, -Depth / 2f + WallThickness / 2f), new(side, Height, WallThickness));
        AddSolid(new(Width / 2f - side / 2f, Height / 2f, -Depth / 2f + WallThickness / 2f), new(side, Height, WallThickness));
        // Complete the entrance wall above the moving door instead of leaving a gap to the ceiling.
        float lintelHeight = Height - DoorHeight;
        AddSolid(new(0f, DoorHeight + lintelHeight / 2f, -Depth / 2f + WallThickness / 2f), new(DoorWidth, lintelHeight, WallThickness));
        // A compact central stack leaves more than two metres of circulation space on every side.
        for (int layer = 0; layer < 3; layer++)
        for (int column = -1; column <= 1; column++)
            AddCrate(new(column * 1.65f, 0.65f + layer * 1.3f, layer == 2 && column != 0 ? 0.35f : 0f), new(1.5f, 1.2f, 2.4f));

        for (int x = -4; x <= 4; x += 4)
            AddDetail(new(x, Height - 0.25f, 0f), new(0.25f, 0.25f, Depth - 0.7f));
        for (int z = -3; z <= 3; z += 3)
            objects.Add(new LightFixtureObject(Origin + new Vector3(0f, Height - 0.4f, z)));
    }

    private void AddDoorwayWall(float z)
    {
        float side = (Width - DoorWidth) / 2f;
        AddSolid(new(-Width / 2f + side / 2f, Height / 2f, z), new(side, Height, WallThickness));
        AddSolid(new(Width / 2f - side / 2f, Height / 2f, z), new(side, Height, WallThickness));
        float lintelHeight = Height - DoorHeight;
        AddSolid(new(0f, DoorHeight + lintelHeight / 2f, z), new(DoorWidth, lintelHeight, WallThickness));
    }

    private void AddCrate(Vector3 position, Vector3 size) => objects.Add(new CoverObject(Origin + position, size));
    private void AddSolid(Vector3 position, Vector3 size) => objects.Add(new WallObject(Origin + position, size));
    private void AddDetail(Vector3 position, Vector3 size) => objects.Add(new ModuleDetailObject(Origin + position, size));
}
