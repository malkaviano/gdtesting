using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Player;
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
