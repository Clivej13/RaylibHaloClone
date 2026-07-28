using System.Numerics;
using Raylib_cs;

namespace RaylibHaloClone;

public sealed class BoardingPodModule
{
    private const float Width = 6f;
    private const float Depth = 5f;
    private const float Height = 3.2f;
    private const float WallThickness = 0.35f;
    private const float FloorThickness = 0.1f;
    private const float DoorWidth = 2.2f;
    private const float SwitchInset = 0.08f;
    private const float DetailClearance = 0.025f;

    private readonly List<ILevelObject> objects = new();

    public BoardingPodModule(Vector3 origin, ModuleFacing facing)
    {
        Origin = origin;
        Facing = facing;
        ExitDirection = TransformDirection(Vector3.UnitZ);
        SpawnPosition = TransformPoint(new Vector3(0f, 0f, -1.25f));
        SpawnLookDirection = ExitDirection;
        SwitchFaceDirection = TransformDirection(-Vector3.UnitX);
        SwitchPosition = TransformPoint(new Vector3(Width / 2f - WallThickness - SwitchInset, 1.15f, -0.85f));
        DoorPosition = TransformPoint(new Vector3(0f, 1.4f, Depth / 2f - WallThickness / 2f));
        DoorSize = TransformSize(new Vector3(DoorWidth, 2.8f, WallThickness));
        BuildGeometry();
    }

    public Vector3 Origin { get; }
    public ModuleFacing Facing { get; }
    public Vector3 SpawnPosition { get; }
    public Vector3 SpawnLookDirection { get; }
    public Vector3 ExitDirection { get; }
    public Vector3 SwitchPosition { get; }
    public Vector3 SwitchFaceDirection { get; }
    public Vector3 DoorPosition { get; }
    public Vector3 DoorSize { get; }
    public Vector3 SwitchSize => TransformSize(new Vector3(0.35f, 0.8f, 0.65f));
    public IEnumerable<BoundingBox> CollisionBoxes => objects.OfType<ISolidLevelObject>().Select(obj => obj.CollisionBox);
    public IReadOnlyList<ILevelObject> Objects => objects;

    public Vector3 TransformPoint(Vector3 local) => Origin + TransformDirection(local);

    public Vector3 TransformDirection(Vector3 local)
    {
        return Facing switch
        {
            ModuleFacing.North => local,
            ModuleFacing.East => new Vector3(local.Z, local.Y, -local.X),
            ModuleFacing.South => new Vector3(-local.X, local.Y, -local.Z),
            ModuleFacing.West => new Vector3(-local.Z, local.Y, local.X),
            _ => local
        };
    }

    public Vector3 TransformSize(Vector3 localSize)
    {
        return Facing is ModuleFacing.East or ModuleFacing.West
            ? new Vector3(localSize.Z, localSize.Y, localSize.X)
            : localSize;
    }

    private void BuildGeometry()
    {
        // These six solids retain the pod's original collision shell exactly. Everything
        // added below is non-solid dressing, so the spawn and clear centre aisle do not change.
        AddDetail(new(0f, -FloorThickness / 2f, 0f), new(Width, FloorThickness, Depth), FloorColor);
        AddSolid(new(0f, Height + WallThickness / 2f, 0f), new(Width, WallThickness, Depth), CeilingColor);
        AddSolid(new(0f, Height / 2f, -Depth / 2f + WallThickness / 2f), new(Width, Height, WallThickness), HullColor);
        AddSolid(new(-Width / 2f + WallThickness / 2f, Height / 2f, 0f), new(WallThickness, Height, Depth), HullColor);
        AddSolid(new(Width / 2f - WallThickness / 2f, Height / 2f, 0f), new(WallThickness, Height, Depth), HullColor);

        float sideSegmentWidth = (Width - DoorWidth) / 2f;
        AddSolid(new(-Width / 2f + sideSegmentWidth / 2f, Height / 2f, Depth / 2f - WallThickness / 2f), new(sideSegmentWidth, Height, WallThickness), HullColor);
        AddSolid(new(Width / 2f - sideSegmentWidth / 2f, Height / 2f, Depth / 2f - WallThickness / 2f), new(sideSegmentWidth, Height, WallThickness), HullColor);

        BuildArmourFrame();
        BuildEquipmentWalls();
        BuildTroopSeats();
        BuildCeilingLights();
        BuildExitMarkings();
        BuildWearDetails();
    }

    private void BuildArmourFrame()
    {
        foreach (float z in new[] { -2.18f, -0.78f, 0.72f, 2.04f })
        {
            AddDetail(new(-2.55f, 1.58f, z), new(0.22f, 2.92f, 0.2f), ArmourColor);
            AddDetail(new(2.55f, 1.58f, z), new(0.22f, 2.92f, 0.2f), ArmourColor);
            AddDetail(new(0f, 3.02f, z), new(5.15f, 0.2f, 0.2f), ArmourColor);
        }

        // Low kick plates visually pinch the room without entering the walkable aisle.
        AddDetail(new(-2.48f, 0.25f, 0f), new(0.28f, 0.5f, 4.55f), DarkArmourColor);
        AddDetail(new(2.48f, 0.25f, 0f), new(0.28f, 0.5f, 4.55f), DarkArmourColor);
    }

    private void BuildEquipmentWalls()
    {
        foreach (float side in new[] { -1f, 1f })
        {
            float x = side * 2.43f;
            // The deliberate gap between the first two banks leaves the existing door
            // switch fully exposed on the starboard wall.
            foreach (float z in new[] { -1.7f, 0f, 1.3f })
            {
                AddDetail(new(x, 1.85f, z), new(0.3f, 0.82f, 0.9f), PanelColor);
                AddDetail(new(x - side * 0.17f, 1.95f, z - 0.2f), new(0.055f, 0.12f, 0.28f), LabelColor);
                AddDetail(new(x - side * 0.18f, 1.65f, z + 0.22f), new(0.06f, 0.3f, 0.12f), HousingColor);
            }

            // Staggered conduits sit proud of the panels and stop short of the exit controls.
            AddDetail(new(side * 2.22f, 2.48f, -0.42f), new(0.08f, 0.09f, 3.45f), ConduitColor);
            AddDetail(new(side * 2.16f, 2.35f, -1.85f), new(0.12f, 0.32f, 0.13f), HousingColor);
            AddDetail(new(side * 2.16f, 2.35f, 1.0f), new(0.12f, 0.32f, 0.13f), HousingColor);
        }
    }

    private void BuildTroopSeats()
    {
        foreach (float side in new[] { -1f, 1f })
        foreach (float z in new[] { -1.55f, -0.35f, 0.85f })
        {
            // Folded seat pans and squared harness frames remain tight against the side walls.
            AddDetail(new(side * 2.18f, 0.72f, z), new(0.16f, 0.65f, 0.7f), SeatColor);
            AddDetail(new(side * 2.12f, 1.18f, z - 0.27f), new(0.09f, 0.78f, 0.08f), HarnessColor);
            AddDetail(new(side * 2.12f, 1.18f, z + 0.27f), new(0.09f, 0.78f, 0.08f), HarnessColor);
            AddDetail(new(side * 2.12f, 1.55f, z), new(0.09f, 0.08f, 0.62f), HarnessColor);
        }
    }

    private void BuildCeilingLights()
    {
        foreach (float z in new[] { -1.45f, 0f, 1.42f })
        {
            AddDetail(new(0f, 2.94f, z), new(1.22f, 0.12f, 0.34f), HousingColor);
            AddDetail(new(0f, 2.865f, z), new(0.82f, 0.035f, 0.18f), LightColor, Color.DarkGray);
        }
    }

    private void BuildExitMarkings()
    {
        const float exitFace = Depth / 2f - WallThickness - DetailClearance;
        foreach (float side in new[] { -1f, 1f })
        {
            AddDetail(new(side * (DoorWidth / 2f + 0.11f), 1.42f, exitFace), new(0.13f, 2.55f, 0.06f), WarningColor, Color.Black);
            AddDetail(new(side * (DoorWidth / 2f + 0.27f), 2.78f, exitFace), new(0.18f, 0.14f, 0.06f), WarningColor, Color.Black);
        }
        AddDetail(new(0f, 2.84f, exitFace), new(2.28f, 0.14f, 0.06f), DarkArmourColor);
    }

    private void BuildWearDetails()
    {
        // Raised, irregular dark plates suggest repaired scorch damage without coplanar decals.
        AddDetail(new(-2.12f, 2.18f, -2.27f), new(0.22f, 0.46f, 0.09f), ScorchColor, Color.Black);
        AddDetail(new(-1.72f, 2.48f, -2.27f), new(0.38f, 0.13f, 0.1f), ScorchColor, Color.Black);
        AddDetail(new(2.33f, 0.42f, 1.72f), new(0.1f, 0.24f, 0.52f), ScorchColor, Color.Black);
    }

    private static readonly Color FloorColor = new(43, 46, 39, 255);
    private static readonly Color CeilingColor = new(35, 38, 34, 255);
    private static readonly Color HullColor = new(61, 65, 55, 255);
    private static readonly Color ArmourColor = new(48, 52, 45, 255);
    private static readonly Color DarkArmourColor = new(29, 32, 29, 255);
    private static readonly Color PanelColor = new(67, 72, 59, 255);
    private static readonly Color HousingColor = new(27, 31, 29, 255);
    private static readonly Color ConduitColor = new(74, 77, 64, 255);
    private static readonly Color SeatColor = new(55, 60, 49, 255);
    private static readonly Color HarnessColor = new(100, 104, 86, 255);
    private static readonly Color LabelColor = new(134, 137, 104, 255);
    private static readonly Color WarningColor = new(174, 151, 54, 255);
    private static readonly Color LightColor = new(178, 194, 166, 255);
    private static readonly Color ScorchColor = new(24, 25, 22, 255);

    private void AddSolid(Vector3 localPosition, Vector3 localSize, Color color) => objects.Add(new SolidBoxLevelObject(
        "Boarding pod structure", TransformPoint(localPosition), TransformSize(localSize),
        lightsOn => lightsOn ? color : Dim(color), _ => Color.Black));

    private void AddDetail(Vector3 localPosition, Vector3 localSize, Color color, Color? wireColor = null) => objects.Add(new BoxLevelObject(
        "Boarding pod detail", TransformPoint(localPosition), TransformSize(localSize),
        lightsOn => lightsOn ? color : Dim(color), _ => wireColor ?? Color.Black));

    private static Color Dim(Color color) => new((byte)(color.R * 0.38f), (byte)(color.G * 0.38f),
        (byte)(color.B * 0.38f), color.A);
}
