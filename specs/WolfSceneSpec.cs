using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Enemies;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Player;
using GdTesting.Scenes.Projectiles;
using GdTesting.Simulation;
using GdTesting.Simulation.Weapons;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class WolfSceneSpec
{
    private const string WolfScenePath = "res://scenes/enemies/wolf.tscn";

    [TestCase]
    public async Task DefaultsToSmallerBodyAndWolfBiteWeapon()
    {
        ISceneRunner runner = ISceneRunner.Load(WolfScenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var wolf = (Pawn)runner.Scene();
        var anim = wolf.GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        AssertObject(wolf.Controller).IsInstanceOf<ChaseAndStrikeController>();
        var controller = (ChaseAndStrikeController)wolf.Controller!;

        AssertThat(wolf.Faction).IsEqual(Faction.Enemy);
        AssertThat(wolf.WeaponKind).IsEqual(WeaponKind.WolfBite);
        AssertInt(wolf.MaxHealth).IsEqual(2);
        AssertInt(wolf.Health).IsEqual(2);
        AssertFloat(wolf.MoveSpeed).IsEqual(52.0f);
        AssertFloat(controller.EngagementRange).IsEqual(18.0f);
        AssertThat(anim.Offset).IsEqual(new Vector2(0, -13));
        AssertString(anim.Animation.ToString()).IsEqual("idle_left");
    }

    [TestCase]
    public async Task WolfBiteJumpsForwardSixteenPixelsAndRecovers()
    {
        ISceneRunner runner = ISceneRunner.Load(WolfScenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var wolf = (Pawn)runner.Scene();
        var anim = wolf.GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        Vector2 start = wolf.Position;

        AssertBool(wolf.TryTriggerAttack()).IsTrue();
        AssertString(anim.Animation.ToString()).IsEqual("attack_left");

        await runner.AwaitMillis(900);

        AssertBool(wolf.Position.IsEqualApprox(start + Vector2.Left * 16)).IsTrue();
        AssertBool(wolf.IsAttacking).IsFalse();
        AssertString(anim.Animation.ToString()).IsEqual("idle_left");
    }

    [TestCase(60, 0, -1, 0)]
    [TestCase(-60, 0, 1, 0)]
    [TestCase(0, 60, 0, -1)]
    [TestCase(0, -60, 0, 1)]
    public async Task WolfApproachesPouncesAndBitesPlayerFromAllFourDirections(
        float spawnOffsetX,
        float spawnOffsetY,
        float expectedPushX,
        float expectedPushY)
    {
        ISceneRunner runner = ISceneRunner.Load("res://scenes/demo_world.tscn", autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        world.GetNodeOrNull("BrownBear")?.Free();
        world.GetNodeOrNull("Spider")?.Free();
        var player = world.GetNode<Pawn>("Player");
        var wolf = world.GetNode<Pawn>("Wolf");
        wolf.Position = player.Position + new Vector2(spawnOffsetX, spawnOffsetY);
        Vector2 start = player.Position;
        var expectedPush = new Vector2(expectedPushX, expectedPushY);

        await runner.AwaitMillis(1100);

        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
        AssertFloat((player.Position - start).Dot(expectedPush)).IsGreater(4.0f);
    }

    [TestCase]
    public async Task WolfIsDefeatedInTwoHits()
    {
        ISceneRunner runner = ISceneRunner.Load("res://scenes/demo_world.tscn", autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        world.GetNodeOrNull("BrownBear")?.Free();
        world.GetNodeOrNull("Spider")?.Free();
        var player = world.GetNode<Pawn>("Player");
        var wolf = world.GetNode<Pawn>("Wolf");
        var controller = (PlayerController)player.Controller!;

        wolf.SetPhysicsProcess(false);
        wolf.Position = player.Position + Vector2.Left * 60;
        controller.SelectSlot(2);
        player.Simulation.SetFacing(FacingDirection.Left);

        for (int shot = 0; shot < 2; shot++)
        {
            AssertBool(player.TryTriggerAttack()).IsTrue();
            await runner.AwaitMillis(850);
            AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(0);
            if (shot == 0)
            {
                AssertInt(wolf.Health).IsEqual(1);
            }
        }

        AssertObject(world.GetNodeOrNull("Wolf")).IsNull();
        AssertInt(world.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Enemy)).IsEqual(0);
    }
}
