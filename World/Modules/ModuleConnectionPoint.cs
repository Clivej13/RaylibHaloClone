using System.Numerics;

namespace RaylibHaloClone;

/// <summary>Describes an open module doorway in world space. The outward normal points away from its owning room.</summary>
public sealed class ModuleConnectionPoint
{
    internal ModuleConnectionPoint(string id, Vector3 position, Vector3 size, Vector3 outwardNormal, Vector3 buttonOffset)
    {
        Id = id;
        Position = position;
        Size = size;
        OutwardNormal = MathUtils.SafeNormalize(outwardNormal, Vector3.UnitZ);
        ButtonOffset = buttonOffset;
    }

    public string Id { get; }
    public Vector3 Position { get; }
    public Vector3 Size { get; }
    public Vector3 OutwardNormal { get; }
    public Vector3 ButtonOffset { get; }
    public bool IsResolved { get; internal set; }
}
