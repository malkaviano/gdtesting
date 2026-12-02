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
public sealed class BrownBearSceneSpec
{
    [TestCase]
    public async Task HorizontalBoltsAtMuzzleHeightHitAndDefeatBear()
    {
        ISceneRunner runner = ISceneRunner.Load("res://scenes/demo_world.tscn", autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var bear = world.GetNode<Pawn>("BrownBear");
        var player = world.GetNode<Pawn>("Player");
        var controller = (PlayerController)player.Controller!;

        AssertThat(bear.Faction).IsEqual(Faction.Enemy);
        AssertThat(bear.WeaponKind).IsEqual(WeaponKind.BearClaws);
        AssertObject(bear.Controller).IsInstanceOf<ChaseAndStrikeController>();

        bear.SetPhysicsProcess(false);
        controller.SelectSlot(2);
        player.Simulation.SetFacing(FacingDirection.Right);

        for (int shot = 0; shot < 3; shot++)
        {
            AssertBool(player.TryTriggerAttack()).IsTrue();
            await runner.AwaitMillis(850);
            AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(0);
            if (shot < 2)
            {
                AssertInt(bear.Health).IsEqual(2 - shot);
            }
        }

        AssertInt(world.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Enemy)).IsEqual(0);
    }

    [TestCase]
    public async Task DefaultSwordHitsOnceAndBearSwipesBackWithDamageAndKnockback()
    {
        ISceneRunner runner = ISceneRunner.Load("res://scenes/demo_world.tscn", autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>("Player");
        var bear = world.GetNode<Pawn>("BrownBear");
        bear.Position = player.Position + Vector2.Right * 28;
        Vector2 start = player.Position;

        player.Simulation.SetFacing(FacingDirection.Right);
        AssertBool(player.TryTriggerAttack()).IsTrue();

        await runner.AwaitMillis(750);

        AssertInt(bear.Health).IsEqual(2);
        AssertInt(player.Health).IsEqual(4);
        AssertBool(player.Position.X < start.X - 10).IsTrue();
    }
}
