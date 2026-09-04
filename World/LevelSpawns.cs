using System.Numerics;

namespace RaylibHaloClone;

public enum EnemyArchetype { Marine }

public readonly record struct EnemySpawnDefinition(Vector3 Position, Vector3 Facing, EnemyArchetype Archetype = EnemyArchetype.Marine)
{
    public Enemy CreateEnemy() => new(Position, facingDirection: Facing);
}

public enum PickupKind { Medkit, Rifle, Shotgun, Pistol }

public readonly record struct PickupSpawnDefinition(PickupKind Kind, Vector3 Position)
{
    public WorldInteractable CreatePickup() => Kind switch
    {
        PickupKind.Medkit => new HealthPackPickup(Position),
        PickupKind.Rifle => new WeaponPickup(Position, Weapon.CreateRifle()),
        PickupKind.Shotgun => new WeaponPickup(Position, Weapon.CreateShotgun()),
        PickupKind.Pistol => new WeaponPickup(Position, Weapon.CreatePistol()),
        _ => throw new ArgumentOutOfRangeException(nameof(Kind))
    };
}
