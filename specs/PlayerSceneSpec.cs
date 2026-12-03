using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Player;
using GdTesting.Scenes.Projectiles;
using GdTesting.Scenes.Weapons;
using GdTesting.Simulation;
using GdTesting.Simulation.Weapons;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class PlayerSceneSpec
{
    [TestCase]
    public async Task DefaultsToGreatsword2HWithFootPivotOffset()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();

        var player = (Pawn)runner.Scene();
        var anim = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        var gizmos = player.GetNode<GdTesting.Scenes.Debug.CombatGizmos>(nameof(GdTesting.Scenes.Debug.CombatGizmos));
        AssertObject(player.Controller).IsInstanceOf<PlayerController>();
        var controller = (PlayerController)player.Controller!;

        AssertBool(gizmos.ShowCombatGizmos).IsTrue();
        AssertBool(gizmos.ShowAllDirectionsInEditor).IsTrue();
        AssertBool(gizmos.ShowGizmosInGame).IsFalse();
        AssertInt(controller.ActiveSlot).IsEqual(controller.InitialSlot);
        AssertObject(player.EquippedProfile).IsEqual(controller.Loadout[controller.InitialSlot]);

        AssertInt(controller.Loadout.Length).IsEqual(6);
        AssertThat(player.Faction).IsEqual(Faction.Player);
        AssertThat(player.WeaponKind).IsEqual(WeaponKind.Greatsword2H);
        AssertBool(player.CanAttack).IsTrue();
        AssertInt(player.MaxHealth).IsEqual(5);
        AssertInt(player.Health).IsEqual(5);
        AssertThat(anim.Offset).IsEqual(new Vector2(0, -14));
        AssertString(anim.Animation.ToString()).IsEqual("idle_right");
        AssertObject(controller.Loadout[3].Frames).IsNotNull();
        AssertObject(anim.SpriteFrames).IsEqual(controller.Loadout[3].Frames!);
    }

    [TestCase]
    public async Task HotkeysSwitchWeaponLoadoutAndFrames()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();

        var player = (Pawn)runner.Scene();
        var controller = (PlayerController)player.Controller!;
        var anim = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));

        await runner.SimulateKeyPressed(Key.Key1).AwaitInputProcessed();
        AssertThat(player.WeaponKind).IsEqual(WeaponKind.Unarmed);
        AssertBool(player.CanAttack).IsFalse();
        AssertInt(controller.ActiveSlot).IsEqual(0);
        AssertObject(anim.SpriteFrames).IsEqual(controller.Loadout[0].Frames!);

        await runner.SimulateKeyPressed(Key.Key5).AwaitInputProcessed();
        AssertThat(player.WeaponKind).IsEqual(WeaponKind.Longsword1H);
        AssertInt(controller.ActiveSlot).IsEqual(4);
        AssertString(anim.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_1h_longsword_oak_shield_frames.tres");

        await runner.SimulateKeyPressed(Key.Key2).AwaitInputProcessed();
        AssertThat(player.WeaponKind).IsEqual(WeaponKind.Longsword1H);
        AssertInt(controller.ActiveSlot).IsEqual(1);
        AssertString(anim.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_1h_longsword_frames.tres");

        await runner.SimulateKeyPressed(Key.Key3).AwaitInputProcessed();
        AssertThat(player.WeaponKind).IsEqual(WeaponKind.Crossbow);
        AssertInt(controller.ActiveSlot).IsEqual(2);
        AssertObject(anim.SpriteFrames).IsEqual(controller.Loadout[2].Frames!);

        await runner.SimulateKeyPressed(Key.Key4).AwaitInputProcessed();
        AssertThat(player.WeaponKind).IsEqual(WeaponKind.Greatsword2H);
        AssertInt(controller.ActiveSlot).IsEqual(3);
        AssertObject(anim.SpriteFrames).IsEqual(controller.Loadout[3].Frames!);
    }

    [TestCase]
    public async Task DualWieldSlotUsesSwordSlashAndHigherDamagePairedCut()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.WerewolfArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var player = runner.Scene().GetNode<Pawn>(SceneNodeNames.Player);
        var target = runner.Scene().GetNode<Pawn>(SceneNodeNames.Werewolf);
        target.SetPhysicsProcess(false);
        var sprite = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        await runner.SimulateKeyPressed(Key.Key6).AwaitInputProcessed();
        AssertString(sprite.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_1h_longsword_dagger_frames.tres");

        Vector2 front = SurfaceTrace.FindFrontSurface(player.Hurtbox, FacingDirection.Right);
        Vector2 targetFront = SurfaceTrace.FindFrontSurface(target.Hurtbox, FacingDirection.Left);
        target.GlobalPosition += front + Vector2.Right * 7 - targetFront;
        int initialHealth = target.Health;

        await runner.SimulateMouseButtonPressed(MouseButton.Left).AwaitInputProcessed();
        AssertString(sprite.Animation.ToString()).IsEqual("attack_right");
        await runner.AwaitMillis(600);

        AssertInt(target.Health).IsEqual(initialHealth - 1);
        Vector2 start = player.Position;
        await runner.SimulateMouseButtonPressed(MouseButton.Right).AwaitInputProcessed();
        AssertString(sprite.Animation.ToString()).IsEqual("paired_cut_right");
        await runner.AwaitMillis(450);
        AssertInt(target.Health).IsEqual(initialHealth - 3);
        AssertBool(player.Position.IsEqualApprox(start + Vector2.Right * 4)).IsTrue();
        AssertString(sprite.Animation.ToString()).IsEqual("idle_right");
    }

    [TestCase]
    public async Task RightClickPlaysWhirlwindAndReturnsToIdle()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();

        var player = (Pawn)runner.Scene();
        var anim = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));

        await runner.SimulateMouseButtonPressed(MouseButton.Right).AwaitInputProcessed();
        AssertBool(player.IsAttacking).IsTrue();
        AssertString(anim.Animation.ToString()).IsEqual("whirlwind_right");

        await runner.AwaitMillis(500);
        AssertBool(player.IsAttacking).IsFalse();
        AssertBool(player.IsOnCooldown).IsTrue();
        AssertString(anim.Animation.ToString()).IsEqual("idle_right");

        await runner.AwaitMillis(250);
        AssertBool(player.IsOnCooldown).IsFalse();

        await runner.SimulateMouseButtonPressed(MouseButton.Left).AwaitInputProcessed();
        AssertString(anim.Animation.ToString()).IsEqual("attack_right");
    }

    [TestCase]
    public async Task RightClickWithLongswordStepsForwardAndRecovers()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();

        var player = (Pawn)runner.Scene();
        var anim = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        await runner.SimulateKeyPressed(Key.Key2).AwaitInputProcessed();
        Vector2 start = player.Position;

        await runner.SimulateMouseButtonPressed(MouseButton.Right).AwaitInputProcessed();
        AssertString(anim.Animation.ToString()).IsEqual("thrust_right");
        await runner.AwaitMillis(450);
        AssertBool(player.Position.IsEqualApprox(start + Vector2.Right * 8)).IsTrue();
        AssertBool(player.IsAttacking).IsFalse();
        AssertString(anim.Animation.ToString()).IsEqual("idle_right");
    }

    [TestCase]
    public async Task PawnAnnouncesShotsWhileWeaponEffectsIsDetached()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Hub, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        ((PlayerController)player.Controller!).SelectSlot(2);
        int notifications = 0;
        player.EffectTriggered += _ => notifications++;

        var effects = player.GetNode<WeaponEffects>(nameof(WeaponEffects));
        player.RemoveChild(effects);
        try
        {
            AssertBool(player.TryTriggerAttack()).IsTrue();
            await runner.AwaitMillis(850);
            AssertInt(notifications).IsEqual(1);
            AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(0);
        }
        finally
        {
            player.AddChild(effects);
        }

        AssertBool(player.TryTriggerAttack()).IsTrue();
        await runner.AwaitMillis(200);
        AssertInt(notifications).IsEqual(2);
        AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(1);
    }

    [TestCase]
    public async Task CrossbowReleasesOneIndependentBoltOnTheFireTime()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Hub, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var controller = (PlayerController)player.Controller!;

        controller.SelectSlot(2);
        player.TryTriggerAttack();
        controller.SelectSlot(0);
        await runner.AwaitMillis(150);
        AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(0);

        controller.SelectSlot(2);
        player.TryTriggerAttack();
        AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(0);
        await runner.AwaitMillis(200);

        var bolt = world.GetChildren().OfType<Projectile>().Single();
        AssertString(bolt.Animation.ToString()).IsEqual("bolt_right");
        Vector2 released = bolt.GlobalPosition;

        controller.SelectSlot(1);
        player.Position += new Vector2(0, 24);

        await runner.AwaitMillis(1000);
        AssertFloat(bolt.GlobalPosition.Y).IsEqual(released.Y);
        AssertBool(bolt.GlobalPosition.X > released.X).IsTrue();
        Vector2 beforeShooterRemoval = bolt.GlobalPosition;
        player.QueueFree();
        await runner.AwaitMillis(100);
        AssertBool(GodotObject.IsInstanceValid(player)).IsFalse();
        AssertFloat(bolt.GlobalPosition.X).IsGreater(beforeShooterRemoval.X);
        await runner.AwaitMillis(2200);
        AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(0);
    }

    [TestCase]
    public async Task RightClickWithCrossbowFiresOnceAfterLanding()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Hub, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var controller = (PlayerController)player.Controller!;
        controller.SelectSlot(2);
        var anim = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        Vector2 landing = player.Position + Vector2.Left * 24;
        Vector2? positionAtRelease = null;
        world.ChildEnteredTree += child =>
        {
            if (child is Projectile)
            {
                positionAtRelease = player.Position;
            }
        };

        await runner.SimulateMouseButtonPressed(MouseButton.Right).AwaitInputProcessed();
        AssertString(anim.Animation.ToString()).IsEqual("backstep_shot_right");
        await runner.AwaitMillis(650);

        var bolt = world.GetChildren().OfType<Projectile>().Single();
        AssertBool(positionAtRelease?.IsEqualApprox(landing) == true).IsTrue();
        AssertString(bolt.Animation.ToString()).IsEqual("bolt_right");
        AssertString(anim.Animation.ToString()).IsEqual("idle_right");
    }

    [TestCase]
    public async Task SpaceTriggersAttackOnlyWhenArmed()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();

        var player = (Pawn)runner.Scene();
        var anim = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));

        // Unarmed: Space must not start an attack.
        await runner.SimulateKeyPressed(Key.Key1).AwaitInputProcessed();
        await runner.SimulateKeyPressed(Key.Space).AwaitInputProcessed();

        AssertBool(player.IsAttacking).IsFalse();
        AssertString(anim.Animation.ToString()).IsEqual("idle_right");

        // Armed (Crossbow): Space triggers attack_right.
        await runner.SimulateKeyPressed(Key.Key3).AwaitInputProcessed();
        await runner.SimulateKeyPressed(Key.Space).AwaitInputProcessed();

        AssertBool(player.IsAttacking).IsTrue();
        AssertString(anim.Animation.ToString()).IsEqual("attack_right");
    }
}
