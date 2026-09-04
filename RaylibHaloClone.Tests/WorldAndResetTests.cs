using System.Numerics;
using Raylib_cs;
using Xunit;

namespace RaylibHaloClone.Tests;

public sealed class DoorTests
{
    private static Door Create(DoorState state = DoorState.ClosedUnlocked) =>
        new("door", "Door", new Vector3(0f, 1f, 0f), new Vector3(2f, 2f, .2f), Color.Gray, Color.SkyBlue, state);

    [Fact]
    public void InitialStateAndResetArePreserved()
    {
        Door door = Create();
        Assert.Equal(DoorState.ClosedUnlocked, door.State);
        door.Open();
        Assert.True(door.IsOpen);
        door.Reset();
        Assert.Equal(DoorState.ClosedUnlocked, door.State);
    }

    [Fact]
    public void LockedDoorCannotOpenOrToggle()
    {
        Door door = Create(DoorState.Locked);
        door.Open();
        Assert.False(door.IsOpen);
        Assert.False(door.TryToggle(new BoundingBox(new Vector3(4f), new Vector3(5f))));
    }

    [Fact]
    public void OpenDoorRefusesToCloseOnObstruction()
    {
        Door door = Create();
        Assert.True(door.TryToggle(new BoundingBox(new Vector3(4f), new Vector3(5f))));
        Assert.True(door.IsOpen);
        Assert.False(door.TryToggle(door.CollisionBox));
        Assert.True(door.IsOpen);
        Assert.True(door.TryToggle(new BoundingBox(new Vector3(4f), new Vector3(5f))));
        Assert.False(door.IsOpen);
    }
}

public sealed class ModuleConnectionTests
{
    private static ModuleConnectionPoint Point(string id, Vector3 position, Vector3 normal) =>
        new(id, position, new Vector3(.2f, 2.5f, 2f), normal, Vector3.Zero);

    [Fact]
    public void AlignedConnectionSucceedsAndPointsCannotBeReused()
    {
        var first = Point("a", Vector3.Zero, Vector3.UnitX);
        var second = Point("b", Vector3.Zero, -Vector3.UnitX);
        ModuleConnection connection = ModuleConnection.Connect("join", first, second);
        Assert.True(first.IsResolved);
        Assert.True(second.IsResolved);
        Assert.Throws<InvalidOperationException>(() => ModuleConnection.Connect("again", first, Point("c", Vector3.Zero, -Vector3.UnitX)));
        Assert.Equal(DoorState.ClosedUnlocked, connection.Door.State);
    }

    [Fact]
    public void MisalignmentIsRejected()
    {
        Assert.Throws<InvalidOperationException>(() =>
            ModuleConnection.Connect("bad", Point("a", Vector3.Zero, Vector3.UnitX), Point("b", new Vector3(2f, 0f, 0f), -Vector3.UnitX)));
    }

    [Fact]
    public void SealedConnectionIsLocked()
    {
        var point = Point("a", Vector3.Zero, Vector3.UnitX);
        ModuleConnection connection = ModuleConnection.Seal("seal", point);
        Assert.True(point.IsResolved);
        Assert.Equal(DoorState.Locked, connection.Door.State);
    }
}

public sealed class CollisionQueryTests
{
    [Fact]
    public void PureRayBoxHandlesOriginInsideAndSelectsNearest()
    {
        BoundingBox box = new(new Vector3(-1f), new Vector3(1f));
        Assert.True(GeometryMath.TryRayBox(Vector3.Zero, Vector3.UnitZ, box, 10f, out float insideDistance));
        Assert.Equal(0f, insideDistance);
        Assert.True(GeometryMath.TryRayBox(new Vector3(0f, 0f, -4f), Vector3.UnitZ, box, 10f, out float distance));
        Assert.Equal(3f, distance);
    }

    [Fact]
    public void LevelIncludesStaticAndClosedDoorsButExcludesOpenDoors()
    {
        var level = new Level();
        Assert.True(level.CollisionBoxes.GetEnumerator().MoveNext());
        Door door = level.Doors.First(d => d.InitialState != DoorState.Locked);
        BoundingBox bounds = door.CollisionBox;
        Vector3 direction = bounds.Max.X - bounds.Min.X < bounds.Max.Z - bounds.Min.Z ? Vector3.UnitX : Vector3.UnitZ;
        Vector3 center = (bounds.Min + bounds.Max) / 2f;
        Vector3 origin = center - direction * 2f;
        Assert.True(level.TryRaycast(origin, direction, 4f, out _));
        door.Open();
        Assert.DoesNotContain(bounds, level.CollisionBoxes);
        Door lockedDoor = level.Doors.First(d => d.State == DoorState.Locked);
        Assert.Contains(lockedDoor.CollisionBox, level.CollisionBoxes);
        Assert.False(typeof(ICollection<BoundingBox>).IsAssignableFrom(typeof(CollisionBoxEnumerable)));
    }

    [Fact]
    public void NearestWorldObstructionIsReturned()
    {
        var level = new Level();
        BoundingBox first = level.CollisionBoxes.First();
        Vector3 center = (first.Min + first.Max) / 2f;
        Vector3 origin = new(first.Min.X - 2f, center.Y, center.Z);
        Assert.True(level.TryRaycast(origin, Vector3.UnitX, 10f, out WorldRayHit hit));
        Assert.InRange(hit.Distance, 0f, 2.01f);
    }
}

public sealed class ResetTests
{
    [Fact]
    public void LevelResetRestoresDoorsSwitchesLightsAndPickupsWithoutAccumulation()
    {
        var level = new Level();
        var player = new Player(level.PlayerSpawnPosition, level.PlayerSpawnLookDirection);
        int declaredPickupCount = level.PickupSpawns.Count;
        Assert.Equal(declaredPickupCount, level.Interactables.OfType<WorldInteractable>().Count());
        Assert.All(level.Interactables.OfType<WorldInteractable>(), pickup =>
            Assert.False(level.IntersectsSolid(pickup.Bounds)));

        Door door = level.Doors.First(d => d.InitialState == DoorState.ClosedUnlocked);
        door.Open();
        InteractableSwitch light = level.Switches.First(s => s.Type == SwitchType.Lights);
        level.ActivateSwitch(light, player);
        InteractableSwitch extraction = level.Switches.First(s => s.Type == SwitchType.ExitActivation);
        level.ActivateSwitch(extraction, player);
        Assert.True(level.LightsOn);
        Assert.True(level.ExitSwitchActivated);

        level.DropWeapon(player, player.DropCurrentWeapon());
        Assert.Equal(declaredPickupCount + 1, level.Interactables.OfType<WorldInteractable>().Count());
        WorldInteractable pickup = level.Interactables.OfType<WorldInteractable>().First();
        pickup.Interact(player, level);
        level.ResetInteractiveState();
        level.ResetInteractiveState();

        Assert.False(level.LightsOn);
        Assert.False(level.ExitSwitchActivated);
        Assert.Equal(door.InitialState, door.State);
        Assert.All(level.Switches, item => Assert.Equal(SwitchState.Off, item.State));
        Assert.Equal(declaredPickupCount, level.Interactables.OfType<WorldInteractable>().Count());
    }

    [Fact]
    public void ElectricalEffectResetClearsTransientState()
    {
        var effect = new BrokenElectricalCableObject(Vector3.Zero, Vector3.UnitX);
        for (int i = 0; i < 70 && !effect.IsFlashing; i++) effect.Update(.1f);
        Assert.True(effect.IsFlashing);
        Assert.True(effect.ActiveSparkCount > 0);
        effect.Reset();
        Assert.False(effect.IsFlashing);
        Assert.Equal(0, effect.ActiveSparkCount);
    }

    [Fact]
    public void EnemyAndLoadoutResetDataCreateFreshState()
    {
        var level = new Level();
        Enemy enemy = level.EnemySpawns[0].CreateEnemy();
        enemy.TakeDamage(90f);
        Assert.Equal(10f, enemy.Health);
        Enemy resetEnemy = level.EnemySpawns[0].CreateEnemy();
        Assert.Equal(100f, resetEnemy.Health);

        var player = new Player(level.PlayerSpawnPosition);
        player.DropCurrentWeapon();
        player.Reset(level.PlayerSpawnPosition);
        Assert.Equal("MA5B Rifle", player.CurrentWeapon?.Name);
    }

    [Fact]
    public void BufferedJumpSurvivesUntilFixedStepAndIsConsumedOnce()
    {
        var level = new Level();
        var player = new Player(level.PlayerSpawnPosition);
        player.CaptureSimulationInput(false, false, false, false, false, true);
        for (int i = 0; i < 3; i++) player.FixedUpdate(level, 1f / 60f);
        Assert.True(player.Position.Y > level.PlayerSpawnPosition.Y);
        for (int i = 0; i < 360; i++) player.FixedUpdate(level, 1f / 60f);
        Assert.Equal(0f, player.Position.Y, 3);
    }
}
