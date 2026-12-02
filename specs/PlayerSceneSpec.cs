using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Player;
using GdTesting.Scenes.Projectiles;
using GdTesting.Simulation;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class PlayerSceneSpec
{
    private const string PlayerScenePath = "res://scenes/player/player.tscn";

    [TestCase]
    public async Task DefaultsToGreatsword2HWithFootPivotOffset()
    {
        ISceneRunner runner = ISceneRunner.Load(PlayerScenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var player = (Player)runner.Scene();
        var anim = player.GetNode<AnimatedSprite2D>("AnimatedSprite2D");

        AssertThat(player.CurrentStance).IsEqual(WeaponStance.Greatsword2H);
        AssertBool(player.HasWeapon).IsTrue();
        AssertThat(anim.Offset).IsEqual(new Vector2(0, -14));
        AssertString(anim.Animation.ToString()).IsEqual("idle_down");
        AssertObject(player.Sword2HFrames).IsNotNull();
        AssertObject(anim.SpriteFrames).IsEqual(player.Sword2HFrames!);
    }

    [TestCase]
    public async Task HotkeysSwitchWeaponStancesAndFrames()
    {
        ISceneRunner runner = ISceneRunner.Load(PlayerScenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var player = (Player)runner.Scene();
        var anim = player.GetNode<AnimatedSprite2D>("AnimatedSprite2D");

        await runner.SimulateKeyPressed(Key.Key1).AwaitInputProcessed();
        AssertThat(player.CurrentStance).IsEqual(WeaponStance.Unarmed);
        AssertBool(player.HasWeapon).IsFalse();
        AssertObject(anim.SpriteFrames).IsEqual(player.UnarmedFrames!);

        await runner.SimulateKeyPressed(Key.Key2).AwaitInputProcessed();
        AssertThat(player.CurrentStance).IsEqual(WeaponStance.Longsword1H);
        AssertObject(anim.SpriteFrames).IsEqual(player.Sword1HFrames!);

        await runner.SimulateKeyPressed(Key.Key3).AwaitInputProcessed();
        AssertThat(player.CurrentStance).IsEqual(WeaponStance.Crossbow);
        AssertObject(anim.SpriteFrames).IsEqual(player.XbowFrames!);

        await runner.SimulateKeyPressed(Key.Key4).AwaitInputProcessed();
        AssertThat(player.CurrentStance).IsEqual(WeaponStance.Greatsword2H);
        AssertObject(anim.SpriteFrames).IsEqual(player.Sword2HFrames!);
    }

    [TestCase]
    public async Task RightClickPlaysWhirlwindAndReturnsToIdle()
    {
        ISceneRunner runner = ISceneRunner.Load(PlayerScenePath, autoFree: true);
        await runner.AwaitIdleFrame();
        var player = (Player)runner.Scene();
        var anim = player.GetNode<AnimatedSprite2D>("AnimatedSprite2D");

        await runner.SimulateMouseButtonPressed(MouseButton.Right).AwaitInputProcessed();
        AssertBool(player.IsAttacking).IsTrue();
        AssertString(anim.Animation.ToString()).IsEqual("whirlwind_down");

        await runner.AwaitMillis(1000);
        AssertBool(player.IsAttacking).IsFalse();
        AssertString(anim.Animation.ToString()).IsEqual("idle_down");

        await runner.SimulateMouseButtonPressed(MouseButton.Left).AwaitInputProcessed();
        AssertString(anim.Animation.ToString()).IsEqual("attack_down");
    }

    [TestCase]
    public async Task RightClickWithLongswordStepsForwardAndRecovers()
    {
        ISceneRunner runner = ISceneRunner.Load(PlayerScenePath, autoFree: true);
        await runner.AwaitIdleFrame();
        var player = (Player)runner.Scene();
        var anim = player.GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        await runner.SimulateKeyPressed(Key.Key2).AwaitInputProcessed();
        Vector2 start = player.Position;

        await runner.SimulateMouseButtonPressed(MouseButton.Right).AwaitInputProcessed();
        AssertString(anim.Animation.ToString()).IsEqual("thrust_down");
        await runner.AwaitMillis(500);
        AssertBool(player.Position.IsEqualApprox(start + Vector2.Down * 8)).IsTrue();
        AssertBool(player.IsAttacking).IsFalse();
        AssertString(anim.Animation.ToString()).IsEqual("idle_down");
    }

    [TestCase]
    public async Task CrossbowReleasesOneIndependentBoltOnTheFireFrame()
    {
        ISceneRunner runner = ISceneRunner.Load("res://scenes/demo_world.tscn", autoFree: true);
        await runner.AwaitIdleFrame();
        var world = runner.Scene();
        var player = world.GetNode<Player>("Player");
        player.ApplyStance(WeaponStance.Crossbow);
        player.TryTriggerAttack();
        player.ApplyStance(WeaponStance.Unarmed);
        await runner.AwaitMillis(150);
        AssertInt(world.GetChildren().OfType<CrossbowBolt>().Count()).IsEqual(0);

        player.ApplyStance(WeaponStance.Crossbow);
        player.TryTriggerAttack();
        AssertInt(world.GetChildren().OfType<CrossbowBolt>().Count()).IsEqual(0);
        await runner.AwaitMillis(200);
        var bolt = world.GetChildren().OfType<CrossbowBolt>().Single();
        AssertString(bolt.Animation.ToString()).IsEqual("bolt_down");
        Vector2 released = bolt.GlobalPosition;
        player.ApplyStance(WeaponStance.Longsword1H);
        player.Position += new Vector2(24, 0);

        await runner.AwaitMillis(1000);
        AssertFloat(bolt.GlobalPosition.X).IsEqual(released.X);
        AssertBool(bolt.GlobalPosition.Y > released.Y).IsTrue();
        await runner.AwaitMillis(2300);
        AssertInt(world.GetChildren().OfType<CrossbowBolt>().Count()).IsEqual(0);
    }

    [TestCase]
    public async Task RightClickWithCrossbowFiresOnceAfterLanding()
    {
        ISceneRunner runner = ISceneRunner.Load("res://scenes/demo_world.tscn", autoFree: true);
        await runner.AwaitIdleFrame();
        var world = runner.Scene();
        var player = world.GetNode<Player>("Player");
        player.ApplyStance(WeaponStance.Crossbow);
        var anim = player.GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        var landing = player.Position + Vector2.Up * 24;
        Vector2? positionAtRelease = null;
        world.ChildEnteredTree += child =>
        {
            if (child is CrossbowBolt)
            {
                positionAtRelease = player.Position;
            }
        };

        await runner.SimulateMouseButtonPressed(MouseButton.Right).AwaitInputProcessed();
        AssertString(anim.Animation.ToString()).IsEqual("backstep_shot_down");
        await runner.AwaitMillis(700);
        var bolt = world.GetChildren().OfType<CrossbowBolt>().Single();
        AssertBool(positionAtRelease?.IsEqualApprox(landing) == true).IsTrue();
        AssertString(bolt.Animation.ToString()).IsEqual("bolt_down");
        AssertString(anim.Animation.ToString()).IsEqual("idle_down");
    }

    [TestCase]
    public async Task SpaceTriggersAttackOnlyWhenArmed()
    {
        ISceneRunner runner = ISceneRunner.Load(PlayerScenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var player = (Player)runner.Scene();
        var anim = player.GetNode<AnimatedSprite2D>("AnimatedSprite2D");

        // Unarmed: Space must not start an attack.
        await runner.SimulateKeyPressed(Key.Key1).AwaitInputProcessed();
        await runner.SimulateKeyPressed(Key.Space).AwaitInputProcessed();

        AssertBool(player.IsAttacking).IsFalse();
        AssertString(anim.Animation.ToString()).IsEqual("idle_down");

        // Armed (Crossbow): Space triggers attack_down.
        await runner.SimulateKeyPressed(Key.Key3).AwaitInputProcessed();
        await runner.SimulateKeyPressed(Key.Space).AwaitInputProcessed();

        AssertBool(player.IsAttacking).IsTrue();
        AssertString(anim.Animation.ToString()).IsEqual("attack_down");
    }
}
