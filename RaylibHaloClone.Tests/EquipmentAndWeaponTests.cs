using System.Numerics;
using Raylib_cs;
using Xunit;

namespace RaylibHaloClone.Tests;

public sealed class EquipmentTests
{
    [Fact]
    public void DefaultLoadoutAndSlotsAreDeterministic()
    {
        var equipment = new Equipment();
        equipment.ResetToDefaultMissionLoadout();
        Assert.Equal("MA5B Rifle", equipment.PrimaryWeapon?.Name);
        Assert.Null(equipment.SecondaryWeapon);
        Assert.Equal("M6D Pistol", equipment.Sidearm?.Name);
        Assert.Equal(EquippedSlot.Primary, equipment.EquippedSlot);
        Assert.Equal(1, equipment.MedkitCount);

        equipment.EquipSlot(EquippedSlot.Secondary);
        Assert.Null(equipment.CurrentWeapon);
        Assert.Null(equipment.RemoveCurrentWeapon());
    }

    [Fact]
    public void WeaponsCanBeReplacedAndRemoved()
    {
        var equipment = new Equipment();
        var rifle = Weapon.CreateRifle();
        var replacement = Weapon.CreateRifle();
        equipment.SetWeapon(EquippedSlot.Primary, rifle);
        Assert.Same(rifle, equipment.SetWeapon(EquippedSlot.Primary, replacement));
        equipment.EquipSlot(EquippedSlot.Primary);
        Assert.Same(replacement, equipment.RemoveCurrentWeapon());
        Assert.Null(equipment.CurrentWeapon);
    }

    [Fact]
    public void ResourceCapacitiesAndUseAreEnforced()
    {
        var equipment = new Equipment();
        Assert.True(equipment.AddMedkit());
        Assert.True(equipment.AddMedkit());
        Assert.True(equipment.AddMedkit());
        Assert.False(equipment.AddMedkit());
        Assert.True(equipment.UseMedkit());

        Assert.True(equipment.AddLethal(LethalType.FragGrenade, 9));
        Assert.Equal(Equipment.MaxLethals, equipment.LethalCount);
        Assert.True(equipment.UseLethal());
        Assert.True(equipment.UseLethal());
        Assert.False(equipment.UseLethal());
        Assert.Equal(LethalType.None, equipment.LethalType);

        Assert.True(equipment.AddSpecial(SpecialType.EquipmentModule, 9));
        Assert.Equal(Equipment.MaxSpecials, equipment.SpecialCount);
        Assert.True(equipment.UseSpecial());
        Assert.False(equipment.UseSpecial());
    }
}

public sealed class WeaponTests
{
    private static readonly IWorldQuery EmptyWorld = new BoxWorld();

    [Fact]
    public void AmmoCooldownReloadAndReserveTransferWork()
    {
        var weapon = new Weapon("test", WeaponCategory.Primary, true, 1f, 20f, .5f, 3, 2, 1f);
        Assert.True(weapon.Fire(Vector3.Zero, Vector3.UnitZ, [], EmptyWorld).Fired);
        Assert.False(weapon.Fire(Vector3.Zero, Vector3.UnitZ, [], EmptyWorld).Fired);
        weapon.Update(.5f);
        Assert.True(weapon.Fire(Vector3.Zero, Vector3.UnitZ, [], EmptyWorld).Fired);
        weapon.Reload();
        Assert.True(weapon.IsReloading);
        weapon.Update(1f);
        Assert.Equal(3, weapon.MagazineAmmo);
        Assert.Equal(0, weapon.ReserveAmmo);
    }

    [Fact]
    public void NearestEnemyIsDamagedAndTraceStopsThere()
    {
        var weapon = new Weapon("test", WeaponCategory.Primary, false, 25f, 50f, 0f, 2, 0, 0f);
        var near = new Enemy(new Vector3(0f, 0f, 5f));
        var far = new Enemy(new Vector3(0f, 0f, 10f));
        WeaponFireResult result = weapon.Fire(new Vector3(0f, 1f, 0f), Vector3.UnitZ, [far, near], EmptyWorld);
        Assert.True(result.Hit);
        Assert.Equal(75f, near.Health);
        Assert.Equal(100f, far.Health);
        Assert.InRange(result.TraceEnd.Z, 4.5f, 5f);
    }

    [Fact]
    public void WorldGeometryBlocksDamageAndSetsTrace()
    {
        BoundingBox wall = new(new Vector3(-1f, 0f, 3f), new Vector3(1f, 3f, 4f));
        var weapon = new Weapon("test", WeaponCategory.Primary, false, 25f, 50f, 0f, 2, 0, 0f);
        var enemy = new Enemy(new Vector3(0f, 0f, 8f));
        WeaponFireResult result = weapon.Fire(new Vector3(0f, 1f, 0f), Vector3.UnitZ, [enemy], new BoxWorld(wall));
        Assert.False(result.Hit);
        Assert.Equal(100f, enemy.Health);
        Assert.Equal(3f, result.TraceEnd.Z, 3);
    }

    [Fact]
    public void ClosedDoorBlocksShotAndOpenDoorDoesNot()
    {
        var door = new Door("door", "Door", new Vector3(0f, 1f, 4f), new Vector3(2f, 2f, .2f), Color.Gray, Color.SkyBlue);
        var enemy = new Enemy(new Vector3(0f, 0f, 8f));
        var world = new DoorWorld(door);
        var blockedWeapon = new Weapon("test", WeaponCategory.Primary, false, 25f, 20f, 0f, 1, 0, 0f);
        Assert.False(blockedWeapon.Fire(new Vector3(0f, 1f, 0f), Vector3.UnitZ, [enemy], world).Hit);
        door.Open();
        var openWeapon = new Weapon("test", WeaponCategory.Primary, false, 25f, 20f, 0f, 1, 0, 0f);
        Assert.True(openWeapon.Fire(new Vector3(0f, 1f, 0f), Vector3.UnitZ, [enemy], world).Hit);
    }

    [Fact]
    public void MissUsesMaximumRange()
    {
        var weapon = new Weapon("test", WeaponCategory.Primary, false, 1f, 17f, 0f, 1, 0, 0f);
        WeaponFireResult result = weapon.Fire(Vector3.Zero, Vector3.UnitZ, [], EmptyWorld);
        Assert.Equal(17f, result.TraceEnd.Z);
    }

    private sealed class DoorWorld(Door door) : IWorldQuery
    {
        public bool TryRaycast(Vector3 origin, Vector3 direction, float maximumDistance, out WorldRayHit hit)
        {
            if (!door.IsOpen && GeometryMath.TryRayBox(origin, direction, door.CollisionBox, maximumDistance, out float distance))
            {
                hit = new WorldRayHit(distance, origin + Vector3.Normalize(direction) * distance, door.CollisionBox);
                return true;
            }
            hit = default;
            return false;
        }
    }

    private sealed class BoxWorld(params BoundingBox[] boxes) : IWorldQuery
    {
        public bool TryRaycast(Vector3 origin, Vector3 direction, float maximumDistance, out WorldRayHit hit)
        {
            float closest = maximumDistance;
            BoundingBox foundBox = default;
            bool found = false;
            foreach (BoundingBox box in boxes)
            {
                if (!GeometryMath.TryRayBox(origin, direction, box, closest, out float distance)) continue;
                closest = distance;
                foundBox = box;
                found = true;
            }
            hit = found ? new WorldRayHit(closest, origin + Vector3.Normalize(direction) * closest, foundBox) : default;
            return found;
        }
    }
}
