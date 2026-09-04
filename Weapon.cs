using System.Numerics;
using Raylib_cs;

namespace RaylibHaloClone;

public readonly record struct WeaponFireResult(bool Fired, bool Hit, Vector3 TraceEnd);

public enum WeaponCategory
{
    Primary,
    Secondary,
    Sidearm
}

public sealed class Weapon
{
    private readonly int startingReserveAmmo;
    private float cooldownRemaining;
    private float reloadRemaining;

    public Weapon(string name, WeaponCategory category, bool isAutomatic, float damage, float range, float fireCooldown, int magazineSize, int reserveAmmo, float reloadTime)
    {
        Name = name;
        Category = category;
        IsAutomatic = isAutomatic;
        Damage = damage;
        Range = range;
        FireCooldown = fireCooldown;
        MagazineSize = magazineSize;
        MagazineAmmo = magazineSize;
        ReserveAmmo = reserveAmmo;
        startingReserveAmmo = reserveAmmo;
        ReloadTime = reloadTime;
    }

    public string Name { get; }
    public WeaponCategory Category { get; }
    public bool IsAutomatic { get; }
    public float Damage { get; }
    public float Range { get; }
    public float FireCooldown { get; }
    public int MagazineSize { get; }
    public int MagazineAmmo { get; private set; }
    public int ReserveAmmo { get; private set; }
    public float ReloadTime { get; }
    public bool IsReloading => reloadRemaining > 0f;
    public bool CanFire => cooldownRemaining <= 0f && !IsReloading && MagazineAmmo > 0;

    public static Weapon CreateRifle() => new("MA5B Rifle", WeaponCategory.Primary, true, 34f, 60f, 0.1f, 32, 160, 1.4f);
    public static Weapon CreateShotgun() => new("M90 Shotgun", WeaponCategory.Secondary, false, 82f, 24f, 0.85f, 6, 36, 1.8f);
    public static Weapon CreatePistol() => new("M6D Pistol", WeaponCategory.Sidearm, false, 24f, 42f, 0.32f, 12, 72, 1.2f);

    public void Reset()
    {
        MagazineAmmo = MagazineSize;
        ReserveAmmo = startingReserveAmmo;
        cooldownRemaining = 0f;
        reloadRemaining = 0f;
    }

    public void Update(float deltaTime)
    {
        cooldownRemaining = MathF.Max(0f, cooldownRemaining - deltaTime);

        if (!IsReloading)
        {
            return;
        }

        reloadRemaining = MathF.Max(0f, reloadRemaining - deltaTime);
        if (reloadRemaining <= 0f)
        {
            FinishReload();
        }
    }

    public void Reload()
    {
        if (IsReloading || MagazineAmmo >= MagazineSize || ReserveAmmo <= 0)
        {
            return;
        }

        reloadRemaining = ReloadTime;
    }

    public WeaponFireResult Fire(Vector3 origin, Vector3 direction, IReadOnlyList<Enemy> enemies, IWorldQuery world)
    {
        if (!CanFire) return new WeaponFireResult(false, false, origin);

        MagazineAmmo--;
        cooldownRemaining = FireCooldown;
        Vector3 normalized = MathUtils.SafeNormalize(direction, Vector3.UnitZ);
        float closestDistance = Range;
        Enemy? closestEnemy = null;
        bool worldObstruction = world.TryRaycast(origin, normalized, Range, out WorldRayHit worldHit);
        if (worldObstruction) closestDistance = worldHit.Distance;

        foreach (Enemy enemy in enemies)
        {
            if (!enemy.IsAlive ||
                !GeometryMath.TryRayBox(origin, normalized, enemy.Hitbox, closestDistance, out float distance))
                continue;
            if (distance < closestDistance || (!worldObstruction && distance <= closestDistance))
            {
                closestDistance = distance;
                closestEnemy = enemy;
                worldObstruction = false;
            }
        }

        if (closestEnemy is not null) closestEnemy.TakeDamage(Damage);
        return new WeaponFireResult(true, closestEnemy is not null, origin + normalized * closestDistance);
    }

    private void FinishReload()
    {
        int neededAmmo = MagazineSize - MagazineAmmo;
        int ammoToLoad = Math.Min(neededAmmo, ReserveAmmo);
        MagazineAmmo += ammoToLoad;
        ReserveAmmo -= ammoToLoad;
    }
}
