using System.Collections.Generic;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Player;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class SweptMeleeSpec
{
    [TestCase]
    public async Task LongswordThrustHitsTargetEarlyInTravelOnceAndCanHitAgainAfterCooldown()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.BrownBearArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var bear = world.GetNode<Pawn>(SceneNodeNames.BrownBear);
        bear.SetPhysicsProcess(false);

        ((PlayerController)player.Controller!).SelectSlot(1);
        player.Simulation.SetFacing(FacingDirection.Right);

        // Place Bear 32 px right from body center so the thrust corridor hits early and overlaps multiple ticks.
        bear.GlobalPosition += player.BodyCenter - bear.BodyCenter + Vector2.Right * 32;
        int initialHealth = bear.Health;

        AssertBool(player.TryTriggerAttack(AttackInput.Secondary)).IsTrue();
        await runner.AwaitMillis(450);

        AssertInt(bear.Health).IsEqual(initialHealth - 1);
        AssertBool(player.IsAttacking).IsFalse();

        await runner.AwaitMillis(200);
        AssertBool(player.IsOnCooldown).IsFalse();

        AssertBool(player.TryTriggerAttack(AttackInput.Secondary)).IsTrue();
        await runner.AwaitMillis(450);

        AssertInt(bear.Health).IsEqual(initialHealth - 2);
    }

    [TestCase]
    public async Task WolfPounceHitsTargetPlacedAlongJumpPathWithoutMultiHit()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.WolfArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var wolf = world.GetNode<Pawn>(SceneNodeNames.Wolf);
        player.SetPhysicsProcess(false);

        wolf.Simulation.SetFacing(FacingDirection.Right);
        Vector2 wolfFront = SurfaceTrace.FindFrontSurface(wolf.Hurtbox, FacingDirection.Right);

        // Position Player mid-pounce (8 px ahead of Wolf's starting snout) so Wolf drives into Player across several active ticks.
        player.GlobalPosition += (wolfFront + Vector2.Right * 8) - player.BodyCenter;
        int initialHealth = player.Health;

        AssertBool(wolf.TryTriggerAttack()).IsTrue();
        await runner.AwaitMillis(650);

        AssertInt(player.Health).IsEqual(initialHealth - 1);
    }

    [TestCase]
    public async Task SweptMeleeQueryCatchesTargetStrictlyBetweenStepEndpoints()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.SpiderArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var spider = world.GetNode<Pawn>(SceneNodeNames.Spider);
        spider.SetPhysicsProcess(false);

        var sweptStrike = new SweptMeleeEffect(
            TriggerTimeSeconds: 0.0,
            ForwardOffset: 0.0f,
            Radius: 7.0f,
            ActiveDurationSeconds: 0.2,
            Damage: 1,
            Knockback: 0.0f,
            Origin: EffectOrigin.BodyCenter);

        // Segment endpoints are 30 px left/right of Spider (Spider radius = 10, strike radius = 7), so neither circle reaches it alone.
        Vector2 startCenter = spider.BodyCenter + Vector2.Left * 30;
        Vector2 endCenter = spider.BodyCenter + Vector2.Right * 30;
        var hitTargets = new HashSet<IDamageable>();

        AssertBool(MeleeCombat.Strike(player, FacingDirection.Right, sweptStrike, startCenter, endCenter, hitTargets)).IsTrue();
        AssertInt(spider.Health).IsEqual(spider.MaxHealth - 1);

        // Repeating the query within the same attack deduplicates already-hit targets.
        AssertBool(MeleeCombat.Strike(player, FacingDirection.Right, sweptStrike, startCenter, endCenter, hitTargets)).IsFalse();
        AssertInt(spider.Health).IsEqual(spider.MaxHealth - 1);

        var splash = world.GetChildren().OfType<GpuParticles2D>().Single();
        AssertString(splash.SceneFilePath).IsEqual("res://scenes/effects/blood_splash.tscn");
        AssertBool(splash.GlobalPosition.IsEqualApprox(spider.BodyCenter)).IsTrue();
        await runner.AwaitMillis(500);
        AssertBool(GodotObject.IsInstanceValid(splash)).IsFalse();
    }

    [TestCase]
    public async Task ContinuousCanReachDetectsTargetAnywhereAlongLungeCorridor()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.WolfArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var wolf = world.GetNode<Pawn>(SceneNodeNames.Wolf);
        player.SetPhysicsProcess(false);
        wolf.SetPhysicsProcess(false);

        AttackMove bite = wolf.EquippedWeapon.PrimaryAttack!;
        var strike = (SweptMeleeEffect)bite.Effect!;

        // Check start, mid-corridor (offset laterally), and far end of the 16 px jump corridor.
        Vector2 wolfFront = SurfaceTrace.FindFrontSurface(wolf.Hurtbox, FacingDirection.Right);
        foreach (Vector2 offset in new[] { new Vector2(4.0f, 0.0f), new Vector2(10.0f, 12.0f), new Vector2(22.0f, 0.0f) })
        {
            player.GlobalPosition += (wolfFront + offset) - player.BodyCenter;
            await runner.AwaitMillis(50);
            AssertBool(MeleeCombat.CanReach(wolf, player, FacingDirection.Right, strike, bite.Motion, 1.0 / 60.0)).IsTrue();
        }

        // Far outside the corridor returns false.
        player.GlobalPosition += (wolfFront + new Vector2(60.0f, 0.0f)) - player.BodyCenter;
        await runner.AwaitMillis(50);
        AssertBool(MeleeCombat.CanReach(wolf, player, FacingDirection.Right, strike, bite.Motion, 1.0 / 60.0)).IsFalse();
    }
}
