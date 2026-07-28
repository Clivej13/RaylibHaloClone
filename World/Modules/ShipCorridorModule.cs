using System.Numerics;
using Raylib_cs;

namespace RaylibHaloClone;

/// <summary>A straight north/south ship spine with data-selected side openings at aligned row centres.</summary>
public sealed class ShipCorridorModule
{
    public const float Width = 4f;
    private const float Height = 3.2f;
    private const float FloorPanelLength = 1.2f;
    private const float SupportSpacing = 1.6f;
    private const float SurfaceClearance = 0.015f;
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
        AddSolid(new(0f, -0.05f, 0f), new(Width, 0.1f, length), FloorColor);
        AddSolid(new(0f, Height + WallThickness / 2f, 0f), new(Width, WallThickness, length), CeilingColor);
        BuildFloorDetails();
        BuildCeilingDetails();
    }

    public string Id { get; }
    public Vector3 Origin { get; }
    public float Length { get; }
    public IReadOnlyList<ILevelObject> Objects => objects;
    public IReadOnlyDictionary<string, ModuleConnectionPoint> ConnectionPoints => connectionPoints;
    public ModuleConnectionPoint Connection(string side, int? row = null) => connectionPoints[row is null ? side : $"{side}-{row}"];

    /// <summary>Adds impact damage only to the corridor that owns the supplied exterior opening.</summary>
    public void AddBoardingBreach(ModuleConnectionPoint boardingConnection)
    {
        if (!connectionPoints.Values.Contains(boardingConnection))
            throw new ArgumentException("The boarding breach must use a connection owned by this corridor.", nameof(boardingConnection));

        Vector3 outward = boardingConnection.OutwardNormal;
        if (MathF.Abs(outward.Y) > 0.01f)
            throw new ArgumentException("The boarding breach must be on a corridor side wall.", nameof(boardingConnection));

        Vector3 inward = -outward;
        Vector3 lateral = Vector3.Cross(Vector3.UnitY, outward);
        Vector3 anchor = boardingConnection.Position - Origin;
        BuildBreachOpening(anchor, inward, lateral);
        BuildBreachServices(anchor, inward, lateral);
        BuildInwardDebris(anchor, inward, lateral);
        AddBreachElectricalArcing(anchor, inward, lateral);
    }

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
        AddSolid(new(x, Height / 2f, (start + end) / 2f), new(WallThickness, Height, end - start), WallColor);
        BuildSideDetails(MathF.Sign(x), start, end);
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

    private void BuildFloorDetails()
    {
        const float gap = 0.045f;
        int panelCount = Math.Max(1, (int)MathF.Ceiling(Length / FloorPanelLength));
        float panelLength = Length / panelCount;
        for (int panel = 0; panel < panelCount; panel++)
        {
            float z = -Length / 2f + panelLength * (panel + 0.5f);
            AddDetail(new(0f, 0.012f + SurfaceClearance, z), new(Width - 0.18f, 0.024f, MathF.Max(0.01f, panelLength - gap)),
                FloorPanelColor, Color.Black);
            AddDetail(new(0f, 0.028f + SurfaceClearance, z), new(0.055f, 0.012f, MathF.Max(0.01f, panelLength - 0.12f)),
                FloorTrimColor, Color.DarkGray);
        }
    }

    private void BuildSideDetails(float sign, float start, float end)
    {
        float length = end - start;
        float innerX = sign * (Width / 2f - WallThickness - 0.025f - SurfaceClearance);

        // A dark inset gives each uninterrupted wall section depth. Keeping all details
        // within the section bounds guarantees that side door apertures remain clear.
        AddDetail(new(innerX, 1.7f, (start + end) / 2f), new(0.05f, 1.55f, MathF.Max(0.04f, length - 0.12f)),
            RecessColor, Color.Black);
        AddDetail(new(sign * (Width / 2f - WallThickness - 0.065f - SurfaceClearance), 0.23f, (start + end) / 2f),
            new(0.13f, 0.46f, length), SkirtingColor, Color.Black);
        AddDetail(new(sign * (Width / 2f - WallThickness - 0.13f), 0.63f, (start + end) / 2f),
            new(0.12f, 0.12f, MathF.Max(0.04f, length - 0.08f)), ConduitColor, Color.DarkGray);

        int ribCount = Math.Max(2, (int)MathF.Floor(length / SupportSpacing) + 1);
        for (int rib = 0; rib < ribCount; rib++)
        {
            float t = ribCount == 1 ? 0.5f : (float)rib / (ribCount - 1);
            float edgeInset = MathF.Min(0.07f, length / 2f);
            float z = start + edgeInset + t * MathF.Max(0f, length - edgeInset * 2f);
            AddDetail(new(sign * (Width / 2f - WallThickness - 0.1f - SurfaceClearance / 3f), Height / 2f, z),
                new(0.18f, Height - 0.12f, 0.12f), TrimColor, Color.Black);
        }
    }

    private void BuildCeilingDetails()
    {
        int bayCount = Math.Max(1, (int)MathF.Ceiling(Length / SupportSpacing));
        float bayLength = Length / bayCount;
        float beamInset = MathF.Min(0.07f, Length / 2f);
        for (int bay = 0; bay <= bayCount; bay++)
        {
            float z = -Length / 2f + beamInset + bay * (Length - beamInset * 2f) / bayCount;
            AddDetail(new(0f, Height - 0.08f - SurfaceClearance, z), new(Width - WallThickness * 2f, 0.16f, 0.14f),
                TrimColor, Color.Black);
        }

        for (int bay = 0; bay < bayCount; bay++)
        {
            float z = -Length / 2f + (bay + 0.5f) * bayLength;
            AddDetail(new(0f, Height - 0.025f, z), new(1.35f, 0.055f, MathF.Min(0.7f, bayLength * 0.52f)),
                LightHousingColor, Color.Black);
            AddDetail(new(0f, Height - 0.052f, z), new(0.92f, 0.018f, MathF.Min(0.42f, bayLength * 0.34f)),
                LightPanelColor, Color.DarkGray);
        }
    }

    private void BuildBreachOpening(Vector3 anchor, Vector3 inward, Vector3 lateral)
    {
        // Surviving skin is peeled into the ship, with progressively deeper layers of dark
        // structure behind it. Nothing is placed outside the hull or behind the pod door.
        foreach (float side in new[] { -1f, 1f })
        {
            AddBreachDetail("Torn Hull Plating", anchor, inward, lateral, 0.08f, 1.35f, side * 1.28f,
                0.28f, 1.75f, 0.42f, HullPlateColor);
            AddBreachDetail("Peeled Hull Flap", anchor, inward, lateral, 0.34f, 1.72f, side * 1.42f,
                0.48f, 0.72f, 0.18f, BareSteelColor);
            AddBreachDetail("Blackened Hull Edge", anchor, inward, lateral, 0.19f, 0.72f, side * 1.18f,
                0.22f, 0.52f, 0.16f, ScorchedMetalColor);
            AddBreachDetail("Exposed Hull Rib", anchor, inward, lateral, 0.29f, 1.42f, side * 1.12f,
                0.2f, 2.18f, 0.18f, HullRibColor);
            AddBreachDetail("Broken Hull Brace", anchor, inward, lateral, 0.55f, 2.53f, side * 0.78f,
                0.58f, 0.16f, 0.16f, HullBraceColor);
        }

        AddBreachDetail("Torn Hull Lintel", anchor, inward, lateral, 0.12f, 2.78f, -0.58f,
            0.38f, 0.3f, 1.02f, HullPlateColor);
        AddBreachDetail("Torn Hull Lintel", anchor, inward, lateral, 0.28f, 2.69f, 0.63f,
            0.44f, 0.22f, 0.76f, BareSteelColor);
        AddBreachDetail("Blackened Breach Crown", anchor, inward, lateral, 0.22f, 2.93f, 0f,
            0.26f, 0.12f, 1.55f, ScorchedMetalColor);
    }

    private void BuildBreachServices(Vector3 anchor, Vector3 inward, Vector3 lateral)
    {
        // Pipes and cable bundles emerge from the torn wall and terminate at visibly broken ends.
        foreach (float side in new[] { -1f, 1f })
        {
            AddBreachDetail("Exposed Breach Pipe", anchor, inward, lateral, 0.76f, 2.05f, side * 1.46f,
                1.35f, 0.1f, 0.1f, PipeColor);
            AddBreachDetail("Hanging Breach Cable", anchor, inward, lateral, 0.96f, 1.74f, side * 1.35f,
                0.08f, 0.68f, 0.08f, side < 0f ? CableColor : CableDarkColor);
            AddBreachDetail("Severed Service End", anchor, inward, lateral, 1.43f, 2.05f, side * 1.46f,
                0.14f, 0.17f, 0.17f, ScorchedMetalColor);
        }
    }

    private void AddBreachElectricalArcing(Vector3 anchor, Vector3 inward, Vector3 lateral)
    {
        // These emitters share the breach anchor and terminate the visible services built above.
        // Their side offsets keep every spark source out of the corridor's central walking route.
        AddBreachArc(anchor, inward, lateral, 1.5f, 2.05f, -1.46f, inward + lateral * 0.35f);
        AddBreachArc(anchor, inward, lateral, 1.5f, 2.05f, 1.46f, inward - lateral * 0.35f);
        AddBreachArc(anchor, inward, lateral, 0.96f, 1.38f, -1.35f, -Vector3.UnitY + inward * 0.4f);
        AddBreachArc(anchor, inward, lateral, 0.96f, 1.38f, 1.35f, -Vector3.UnitY + inward * 0.4f);
        AddBreachArc(anchor, inward, lateral, 0.55f, 2.53f, -0.78f, -Vector3.UnitY + lateral * 0.3f);
    }

    private void AddBreachArc(Vector3 anchor, Vector3 inward, Vector3 lateral, float depth, float y, float side,
        Vector3 emissionDirection) => objects.Add(new BrokenElectricalCableObject(
            Origin + BreachPosition(anchor, inward, lateral, depth, y, side), emissionDirection));

    private void BuildInwardDebris(Vector3 anchor, Vector3 inward, Vector3 lateral)
    {
        // The largest displaced hull sections were driven across the corridor. They sit to
        // alternating sides of the longitudinal route and provide low, traversable cover.
        AddBreachCover(anchor, inward, lateral, 1.18f, 0.38f, -1.42f, 0.92f, 0.76f, 1.05f);
        AddBreachCover(anchor, inward, lateral, 2.25f, 0.34f, 1.32f, 1.08f, 0.68f, 0.92f);
        AddBreachCover(anchor, inward, lateral, 3.18f, 0.29f, -1.18f, 0.72f, 0.58f, 0.82f);

        // Smaller non-colliding fragments carry the impact direction deeper into the ship.
        (float Depth, float Y, float Side, float D, float H, float W, Color Color)[] fragments =
        {
            (0.58f, 0.09f, -0.42f, 0.55f, 0.18f, 0.38f, HullPlateColor),
            (0.92f, 0.07f, 0.55f, 0.36f, 0.14f, 0.48f, BareSteelColor),
            (1.52f, 0.1f, 0.28f, 0.48f, 0.2f, 0.34f, ScorchedMetalColor),
            (1.84f, 0.06f, -0.62f, 0.7f, 0.12f, 0.18f, HullBraceColor),
            (2.56f, 0.08f, -0.18f, 0.42f, 0.16f, 0.3f, HullPlateColor),
            (2.92f, 0.07f, 0.58f, 0.34f, 0.14f, 0.44f, HullRibColor),
            (3.45f, 0.05f, 0.2f, 0.28f, 0.1f, 0.35f, ScorchedMetalColor)
        };
        foreach (var fragment in fragments)
            AddBreachDetail("Inward Hull Debris", anchor, inward, lateral, fragment.Depth, fragment.Y, fragment.Side,
                fragment.D, fragment.H, fragment.W, fragment.Color);

        AddBreachDetail("Impact Scorch", anchor, inward, lateral, 1.35f, 0.026f, 0f,
            2.55f, 0.025f, 2.35f, ScorchedMetalColor);
    }

    private void AddBreachCover(Vector3 anchor, Vector3 inward, Vector3 lateral, float depth, float y, float side,
        float depthSize, float height, float lateralSize)
    {
        Vector3 position = BreachPosition(anchor, inward, lateral, depth, y, side);
        Vector3 size = BreachSize(inward, lateral, depthSize, height, lateralSize);
        objects.Add(new SolidBoxLevelObject("Makeshift Hull Cover", Origin + position, size,
            lightsOn => lightsOn ? HullPlateColor : Dim(HullPlateColor), _ => Color.Black));
    }

    private void AddBreachDetail(string name, Vector3 anchor, Vector3 inward, Vector3 lateral, float depth, float y,
        float side, float depthSize, float height, float lateralSize, Color color)
    {
        Vector3 position = BreachPosition(anchor, inward, lateral, depth, y, side);
        Vector3 size = BreachSize(inward, lateral, depthSize, height, lateralSize);
        objects.Add(new BoxLevelObject(name, Origin + position, size,
            lightsOn => lightsOn ? color : Dim(color), _ => Color.Black));
    }

    private static Vector3 BreachPosition(Vector3 anchor, Vector3 inward, Vector3 lateral, float depth, float y, float side) =>
        new Vector3(anchor.X, y, anchor.Z) + inward * depth + lateral * side;

    private static Vector3 BreachSize(Vector3 inward, Vector3 lateral, float depth, float height, float width) =>
        new(MathF.Abs(inward.X) * depth + MathF.Abs(lateral.X) * width, height,
            MathF.Abs(inward.Z) * depth + MathF.Abs(lateral.Z) * width);

    private static readonly Color FloorColor = new(37, 45, 54, 255);
    private static readonly Color FloorPanelColor = new(55, 66, 76, 255);
    private static readonly Color FloorTrimColor = new(88, 99, 105, 255);
    private static readonly Color WallColor = new(70, 79, 88, 255);
    private static readonly Color CeilingColor = new(48, 56, 65, 255);
    private static readonly Color RecessColor = new(35, 45, 54, 255);
    private static readonly Color SkirtingColor = new(46, 57, 64, 255);
    private static readonly Color ConduitColor = new(103, 83, 57, 255);
    private static readonly Color TrimColor = new(92, 102, 108, 255);
    private static readonly Color LightHousingColor = new(25, 32, 39, 255);
    private static readonly Color LightPanelColor = new(154, 204, 214, 255);
    private static readonly Color HullPlateColor = new(68, 72, 69, 255);
    private static readonly Color BareSteelColor = new(91, 91, 85, 255);
    private static readonly Color HullRibColor = new(47, 52, 53, 255);
    private static readonly Color HullBraceColor = new(57, 61, 60, 255);
    private static readonly Color ScorchedMetalColor = new(22, 21, 20, 255);
    private static readonly Color PipeColor = new(82, 73, 54, 255);
    private static readonly Color CableColor = new(76, 46, 34, 255);
    private static readonly Color CableDarkColor = new(35, 39, 37, 255);

    private void AddSolid(Vector3 localPosition, Vector3 size, Color? color = null) => objects.Add(new SolidBoxLevelObject(
        "Corridor structure", Origin + localPosition, size,
        lightsOn => lightsOn ? color ?? WallColor : Dim(color ?? WallColor), _ => Color.DarkGray));

    private void AddDetail(Vector3 localPosition, Vector3 size, Color color, Color wireColor) => objects.Add(new BoxLevelObject(
        "Corridor detail", Origin + localPosition, size,
        lightsOn => lightsOn ? color : Dim(color), _ => wireColor));

    private static Color Dim(Color color) => new((byte)(color.R * 0.42f), (byte)(color.G * 0.42f),
        (byte)(color.B * 0.42f), color.A);
}
