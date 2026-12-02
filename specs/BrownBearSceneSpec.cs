using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Enemies;
using GdTesting.Scenes.Player;
using GdTesting.Scenes.Projectiles;
using GdTesting.Simulation;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class BrownBearSceneSpec
{
    [TestCase]
    public async Task HorizontalBoltsAtMuzzleHeightHitAndDefeatBear()
    {
        var runner = ISceneRunner.Load("res://scenes/demo_world.tscn", autoFree: true);
        await runner.AwaitIdleFrame();
        var world = runner.Scene();
        var bear = world.GetNode<BrownBear>("BrownBear");
        var player = world.GetNode<Player>("Player");
        bear.SetPhysicsProcess(false);
        player.ApplyStance(WeaponStance.Crossbow);
        player.Simulation.StepMovement(System.Numerics.Vector2.UnitX);

        for (int shot = 0; shot < 3; shot++)
        {
            AssertBool(player.TryTriggerAttack()).IsTrue();
            await runner.AwaitMillis(850);
            AssertInt(world.GetChildren().OfType<CrossbowBolt>().Count()).IsEqual(0);
            if (shot < 2)
            {
                AssertInt(bear.Health).IsEqual(2 - shot);
            }
        }
        AssertInt(world.GetChildren().OfType<BrownBear>().Count()).IsEqual(0);
    }

    [TestCase]
    public async Task DefaultSwordHitsOnceAndBearSwipesBack()
    {
        var runner = ISceneRunner.Load("res://scenes/demo_world.tscn", autoFree: true);
        await runner.AwaitIdleFrame();
        var world = runner.Scene();
        var player = world.GetNode<Player>("Player");
        var bear = world.GetNode<BrownBear>("BrownBear");
        bear.Position = player.Position + Vector2.Right * 28;
        var start = player.Position;
        player.Simulation.StepMovement(System.Numerics.Vector2.UnitX);
        player.TryTriggerAttack();
        await runner.AwaitMillis(750);
        AssertInt(bear.Health).IsEqual(2);
        AssertBool(player.Position.X < start.X - 10).IsTrue();
    }
}
