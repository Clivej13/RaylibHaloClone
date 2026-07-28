using System.Numerics;
using Raylib_cs;

namespace RaylibHaloClone;

public sealed class BoardingPodCrashSiteModule
{
    private readonly List<ILevelObject> objects = new();

    public BoardingPodCrashSiteModule(Vector3 origin, ModuleFacing facing)
    {
        Origin = origin;
        Facing = facing;
        BuildGeometry();
    }

    public Vector3 Origin { get; }
    public ModuleFacing Facing { get; }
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
        AddBrokenBreachFrame();
        AddDebrisField();
        AddImpactFloorDetails();
        AddElectricalArcing();
    }

    private void AddElectricalArcing()
    {
        // Cable ends remain against the damaged perimeter, safely outside the central 2.2 m walkway.
        AddArc(new(-1.58f, 1.58f, -0.79f), new(0.55f, 0.25f, -0.45f)); // exposed cable bundle
        AddArc(new(1.55f, 1.43f, -0.8f), new(-0.45f, 0.15f, -0.55f)); // severed service housing
        AddArc(new(-1.48f, 2.55f, -0.91f), new(0.3f, -0.5f, -0.4f)); // broken overhead rib
        AddArc(new(1.46f, 2.77f, -0.82f), new(-0.25f, -0.55f, -0.35f)); // torn upper plating
        AddArc(new(-1.7f, 0.72f, -1.3f), new(0.35f, 0.55f, -0.25f)); // peeled lower hull plate
    }

    private void AddArc(Vector3 localPosition, Vector3 localDirection) => objects.Add(
        new BrokenElectricalCableObject(TransformPoint(localPosition), TransformDirection(localDirection)));

    private void AddBrokenBreachFrame()
    {
        // The original aperture is intentionally untouched. These non-solid fragments use
        // uneven depths to read as layers of ship armour forced outward by the pod impact.
        AddHullFragment(new(-1.35f, 1.55f, -1.38f), new(0.35f, 1.75f, 0.28f));
        AddHullFragment(new(1.32f, 1.35f, -1.29f), new(0.42f, 1.45f, 0.3f));
        AddHullFragment(new(-0.65f, 2.88f, -1.44f), new(0.9f, 0.24f, 0.34f));
        AddHullFragment(new(0.72f, 2.74f, -1.23f), new(0.7f, 0.32f, 0.28f));
        AddHullFragment(new(-1.05f, 0.28f, -1.48f), new(0.75f, 0.42f, 0.5f));
        AddHullFragment(new(1.08f, 0.22f, -1.2f), new(0.62f, 0.32f, 0.42f));

        // Dark internal ribs show through behind the lighter exterior skin. Their unequal
        // lengths and placement prevent the breach from resembling a manufactured doorway.
        AddBrokenRib(new(-1.18f, 1.48f, -1.17f), new(0.18f, 2.18f, 0.2f));
        AddBrokenRib(new(1.16f, 1.72f, -1.08f), new(0.2f, 1.58f, 0.22f));
        AddBrokenRib(new(-0.54f, 2.63f, -1.08f), new(1.12f, 0.17f, 0.2f));
        AddBrokenRib(new(0.68f, 2.53f, -0.99f), new(0.68f, 0.2f, 0.18f));
        AddBrokenRib(new(-0.12f, 2.35f, -1.13f), new(0.32f, 0.72f, 0.22f));

        AddPeeledArmourAndSeams();
        AddCollapsedStructure();
        AddSeveredServices();
        AddHeatDamage();
    }

    private void AddPeeledArmourAndSeams()
    {
        // Thin stepped flaps project at different depths like armour peeled away from the
        // opening. They stop outside the clear passage and are deliberately asymmetric.
        AddDamageDetail(new(-1.58f, 2.12f, -1.58f), new(0.48f, 0.72f, 0.09f), HullHighlightColor);
        AddDamageDetail(new(-1.74f, 1.86f, -1.71f), new(0.25f, 0.46f, 0.08f), HeatTintColor);
        AddDamageDetail(new(1.57f, 1.92f, -1.43f), new(0.38f, 0.94f, 0.1f), HullHighlightColor);
        AddDamageDetail(new(1.78f, 2.28f, -1.57f), new(0.22f, 0.36f, 0.08f), HullPlateColor);
        AddDamageDetail(new(-1.12f, 3.04f, -1.65f), new(0.58f, 0.11f, 0.24f), HullHighlightColor);
        AddDamageDetail(new(0.98f, 2.97f, -1.39f), new(0.46f, 0.13f, 0.18f), HullPlateColor);

        // Raised seams and backing strips break up the surviving flat plating.
        AddDamageDetail(new(-1.53f, 1.1f, -1.56f), new(0.08f, 0.82f, 0.1f), SeamColor);
        AddDamageDetail(new(1.55f, 0.92f, -1.47f), new(0.09f, 0.58f, 0.11f), SeamColor);
        AddDamageDetail(new(-0.82f, 2.99f, -1.6f), new(0.42f, 0.07f, 0.12f), SeamColor);
        AddDamageDetail(new(0.54f, 2.89f, -1.35f), new(0.07f, 0.24f, 0.1f), SeamColor);

        // Small inset patches imply dents and buckling rather than a pristine planar wall.
        AddDamageDetail(new(-1.51f, 0.72f, -1.29f), new(0.2f, 0.28f, 0.12f), DentColor);
        AddDamageDetail(new(1.49f, 1.42f, -1.12f), new(0.24f, 0.19f, 0.13f), DentColor);
        AddDamageDetail(new(0.38f, 2.79f, -1.05f), new(0.26f, 0.12f, 0.1f), DentColor);
    }

    private void AddHeatDamage()
    {
        // Offset blocks, rather than coplanar decals, form a restrained heat-darkened halo.
        AddDamageDetail(new(-1.47f, 2.42f, -1.52f), new(0.18f, 0.52f, 0.08f), ScorchColor, ScorchWireColor);
        AddDamageDetail(new(1.48f, 2.17f, -1.38f), new(0.2f, 0.36f, 0.09f), ScorchColor, ScorchWireColor);
        AddDamageDetail(new(-0.1f, 3.02f, -1.51f), new(0.72f, 0.08f, 0.12f), HeatTintColor, ScorchWireColor);
        AddDamageDetail(new(-1.3f, 0.19f, -1.61f), new(0.38f, 0.1f, 0.3f), ScorchColor, ScorchWireColor);
    }

    private void AddCollapsedStructure()
    {
        // A second skin sits behind the existing torn perimeter. Every piece stays outside
        // the 2.2 m-wide opening, but the stepped depths make the tube look driven through
        // several armour courses instead of fitted into a doorway.
        AddHullFragment(new(-1.72f, 1.32f, -1.08f), new(0.46f, 0.66f, 0.16f));
        AddHullFragment(new(-1.88f, 2.52f, -1.24f), new(0.58f, 0.38f, 0.21f));
        AddHullFragment(new(-1.42f, 2.76f, -0.9f), new(0.28f, 0.42f, 0.15f));
        AddHullFragment(new(1.63f, 0.72f, -1.46f), new(0.5f, 0.54f, 0.19f));
        AddHullFragment(new(1.82f, 1.48f, -1.04f), new(0.62f, 0.4f, 0.14f));
        AddHullFragment(new(1.48f, 2.61f, -1.62f), new(0.31f, 0.52f, 0.12f));
        AddHullFragment(new(-1.18f, 3.12f, -1.12f), new(0.34f, 0.16f, 0.38f));
        AddHullFragment(new(1.13f, 3.06f, -1.73f), new(0.27f, 0.13f, 0.44f));

        // Short overlapping tongues exaggerate the peeled edges without forming a straight
        // jamb. Different colors expose the armour backing where the outer skin tore away.
        AddDamageDetail(new(-1.26f, 0.87f, -1.67f), new(0.17f, 0.42f, 0.28f), HullHighlightColor);
        AddDamageDetail(new(-1.39f, 1.92f, -1.79f), new(0.2f, 0.31f, 0.33f), BareSteelColor);
        AddDamageDetail(new(-1.23f, 2.47f, -1.5f), new(0.14f, 0.26f, 0.36f), HullHighlightColor);
        AddDamageDetail(new(1.29f, 0.96f, -1.63f), new(0.16f, 0.34f, 0.31f), BareSteelColor);
        AddDamageDetail(new(1.37f, 1.86f, -1.5f), new(0.19f, 0.45f, 0.26f), HullHighlightColor);
        AddDamageDetail(new(1.2f, 2.34f, -1.82f), new(0.13f, 0.29f, 0.4f), BareSteelColor);

        // Bent beams are represented as offset runs with broken joints. This uses the same
        // axis-aligned procedural boxes as the rest of the level while reading as buckled.
        AddBrokenRib(new(-1.7f, 1.62f, -0.83f), new(0.16f, 1.12f, 0.18f));
        AddBrokenRib(new(-1.58f, 2.28f, -0.75f), new(0.39f, 0.16f, 0.2f));
        AddBrokenRib(new(-1.35f, 2.43f, -0.68f), new(0.15f, 0.46f, 0.18f));
        AddBrokenRib(new(1.74f, 1.23f, -0.88f), new(0.18f, 0.86f, 0.2f));
        AddBrokenRib(new(1.57f, 1.71f, -0.78f), new(0.5f, 0.17f, 0.18f));
        AddBrokenRib(new(1.3f, 1.93f, -0.7f), new(0.16f, 0.58f, 0.2f));

        // Broken diagonal braces become jagged stepped chains, kept above head height or
        // outside the side edges of the clear central path.
        AddBrokenBrace(new(-1.86f, 2.28f, -1.02f), new(0.38f, 0.12f, 0.12f));
        AddBrokenBrace(new(-1.64f, 2.42f, -0.96f), new(0.28f, 0.12f, 0.12f));
        AddBrokenBrace(new(-1.48f, 2.56f, -0.9f), new(0.2f, 0.12f, 0.12f));
        AddBrokenBrace(new(1.88f, 2.54f, -0.92f), new(0.34f, 0.13f, 0.13f));
        AddBrokenBrace(new(1.68f, 2.68f, -0.85f), new(0.27f, 0.13f, 0.13f));
        AddBrokenBrace(new(1.5f, 2.81f, -0.78f), new(0.18f, 0.13f, 0.13f));

        // Backing members extend toward the intact ship, visually tying the violent damage
        // into the clean structure beyond without modifying any corridor object.
        AddBrokenRib(new(-1.92f, 2.88f, -0.42f), new(0.2f, 0.2f, 1.08f));
        AddBrokenRib(new(1.7f, 2.96f, -0.36f), new(0.18f, 0.18f, 0.84f));
        AddDamageDetail(new(-1.97f, 1.08f, -0.38f), new(0.12f, 0.64f, 0.72f), SeamColor);
        AddDamageDetail(new(1.92f, 1.38f, -0.3f), new(0.13f, 0.72f, 0.58f), SeamColor);
    }

    private void AddSeveredServices()
    {
        // Offset runs form cable bundles and pipes vanishing into the damaged hull. Ends are
        // capped by dark housings and remain well outside the navigation opening.
        AddService(new(-1.89f, 2.04f, -0.46f), new(0.07f, 0.07f, 0.92f), CableColor);
        AddService(new(-1.82f, 1.94f, -0.68f), new(0.06f, 0.28f, 0.07f), CableColor);
        AddService(new(-1.75f, 1.79f, -0.72f), new(0.22f, 0.06f, 0.07f), CableColor);
        AddService(new(-1.61f, 1.72f, -0.75f), new(0.07f, 0.2f, 0.07f), CableColor);
        AddService(new(-1.58f, 1.58f, -0.76f), new(0.15f, 0.09f, 0.1f), BlackenedSteelColor);

        AddService(new(-1.99f, 1.84f, -0.38f), new(0.08f, 0.08f, 0.78f), CableDarkColor);
        AddService(new(-1.93f, 1.68f, -0.62f), new(0.07f, 0.36f, 0.08f), CableDarkColor);
        AddService(new(-1.84f, 1.48f, -0.66f), new(0.24f, 0.07f, 0.08f), CableDarkColor);

        AddService(new(1.96f, 2.16f, -0.4f), new(0.11f, 0.11f, 0.86f), PipeColor);
        AddService(new(1.91f, 1.94f, -0.68f), new(0.1f, 0.5f, 0.11f), PipeColor);
        AddService(new(1.79f, 1.66f, -0.72f), new(0.32f, 0.1f, 0.11f), PipeColor);
        AddService(new(1.58f, 1.59f, -0.76f), new(0.12f, 0.24f, 0.12f), PipeColor);
        AddService(new(1.56f, 1.42f, -0.77f), new(0.18f, 0.13f, 0.15f), BlackenedSteelColor);

        AddService(new(1.83f, 0.64f, -0.55f), new(0.07f, 0.72f, 0.07f), CableColor);
        AddService(new(1.75f, 0.3f, -0.66f), new(0.24f, 0.07f, 0.08f), CableColor);
        AddService(new(1.59f, 0.24f, -0.69f), new(0.09f, 0.18f, 0.11f), BlackenedSteelColor);
    }

    private void AddDebrisField()
    {
        AddDebris(new(-0.8f, 0.08f, -1.34f), new(0.55f, 0.16f, 0.35f), HullPlateColor);
        AddDebris(new(0.55f, 0.06f, -1.1f), new(0.38f, 0.12f, 0.42f), BareSteelColor);
        AddDebris(new(-1.55f, 0.12f, -0.82f), new(0.42f, 0.24f, 0.3f), RibColor);
        AddDebris(new(1.62f, 0.1f, -0.68f), new(0.46f, 0.2f, 0.32f), HullPlateColor);
        AddDebris(new(-0.42f, 0.07f, -0.28f), new(0.32f, 0.14f, 0.28f), BlackenedSteelColor);
        AddDebris(new(0.36f, 0.09f, -1.34f), new(0.48f, 0.18f, 0.26f), BareSteelColor);
        AddDebris(new(-1.85f, 0.08f, -1.28f), new(0.5f, 0.16f, 0.24f), HullPlateColor);
        AddDebris(new(1.95f, 0.09f, -1.18f), new(0.34f, 0.18f, 0.34f), RibColor);
        AddDebris(new(-0.15f, 0.05f, -0.72f), new(0.3f, 0.1f, 0.22f), BlackenedSteelColor);
        AddDebris(new(0.98f, 0.07f, -0.38f), new(0.42f, 0.14f, 0.24f), BareSteelColor);
        AddDebris(new(-3.35f, 0.1f, -1.38f), new(0.48f, 0.2f, 0.46f), HullPlateColor);
        AddDebris(new(3.32f, 0.11f, -1.22f), new(0.52f, 0.22f, 0.34f), RibColor);
        AddDebris(new(-1.34f, 0.09f, -0.54f), new(0.28f, 0.18f, 0.31f), HullPlateColor);
        AddDebris(new(1.46f, 0.07f, -0.43f), new(0.36f, 0.14f, 0.26f), BareSteelColor);
        AddDebris(new(-1.72f, 0.06f, -0.18f), new(0.24f, 0.12f, 0.38f), RibColor);
        AddDebris(new(1.82f, 0.1f, -0.12f), new(0.31f, 0.2f, 0.29f), BlackenedSteelColor);
        AddDebris(new(-2.08f, 0.08f, -0.52f), new(0.44f, 0.16f, 0.2f), HullPlateColor);
        AddDebris(new(2.17f, 0.06f, -0.94f), new(0.22f, 0.12f, 0.41f), PipeColor);

        AddSolid(new Vector3(-3.25f, 0.38f, -0.95f), new Vector3(0.9f, 0.76f, 0.72f));
        AddSolid(new Vector3(3.18f, 0.32f, -0.76f), new Vector3(0.82f, 0.64f, 0.68f));
        AddSolid(new Vector3(-2.35f, 0.28f, -0.92f), new Vector3(0.78f, 0.56f, 0.52f));
    }

    private void AddImpactFloorDetails()
    {
        AddScorchMark(new Vector3(0f, 0.012f, -0.86f), new Vector3(2.15f, 0.024f, 1.25f));
        AddScorchMark(new Vector3(-0.35f, 0.014f, -0.25f), new Vector3(1.45f, 0.028f, 0.72f));
        AddDebris(new(-1.15f, 0.035f, -0.92f), new(0.9f, 0.07f, 0.08f), BlackenedSteelColor);
        AddDebris(new(1.12f, 0.035f, -0.72f), new(0.75f, 0.07f, 0.08f), RibColor);
        AddDebris(new(0.48f, 0.04f, -0.55f), new(0.08f, 0.08f, 0.7f), BareSteelColor);
    }

    private void AddSolid(Vector3 localPosition, Vector3 localSize) => objects.Add(new SolidBoxLevelObject(
        "Large Hull Debris", TransformPoint(localPosition), TransformSize(localSize),
        lightsOn => lightsOn ? HullPlateColor : Dim(HullPlateColor), _ => HullWireColor));

    private void AddHullFragment(Vector3 localPosition, Vector3 localSize) =>
        AddDamageDetail(localPosition, localSize, HullPlateColor, HullWireColor, "Torn Hull Plating");

    private void AddBrokenRib(Vector3 localPosition, Vector3 localSize) =>
        AddDamageDetail(localPosition, localSize, RibColor, Color.Black, "Broken Hull Rib");

    private void AddBrokenBrace(Vector3 localPosition, Vector3 localSize) =>
        AddDamageDetail(localPosition, localSize, BraceColor, Color.Black, "Broken Hull Brace");

    private void AddService(Vector3 localPosition, Vector3 localSize, Color color) =>
        AddDamageDetail(localPosition, localSize, color, Color.Black, "Severed Hull Service");

    private void AddDebris(Vector3 localPosition, Vector3 localSize, Color color) =>
        AddDamageDetail(localPosition, localSize, color, Color.Black, "Hull Debris");

    private void AddDamageDetail(Vector3 localPosition, Vector3 localSize, Color color, Color? wireColor = null,
        string name = "Breach Damage") => objects.Add(new BoxLevelObject(name, TransformPoint(localPosition), TransformSize(localSize),
            lightsOn => lightsOn ? color : Dim(color), _ => wireColor ?? Color.Black));

    private void AddScorchMark(Vector3 localPosition, Vector3 localSize)
    {
        objects.Add(new BoxLevelObject(
            "Impact Scorch Mark",
            TransformPoint(localPosition),
            TransformSize(localSize),
            _ => new Color(18, 16, 14, 210),
            _ => new Color(70, 52, 34, 180)));
    }

    private static readonly Color HullPlateColor = new(68, 72, 69, 255);
    private static readonly Color HullHighlightColor = new(87, 91, 85, 255);
    private static readonly Color HullWireColor = new(29, 34, 38, 255);
    private static readonly Color BareSteelColor = new(70, 72, 70, 255);
    private static readonly Color BlackenedSteelColor = new(32, 34, 33, 255);
    private static readonly Color RibColor = new(47, 52, 53, 255);
    private static readonly Color BraceColor = new(57, 61, 60, 255);
    private static readonly Color PipeColor = new(72, 67, 54, 255);
    private static readonly Color CableColor = new(71, 49, 38, 255);
    private static readonly Color CableDarkColor = new(38, 43, 40, 255);
    private static readonly Color SeamColor = new(37, 43, 46, 255);
    private static readonly Color DentColor = new(45, 51, 54, 255);
    private static readonly Color HeatTintColor = new(56, 45, 41, 255);
    private static readonly Color ScorchColor = new(25, 23, 22, 235);
    private static readonly Color ScorchWireColor = new(55, 42, 37, 210);

    private static Color Dim(Color color) => new((byte)(color.R * 0.4f), (byte)(color.G * 0.4f),
        (byte)(color.B * 0.4f), color.A);
}
