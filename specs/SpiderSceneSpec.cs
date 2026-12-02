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
public sealed class SpiderSceneSpec
{
    private const string SpiderScenePath = "res://scenes/enemies/spider.tscn";

    [TestCase]
    public async Task DefaultsToTopDownBodyAndSpiderVenomWeapon()
    {
        ISceneRunner runner = ISceneRunner.Load(SpiderScenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var spider = (Pawn)runner.Scene();
        var anim = spider.GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        AssertObject(spider.Controller).IsInstanceOf<ChaseAndStrikeController>();
        var controller = (ChaseAndStrikeController)spider.Controller!;

        AssertThat(spider.Faction).IsEqual(Faction.Enemy);
        AssertThat(spider.WeaponKind).IsEqual(WeaponKind.SpiderVenom);
        AssertInt(spider.MaxHealth).IsEqual(2);
        AssertInt(spider.Health).IsEqual(2);
        AssertFloat(spider.MoveSpeed).IsEqual(42.0f);
        AssertFloat(controller.EngagementRange).IsEqual(90.0f);
        AssertThat(anim.Offset).IsEqual(new Vector2(0, -10));
        AssertString(anim.Animation.ToString()).IsEqual("idle_down");
    }

    [TestCase(80, 0)]
    [TestCase(-80, 0)]
    [TestCase(0, 80)]
    [TestCase(0, -80)]
    [TestCase(60, -50)]
    public async Task SpiderSpitsVenomAndHitsPlayerFromAllDirections(float offsetX, float offsetY)
    {
        ISceneRunner runner = ISceneRunner.Load("res://scenes/demo_world.tscn", autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        world.GetNodeOrNull("BrownBear")?.Free();
        world.GetNodeOrNull("Wolf")?.Free();
        var player = world.GetNode<Pawn>("Player");
        var spider = world.GetNode<Pawn>("Spider");
        spider.Position = player.Position + new Vector2(offsetX, offsetY);
        spider.EquipWeapon(spider.EquippedProfile!);

        await runner.AwaitMillis(1100);

        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
        AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(0);
    }

    [TestCase]
    public async Task SpiderChasesIntoRangeThenSpitsVenom()
    {
        ISceneRunner runner = ISceneRunner.Load("res://scenes/demo_world.tscn", autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        world.GetNodeOrNull("BrownBear")?.Free();
        world.GetNodeOrNull("Wolf")?.Free();
        var player = world.GetNode<Pawn>("Player");
        var spider = world.GetNode<Pawn>("Spider");
        spider.Position = player.Position + new Vector2(130, 0);
        spider.EquipWeapon(spider.EquippedProfile!);

        await runner.AwaitMillis(1850);

        AssertFloat(spider.Position.X).IsLess(player.Position.X + 120);
        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
    }

    [TestCase]
    public async Task SpiderIsDefeatedInTwoCrossbowShots()
    {
        ISceneRunner runner = ISceneRunner.Load("res://scenes/demo_world.tscn", autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        world.GetNodeOrNull("BrownBear")?.Free();
        world.GetNodeOrNull("Wolf")?.Free();
        var player = world.GetNode<Pawn>("Player");
        var spider = world.GetNode<Pawn>("Spider");
        var controller = (PlayerController)player.Controller!;

        spider.SetPhysicsProcess(false);
        spider.Position = player.Position + Vector2.Right * 70;
        controller.SelectSlot(2);
        player.Simulation.SetFacing(FacingDirection.Right);

        for (int shot = 0; shot < 2; shot++)
        {
            AssertBool(player.TryTriggerAttack()).IsTrue();
            await runner.AwaitMillis(850);
            AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(0);
            if (shot == 0)
            {
                AssertInt(spider.Health).IsEqual(1);
            }
        }

        AssertObject(world.GetNodeOrNull("Spider")).IsNull();
        AssertInt(world.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Enemy)).IsEqual(0);
    }
}
