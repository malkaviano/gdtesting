using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Props;
using GdTesting.Scenes.World;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class GameMasterSpec
{
    private const string BloodSplashPath = "res://scenes/effects/blood_splash.tscn";
    private const string FireboltImpactPath = "res://scenes/effects/firebolt_impact.tscn";

    [TestCase]
    public async Task IsRegisteredAsAutoloadInSceneTree()
    {
        var (_, world) = await SpecWorld.CreateEmptyAsync();

        GameMaster? autoload = world.GetTree().Root.GetNodeOrNull<GameMaster>(nameof(GameMaster));
        AssertObject(autoload).IsNotNull();
        AssertObject(GameMaster.Instance).IsSame(autoload);
    }

    [TestCase]
    public async Task ApplyHitCoordinatesPawnDamageVfxHoldKnockbackAndCorpseDeathOnce()
    {
        var (_, arena, player, wolf) = await SpecWorld.CreateDuelAsync(SpecScenes.Wolf, pauseEnemy: true);

        Vector2 start = wolf.GlobalPosition;
        var impactScene = GD.Load<PackedScene>(FireboltImpactPath);
        GameMaster.Instance.ApplyHit(new HitInfo(
            Attacker: player,
            Target: wolf,
            Damage: 1,
            Knockback: Vector2.Right * 6,
            HoldDurationSeconds: 0.5,
            ImpactPosition: wolf.BodyCenter,
            CausesBloodSplash: true,
            ImpactScene: impactScene));

        AssertInt(wolf.Health).IsEqual(wolf.MaxHealth - 1);
        AssertBool(wolf.IsHeld).IsTrue();
        // Hold suppresses knockback on non-lethal hit just like Pawn gameplay expects.
        AssertBool(wolf.GlobalPosition.IsEqualApprox(start)).IsTrue();
        AssertInt(arena.GetChildren().OfType<GpuParticles2D>().Count(p => p.SceneFilePath == BloodSplashPath)).IsEqual(1);
        AssertInt(arena.GetChildren().OfType<GpuParticles2D>().Count(p => p.SceneFilePath == FireboltImpactPath)).IsEqual(1);

        // Now test lethal hit + corpse spawn on Skeleton and repeat-hit guard in same frame.
        var (_, skArena, skPlayer, skeleton) = await SpecWorld.CreateDuelAsync(SpecScenes.Skeleton, pauseEnemy: true);

        var lethalHit = new HitInfo(skPlayer, skeleton, skeleton.Health, Vector2.Zero, CausesBloodSplash: true);
        GameMaster.Instance.ApplyHit(lethalHit);
        GameMaster.Instance.ApplyHit(lethalHit);

        AssertBool(skeleton.IsAlive).IsFalse();
        AssertBool(skeleton.IsQueuedForDeletion()).IsTrue();
        AssertInt(skArena.GetChildren().OfType<Corpse>().Count()).IsEqual(1);
        AssertInt(skArena.GetChildren().OfType<GpuParticles2D>().Count(p => p.SceneFilePath == BloodSplashPath)).IsEqual(0);
    }

    [TestCase]
    public async Task ApplyHitDestroysFragilePropWithoutDebrisAndIgnoresRepeatHits()
    {
        Pawn player = SpecWorld.InstantiatePawn(SpecScenes.Player);
        DestructibleProp barrel = SpecWorld.InstantiateProp(SpecScenes.Barrel, Vector2.Right * 32);
        barrel.DestroyedTexture = null;
        barrel.MaxHealth = 1;
        (ISceneRunner runner, _) = await SpecWorld.CreateWorldAsync(player, barrel);

        var hit = new HitInfo(player, barrel, 1, Vector2.Zero);
        GameMaster.Instance.ApplyHit(hit);
        GameMaster.Instance.ApplyHit(hit);

        AssertBool(barrel.IsAlive).IsFalse();
        AssertInt((int)barrel.CollisionLayer).IsEqual(0);
        AssertBool(barrel.IsQueuedForDeletion()).IsTrue();

        await runner.AwaitIdleFrame();
        AssertBool(GodotObject.IsInstanceValid(barrel)).IsFalse();
    }

    [TestCase]
    public async Task GameMasterReleasesHoldOnAttackerDeathTreeExitAndOwnershipTransfer()
    {
        Pawn player = SpecWorld.InstantiatePawn(SpecScenes.Player);
        Pawn zombieA = SpecWorld.InstantiatePawn(SpecScenes.Zombie, new Vector2(40, 0));
        Pawn zombieB = SpecWorld.InstantiatePawn(SpecScenes.Zombie, new Vector2(80, 0));
        (ISceneRunner runner, _) = await SpecWorld.CreateWorldAsync(
            () =>
            {
                zombieA.SetPhysicsProcess(false);
                zombieB.SetPhysicsProcess(false);
            },
            player,
            zombieA,
            zombieB);

        // Transferring hold from zombieA to zombieB prevents zombieA's death from clearing zombieB's hold.
        GameMaster.Instance.ApplyHit(new HitInfo(zombieA, player, 0, Vector2.Zero, HoldDurationSeconds: 2.0));
        AssertBool(player.IsHeld).IsTrue();

        GameMaster.Instance.ApplyHit(new HitInfo(zombieB, player, 0, Vector2.Zero, HoldDurationSeconds: 2.0));
        GameMaster.Instance.ApplyHit(new HitInfo(player, zombieA, zombieA.Health, Vector2.Zero));
        AssertBool(player.IsHeld).IsTrue();

        // Removing the active holding attacker from the tree immediately releases the victim's hold.
        zombieB.QueueFree();
        await runner.AwaitIdleFrame();
        AssertBool(player.IsHeld).IsFalse();
    }
}
