using System.Numerics;
using Raylib_cs;

namespace RaylibHaloClone;

public sealed partial class Level
{
    private static readonly Vector3[] PlacementOffsets =
    [
        Vector3.Zero, new(0.8f, 0f, 0f), new(-0.8f, 0f, 0f),
        new(0f, 0f, 0.8f), new(0f, 0f, -0.8f),
        new(1.1f, 0f, 1.1f), new(-1.1f, 0f, 1.1f),
        new(1.1f, 0f, -1.1f), new(-1.1f, 0f, -1.1f)
    ];

    public void DropWeapon(Player player, Weapon? weapon)
    {
        if (weapon is null) return;
        Vector3 flatLook = MathUtils.Flatten(player.LookDirection);
        if (flatLook.LengthSquared() < 0.001f) flatLook = Vector3.UnitZ;
        Vector3 preferred = player.Position + Vector3.Normalize(flatLook) * 1.35f + new Vector3(0f, 0.35f, 0f);
        AddWorldObject(new WeaponPickup(FindClearObjectPosition(preferred, new Vector3(1.05f, 0.25f, 0.35f)), weapon));
    }

    private void AddInitialPickups()
    {
        foreach (PickupSpawnDefinition spawn in pickupSpawns) AddWorldObject(spawn.CreatePickup());
    }

    private void AddWorldObject(WorldInteractable worldObject)
    {
        Vector3 clearPosition = FindClearObjectPosition(worldObject.Position, worldObject.Size);
        if (clearPosition != worldObject.Position)
        {
            worldObject = worldObject switch
            {
                HealthPackPickup => new HealthPackPickup(clearPosition),
                WeaponPickup weaponPickup => new WeaponPickup(clearPosition, weaponPickup.Weapon),
                _ => worldObject
            };
        }
        worldObjects.Add(worldObject);
        AddLevelObject(worldObject);
    }

    private Vector3 FindClearObjectPosition(Vector3 preferredPosition, Vector3 size)
    {
        foreach (Vector3 offset in PlacementOffsets)
        {
            Vector3 candidate = preferredPosition + offset;
            BoundingBox candidateBox = ToBoundingBox(candidate, size);
            if (IntersectsSolid(candidateBox)) continue;
            bool overlapsInteractable = false;
            foreach (IInteractable interactable in interactables)
            {
                if (interactable.IsActive && GeometryMath.Intersects(candidateBox, interactable.Bounds))
                {
                    overlapsInteractable = true;
                    break;
                }
            }
            if (!overlapsInteractable) return candidate;
        }
        return preferredPosition;
    }
}
