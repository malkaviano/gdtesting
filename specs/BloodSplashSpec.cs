using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Equipment;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Projectiles;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Weapons;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class BloodSplashSpec
{
    private const string BloodSplashPath = "res://scenes/effects/blood_splash.tscn";

    [TestCase("res://scenes/projectiles/crossbow_bolt.tscn", true)]
    [TestCase("res://scenes/projectiles/thrown_dagger.tscn", true)]
    [TestCase("res://scenes/projectiles/firebolt.tscn", false)]
    [TestCase("res://scenes/projectiles/venom_glob.tscn", false)]
    public void ProjectileScenesConfigureExpectedCausesBloodSplashFlag(string scenePath, bool expected)
    {
        var projectile = GD.Load<PackedScene>(scenePath).Instantiate<Projectile>();
        try
        {
            AssertBool(projectile.CausesBloodSplash).IsEqual(expected);
        }
        finally
        {
            projectile.Free();
        }
    }

    [TestCase(SpecScenes.Skeleton, false)]
    [TestCase(SpecScenes.Player, true)]
    [TestCase(SpecScenes.Wolf, true)]
    [TestCase(SpecScenes.Spider, true)]
    [TestCase(SpecScenes.Zombie, true)]
    [TestCase(SpecScenes.Werewolf, true)]
    [TestCase(SpecScenes.BrownBear, true)]
    [TestCase("res://scenes/enemies/mage.tscn", true)]
    public void PawnScenesConfigureExpectedShowBloodSplashAndScene(string scenePath, bool expected)
    {
        var pawn = GD.Load<PackedScene>(scenePath).Instantiate<Pawn>();
        try
        {
            AssertBool(pawn.ShowBloodSplash).IsEqual(expected);
            AssertObject(pawn.BloodSplashScene).IsNotNull();
            AssertString(pawn.BloodSplashScene!.ResourcePath).IsEqual(BloodSplashPath);
        }
        finally
        {
            pawn.Free();
        }
    }

    [TestCase(WeaponId.Crossbow, WeaponId.None, AttackInput.Primary, 700u)]
    [TestCase(WeaponId.Axe, WeaponId.Dagger, AttackInput.Secondary, 750u)]
    public async Task BoltAndThrownDaggerSpawnBloodSplashOnBleedingEnemy(
        WeaponId mainWeapon,
        WeaponId offHand,
        AttackInput attack,
        uint waitMillis)
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.WolfArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var arena = runner.Scene();
        var player = arena.GetNode<Pawn>(SceneNodeNames.Player);
        var wolf = arena.GetNode<Pawn>(SceneNodeNames.Wolf);
        wolf.SetPhysicsProcess(false);

        wolf.GlobalPosition = player.BodyCenter + Vector2.Right * 60 - (wolf.BodyCenter - wolf.GlobalPosition);
        await runner.AwaitIdleFrame();

        var equipment = (HumanEquipment)player.Equipment;
        AssertBool(equipment.EquipLoadout(mainWeapon, offHand)).IsTrue();

        var splashes = new List<string>();
        arena.ChildEnteredTree += child =>
        {
            if (child is GpuParticles2D particles)
            {
                splashes.Add(particles.SceneFilePath);
            }
        };

        AssertBool(player.TryTriggerAttack(attack)).IsTrue();
        await runner.AwaitMillis(waitMillis);

        AssertInt(wolf.Health).IsEqual(wolf.MaxHealth - 1);
        AssertInt(splashes.Count(path => path == BloodSplashPath)).IsEqual(1);
    }

    [TestCase(WeaponId.Longsword, WeaponId.None, AttackInput.Primary, 20, 350u)]
    [TestCase(WeaponId.Crossbow, WeaponId.None, AttackInput.Primary, 60, 700u)]
    [TestCase(WeaponId.Longsword, WeaponId.Dagger, AttackInput.Secondary, 60, 750u)]
    public async Task SkeletonSuppressesBloodSplashForMeleeAndProjectiles(
        WeaponId mainWeapon,
        WeaponId offHand,
        AttackInput attack,
        int distance,
        uint waitMillis)
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.SkeletonArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var arena = runner.Scene();
        var player = arena.GetNode<Pawn>(SceneNodeNames.Player);
        var skeleton = arena.GetNode<Pawn>(SceneNodeNames.Skeleton);
        AssertBool(skeleton.ShowBloodSplash).IsFalse();
        skeleton.SetPhysicsProcess(false);

        skeleton.GlobalPosition = player.BodyCenter + Vector2.Right * distance - (skeleton.BodyCenter - skeleton.GlobalPosition);
        await runner.AwaitIdleFrame();

        var equipment = (HumanEquipment)player.Equipment;
        AssertBool(equipment.EquipLoadout(mainWeapon, offHand)).IsTrue();

        var splashes = new List<string>();
        arena.ChildEnteredTree += child =>
        {
            if (child is GpuParticles2D particles)
            {
                splashes.Add(particles.SceneFilePath);
            }
        };

        AssertBool(player.TryTriggerAttack(attack)).IsTrue();
        await runner.AwaitMillis(waitMillis);

        AssertInt(skeleton.Health).IsEqual(skeleton.MaxHealth - 1);
        AssertBool(splashes.Contains(BloodSplashPath)).IsFalse();
    }

    [TestCase("res://scenes/arenas/mage_arena.tscn", "Mage", 950u, "res://scenes/effects/firebolt_impact.tscn")]
    [TestCase(SpecScenes.SpiderArena, SceneNodeNames.Spider, 1100u, "res://scenes/effects/venom_splash.tscn")]
    public async Task NonBleedingProjectilesSpawnOwnImpactWithoutBloodSplash(
        string arenaScene,
        string enemyName,
        uint waitMillis,
        string expectedImpactScene)
    {
        ISceneRunner runner = ISceneRunner.Load(arenaScene, autoFree: true);
        await runner.AwaitIdleFrame();

        var arena = runner.Scene();
        var player = arena.GetNode<Pawn>(SceneNodeNames.Player);
        var enemy = arena.GetNode<Pawn>(enemyName);
        player.GlobalPosition += enemy.BodyCenter + Vector2.Right * 80 - player.BodyCenter;

        var splashes = new List<string>();
        arena.ChildEnteredTree += child =>
        {
            if (child is GpuParticles2D particles)
            {
                splashes.Add(particles.SceneFilePath);
            }
        };

        await runner.AwaitMillis(waitMillis);

        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
        AssertBool(splashes.Contains(expectedImpactScene)).IsTrue();
        AssertBool(splashes.Contains(BloodSplashPath)).IsFalse();
    }
}
