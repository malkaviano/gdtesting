using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Equipment;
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
    public async Task DefaultsWirePlayerSceneAndUnarmedSlot()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();

        var player = (Pawn)runner.Scene();
        var anim = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        var gizmos = player.GetNode<GdTesting.Scenes.Debug.CombatGizmos>(nameof(GdTesting.Scenes.Debug.CombatGizmos));
        AssertObject(player.Controller).IsInstanceOf<PlayerController>();
        var controller = (PlayerController)player.Controller!;
        var equipment = (HumanEquipment)player.Equipment;
        WeaponLoadout initialLoadout = equipment.ResolveInitialLoadout();

        AssertBool(gizmos.ShowCombatGizmos).IsTrue();
        AssertBool(gizmos.ShowAllDirectionsInEditor).IsFalse();
        AssertBool(gizmos.ShowGizmosInGame).IsFalse();
        AssertInt(controller.Loadout.Count).IsEqual(9);
        AssertThat(player.Faction).IsEqual(Faction.Player);
        AssertInt(player.MaxHealth).IsGreater(0);
        AssertInt(player.Health).IsEqual(player.MaxHealth);
        AssertThat(anim.Offset).IsEqual(new Vector2(0, -14));
        AssertString(anim.Animation.ToString()).IsEqual("idle_right");
        AssertObject(player.UnarmedFrames).IsNotNull();
        AssertThat(equipment.MainWeaponId).IsEqual(initialLoadout.MainId);
        AssertThat(equipment.OffHandWeaponId).IsEqual(initialLoadout.OffId);
        AssertThat(player.WeaponKind).IsEqual(initialLoadout.Weapon.Kind);

        await runner.SimulateKeyPressed(Key.Key1).AwaitInputProcessed();
        AssertInt(controller.ActiveSlot).IsEqual(0);
        AssertThat(equipment.MainWeaponId).IsEqual(WeaponId.None);
        AssertThat(equipment.OffHandWeaponId).IsEqual(WeaponId.None);
        AssertObject(equipment.MainDefinition).IsNull();
        AssertThat(player.WeaponKind).IsEqual(WeaponKind.Unarmed);
        AssertBool(player.CanAttack).IsFalse();
        AssertObject(anim.SpriteFrames).IsEqual(player.UnarmedFrames!);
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
        AssertObject(anim.SpriteFrames).IsEqual(player.UnarmedFrames!);

        await runner.SimulateKeyPressed(Key.Key5).AwaitInputProcessed();
        AssertThat(player.WeaponKind).IsEqual(WeaponKind.Longsword);
        AssertInt(controller.ActiveSlot).IsEqual(4);
        AssertString(anim.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_1h_axe_frames.tres");

        await runner.SimulateKeyPressed(Key.Key2).AwaitInputProcessed();
        AssertThat(player.WeaponKind).IsEqual(WeaponKind.Longsword);
        AssertInt(controller.ActiveSlot).IsEqual(1);
        AssertString(anim.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_1h_longsword_frames.tres");

        await runner.SimulateKeyPressed(Key.Key3).AwaitInputProcessed();
        AssertThat(player.WeaponKind).IsEqual(WeaponKind.Crossbow);
        AssertInt(controller.ActiveSlot).IsEqual(2);
        AssertString(anim.SpriteFrames.ResourcePath).IsEqual(WeaponCatalog.Get(controller.Loadout[2]).SpriteFramesPath!);

        await runner.SimulateKeyPressed(Key.Key4).AwaitInputProcessed();
        AssertThat(player.WeaponKind).IsEqual(WeaponKind.Greatsword);
        AssertInt(controller.ActiveSlot).IsEqual(3);
        AssertString(anim.SpriteFrames.ResourcePath).IsEqual(WeaponCatalog.Get(controller.Loadout[3]).SpriteFramesPath!);

        await runner.SimulateKeyPressed(Key.Key6).AwaitInputProcessed();
        AssertThat(player.WeaponKind).IsEqual(WeaponKind.Longsword);
        AssertInt(controller.ActiveSlot).IsEqual(5);
        AssertString(anim.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_1h_longsword_dagger_frames.tres");

        await runner.SimulateKeyPressed(Key.Key7).AwaitInputProcessed();
        AssertThat(player.WeaponKind).IsEqual(WeaponKind.Longsword);
        AssertInt(controller.ActiveSlot).IsEqual(6);
        AssertString(anim.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_1h_longsword_shortsword_frames.tres");

        await runner.SimulateKeyPressed(Key.Key8).AwaitInputProcessed();
        AssertThat(player.WeaponKind).IsEqual(WeaponKind.Longsword);
        AssertInt(controller.ActiveSlot).IsEqual(7);
        AssertString(anim.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_1h_mace_frames.tres");

        await runner.SimulateKeyPressed(Key.Key9).AwaitInputProcessed();
        AssertThat(player.WeaponKind).IsEqual(WeaponKind.Greatsword);
        AssertInt(controller.ActiveSlot).IsEqual(8);
        AssertString(anim.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_2h_warhammer_frames.tres");
    }

    [TestCase(Key.Key2, WeaponId.Longsword, "longsword", Key.Key5)]
    [TestCase(Key.Key5, WeaponId.Axe, "axe", Key.Key8)]
    [TestCase(Key.Key8, WeaponId.Mace, "mace", Key.Key2)]
    public async Task WeaponHotkeyCyclesShieldsAndStartsBareOnReturn(
        Key key,
        WeaponId mainId,
        string weapon,
        Key otherWeapon)
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();
        var player = (Pawn)runner.Scene();
        var equipment = (HumanEquipment)player.Equipment;
        var sprite = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        AssertBool(((PlayerController)player.Controller!).SelectSlot(0)).IsTrue();

        foreach ((WeaponId expectedOffId, string suffix) in new[]
        {
            (WeaponId.None, ""),
            (WeaponId.OakShield, "_oak_shield"),
            (WeaponId.KiteShield, "_kite_shield"),
            (WeaponId.None, ""),
            (WeaponId.OakShield, "_oak_shield"),
        })
        {
            await runner.SimulateKeyPressed(key).AwaitInputProcessed();
            AssertThat(equipment.MainWeaponId).IsEqual(mainId);
            AssertThat(equipment.OffHandWeaponId).IsEqual(expectedOffId);
            AssertString(sprite.SpriteFrames.ResourcePath).IsEqual($"res://assets/sprites/character_1h_{weapon}{suffix}_frames.tres");
        }

        await runner.SimulateKeyPressed(otherWeapon).AwaitInputProcessed();
        await runner.SimulateKeyPressed(key).AwaitInputProcessed();
        AssertThat(equipment.MainWeaponId).IsEqual(mainId);
        AssertThat(equipment.OffHandWeaponId).IsEqual(WeaponId.None);
    }

    [TestCase]
    public async Task WarhammerSlotUsesHeavySwingAndTwoStageGroundSlam()
    {
        var (runner, _, player, target) = await SpecWorld.CreateDuelAsync(SpecScenes.Werewolf, pauseEnemy: true);
        target.Simulation.SetFacing(FacingDirection.Left);
        target.Hurtbox.SetFacing(FacingDirection.Left);
        var anim = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        await runner.SimulateKeyPressed(Key.Key9).AwaitInputProcessed();
        AssertString(anim.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_2h_warhammer_frames.tres");

        // Stage 1 test at outer shockwave range (28 px surface gap: beyond 25 px direct hammer hit, inside 37 px wave).
        Vector2 front = SurfaceTrace.FindFrontSurface(player.Hurtbox, FacingDirection.Right);
        Vector2 targetFront = SurfaceTrace.FindFrontSurface(target.Hurtbox, FacingDirection.Left);
        target.GlobalPosition += front + Vector2.Right * 28 - targetFront;
        int initialHealth = target.Health;
        Vector2 playerStart = player.Position;
        Vector2 targetBeforeWave = target.GlobalPosition;

        await runner.SimulateMouseButtonPressed(MouseButton.Right).AwaitInputProcessed();
        AssertString(anim.Animation.ToString()).IsEqual("ground_slam_right");
        await runner.AwaitMillis(900);
        AssertInt(target.Health).IsEqual(initialHealth - 1);
        AssertBool(target.GlobalPosition.IsEqualApprox(targetBeforeWave + Vector2.Right * 10)).IsTrue();
        AssertBool(player.Position.IsEqualApprox(playerStart + Vector2.Right * 5)).IsTrue();
        AssertString(anim.Animation.ToString()).IsEqual("idle_right");

        // Stage 2 test at close range (12 px gap): direct strike deals 2 dmg + 12 px knockback without double-hitting.
        front = SurfaceTrace.FindFrontSurface(player.Hurtbox, FacingDirection.Right);
        targetFront = SurfaceTrace.FindFrontSurface(target.Hurtbox, FacingDirection.Left);
        target.GlobalPosition += front + Vector2.Right * 12 - targetFront;
        Vector2 playerBeforeDirect = player.Position;
        Vector2 targetBeforeDirect = target.GlobalPosition;

        await runner.SimulateMouseButtonPressed(MouseButton.Right).AwaitInputProcessed();
        AssertString(anim.Animation.ToString()).IsEqual("ground_slam_right");
        await runner.AwaitMillis(900);
        AssertInt(target.Health).IsEqual(initialHealth - 3);
        AssertBool(target.GlobalPosition.IsEqualApprox(targetBeforeDirect + Vector2.Right * 12)).IsTrue();
        AssertBool(player.Position.IsEqualApprox(playerBeforeDirect + Vector2.Right * 5)).IsTrue();
        AssertBool(player.IsAttacking).IsFalse();
        AssertString(anim.Animation.ToString()).IsEqual("idle_right");
    }

    [TestCase]
    public async Task MaceSlotUsesSwingAndOverheadSlamMoveset()
    {
        var (runner, _, player, target) = await SpecWorld.CreateDuelAsync(SpecScenes.Werewolf, pauseEnemy: true);
        target.Simulation.SetFacing(FacingDirection.Left);
        target.Hurtbox.SetFacing(FacingDirection.Left);
        var anim = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        AssertBool(((PlayerController)player.Controller!).SelectSlot(0)).IsTrue();
        await runner.SimulateKeyPressed(Key.Key8).AwaitInputProcessed();
        AssertString(anim.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_1h_mace_frames.tres");

        // Primary swing deals 1 damage + 6 px knockback.
        Vector2 front = SurfaceTrace.FindFrontSurface(player.Hurtbox, FacingDirection.Right);
        Vector2 targetFront = SurfaceTrace.FindFrontSurface(target.Hurtbox, FacingDirection.Left);
        target.GlobalPosition += front + Vector2.Right * 14 - targetFront;
        int initialHealth = target.Health;
        Vector2 targetBeforePrimary = target.GlobalPosition;

        await runner.SimulateMouseButtonPressed(MouseButton.Left).AwaitInputProcessed();
        AssertString(anim.Animation.ToString()).IsEqual("attack_right");
        await runner.AwaitMillis(550);
        AssertInt(target.Health).IsEqual(initialHealth - 1);
        AssertBool(target.GlobalPosition.IsEqualApprox(targetBeforePrimary + Vector2.Right * 6)).IsTrue();
        AssertString(anim.Animation.ToString()).IsEqual("idle_right");

        // Secondary overhead slam steps 5 px forward and deals 2 damage + 12 px knockback.
        front = SurfaceTrace.FindFrontSurface(player.Hurtbox, FacingDirection.Right);
        targetFront = SurfaceTrace.FindFrontSurface(target.Hurtbox, FacingDirection.Left);
        target.GlobalPosition += front + Vector2.Right * 12 - targetFront;
        Vector2 playerStart = player.Position;
        Vector2 targetBeforeSlam = target.GlobalPosition;

        await runner.SimulateMouseButtonPressed(MouseButton.Right).AwaitInputProcessed();
        AssertString(anim.Animation.ToString()).IsEqual("overhead_slam_right");
        await runner.AwaitMillis(650);
        AssertInt(target.Health).IsEqual(initialHealth - 3);
        AssertBool(target.GlobalPosition.IsEqualApprox(targetBeforeSlam + Vector2.Right * 12)).IsTrue();
        AssertBool(player.Position.IsEqualApprox(playerStart + Vector2.Right * 5)).IsTrue();
        AssertBool(player.IsAttacking).IsFalse();
        AssertString(anim.Animation.ToString()).IsEqual("idle_right");
    }

    [TestCase]
    public async Task LongswordAndShortswordSlotUsesSlashAndExtendedRangePairedCut()
    {
        var (runner, _, player, target) = await SpecWorld.CreateDuelAsync(SpecScenes.Werewolf, pauseEnemy: true);
        target.Simulation.SetFacing(FacingDirection.Left);
        target.Hurtbox.SetFacing(FacingDirection.Left);
        var sprite = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        await runner.SimulateKeyPressed(Key.Key7).AwaitInputProcessed();
        AssertString(sprite.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_1h_longsword_shortsword_frames.tres");

        // Primary slash reaches at 14 px front surface gap.
        Vector2 front = SurfaceTrace.FindFrontSurface(player.Hurtbox, FacingDirection.Right);
        Vector2 targetFront = SurfaceTrace.FindFrontSurface(target.Hurtbox, FacingDirection.Left);
        target.GlobalPosition += front + Vector2.Right * 14 - targetFront;
        int initialHealth = target.Health;

        await runner.SimulateMouseButtonPressed(MouseButton.Left).AwaitInputProcessed();
        AssertString(sprite.Animation.ToString()).IsEqual("attack_right");
        await runner.AwaitMillis(550);
        AssertInt(target.Health).IsEqual(initialHealth - 1);

        // Extended shortsword paired_cut hits at 18 px surface gap (beyond old 7 px dagger paired cut).
        front = SurfaceTrace.FindFrontSurface(player.Hurtbox, FacingDirection.Right);
        targetFront = SurfaceTrace.FindFrontSurface(target.Hurtbox, FacingDirection.Left);
        target.GlobalPosition += front + Vector2.Right * 18 - targetFront;

        Vector2 start = player.Position;
        await runner.SimulateMouseButtonPressed(MouseButton.Right).AwaitInputProcessed();
        AssertString(sprite.Animation.ToString()).IsEqual("paired_cut_right");
        await runner.AwaitMillis(500);
        AssertInt(target.Health).IsEqual(initialHealth - 3);
        AssertBool(player.Position.IsEqualApprox(start + Vector2.Right * 5)).IsTrue();
        AssertString(sprite.Animation.ToString()).IsEqual("idle_right");
    }

    [TestCase]
    public async Task LongswordAndDaggerSecondarySwipesThenThrowsDagger()
    {
        var (runner, world, player, target) = await SpecWorld.CreateDuelAsync(SpecScenes.Werewolf, pauseEnemy: true);
        var sprite = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        await runner.SimulateKeyPressed(Key.Key6).AwaitInputProcessed();
        AssertString(sprite.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_1h_longsword_dagger_frames.tres");

        // Close range: sword swipe hits first (1 dmg + 6 px knockback), then thrown dagger hits (1 dmg), total 2 damage.
        Vector2 front = SurfaceTrace.FindFrontSurface(player.Hurtbox, FacingDirection.Right);
        Vector2 targetFront = SurfaceTrace.FindFrontSurface(target.Hurtbox, FacingDirection.Left);
        target.GlobalPosition += front + Vector2.Right * 8 - targetFront;
        int startHealth = target.Health;
        Vector2 startPos = player.Position;

        await runner.SimulateMouseButtonPressed(MouseButton.Right).AwaitInputProcessed();
        AssertString(sprite.Animation.ToString()).IsEqual("swipe_throw_right");
        await runner.AwaitMillis(650);

        AssertInt(target.Health).IsEqual(startHealth - 2);
        AssertBool(player.Position.IsEqualApprox(startPos + Vector2.Right * 4)).IsTrue();
        AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(0);
        AssertString(sprite.Animation.ToString()).IsEqual("idle_right");
    }

    [TestCase(80, 0, FacingDirection.Right, "dagger_right")]
    [TestCase(-80, 0, FacingDirection.Left, "dagger_left")]
    [TestCase(0, 80, FacingDirection.Down, "dagger_down")]
    [TestCase(0, -80, FacingDirection.Up, "dagger_up")]
    public async Task LongswordAndDaggerThrownDaggerHitsAtMidRangeInAllDirections(
        float offsetX,
        float offsetY,
        FacingDirection facing,
        string expectedProjectileAnimation)
    {
        var (runner, world, player, target) = await SpecWorld.CreateDuelAsync(SpecScenes.Skeleton, pauseEnemy: true);
        target.GlobalPosition += player.BodyCenter - target.BodyCenter + new Vector2(offsetX, offsetY);
        await runner.SimulateKeyPressed(Key.Key6).AwaitInputProcessed();
        player.Simulation.SetFacing(facing);
        int startHealth = target.Health;

        await runner.SimulateMouseButtonPressed(MouseButton.Right).AwaitInputProcessed();
        await runner.AwaitMillis(260);
        var dagger = world.GetChildren().OfType<Projectile>().Single();
        AssertString(dagger.Animation.ToString()).IsEqual(expectedProjectileAnimation);

        await runner.AwaitMillis(650);
        AssertInt(target.Health).IsEqual(startHealth - 1);
        AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(0);
    }

    [TestCase]
    public async Task RightClickPlaysWhirlwindAndReturnsToIdle()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();

        var player = (Pawn)runner.Scene();
        var anim = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        await runner.SimulateKeyPressed(Key.Key4).AwaitInputProcessed();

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
        AssertBool(((PlayerController)player.Controller!).SelectSlot(0)).IsTrue();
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
        var (runner, world, player) = await SpecWorld.CreatePlayerWorldAsync();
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
        var (runner, world, player) = await SpecWorld.CreatePlayerWorldAsync();
        var controller = (PlayerController)player.Controller!;

        AssertBool(controller.SelectSlot(2)).IsTrue();
        AssertBool(player.TryTriggerAttack()).IsTrue();
        AssertBool(controller.SelectSlot(0)).IsFalse();
        AssertInt(controller.ActiveSlot).IsEqual(2);
        AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(0);
        await runner.AwaitMillis(150);

        var bolt = world.GetChildren().OfType<Projectile>().Single();
        AssertString(bolt.Animation.ToString()).IsEqual("bolt_right");
        Vector2 released = bolt.GlobalPosition;

        AssertBool(controller.SelectSlot(1)).IsFalse();
        await runner.AwaitMillis(260);
        AssertBool(player.IsOnCooldown).IsTrue();
        AssertBool(controller.SelectSlot(1)).IsFalse();

        await runner.AwaitMillis(400);
        AssertBool(player.IsOnCooldown).IsFalse();
        AssertBool(controller.SelectSlot(1)).IsTrue();
        player.Position += new Vector2(0, 24);

        await runner.AwaitMillis(600);
        AssertFloat(bolt.GlobalPosition.Y).IsEqual(released.Y);
        AssertBool(bolt.GlobalPosition.X > released.X).IsTrue();
        Vector2 beforeShooterRemoval = bolt.GlobalPosition;
        player.QueueFree();
        await runner.AwaitMillis(150);
        AssertBool(GodotObject.IsInstanceValid(player)).IsFalse();
        AssertFloat(bolt.GlobalPosition.X).IsGreater(beforeShooterRemoval.X);
        await runner.AwaitMillis(1900);
        AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(0);
    }

    [TestCase]
    public async Task WeaponAndVariantSwitchingIsBlockedDuringAttackAndCooldown()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();

        var player = (Pawn)runner.Scene();
        var controller = (PlayerController)player.Controller!;
        var equipment = (HumanEquipment)player.Equipment;

        AssertBool(controller.SelectSlot(0)).IsTrue();
        await runner.SimulateKeyPressed(Key.Key2).AwaitInputProcessed();
        AssertInt(controller.ActiveSlot).IsEqual(1);
        AssertThat(equipment.MainWeaponId).IsEqual(WeaponId.Longsword);
        AssertThat(equipment.OffHandWeaponId).IsEqual(WeaponId.None);

        await runner.SimulateMouseButtonPressed(MouseButton.Left).AwaitInputProcessed();

        // Active swing (~0.367 s): unequip, weapon swap, and shield cycle are all rejected.
        await runner.AwaitMillis(100);
        AssertBool(player.IsAttacking).IsTrue();
        await runner.SimulateKeyPressed(Key.Key1).AwaitInputProcessed();
        await runner.SimulateKeyPressed(Key.Key3).AwaitInputProcessed();
        await runner.SimulateKeyPressed(Key.Key2).AwaitInputProcessed();
        AssertInt(controller.ActiveSlot).IsEqual(1);
        AssertThat(equipment.MainWeaponId).IsEqual(WeaponId.Longsword);
        AssertThat(equipment.OffHandWeaponId).IsEqual(WeaponId.None);

        // Recovery cooldown (0.367..0.517 s): swapping stays blocked and cooldown keeps ticking.
        for (int i = 0; i < 30 && player.IsAttacking; i++)
        {
            await runner.AwaitMillis(16);
        }

        AssertBool(player.IsAttacking).IsFalse();
        AssertBool(player.IsOnCooldown).IsTrue();
        double cooldownBefore = player.AttackCooldownRemainingSeconds;
        AssertBool(controller.SelectSlot(0)).IsFalse();
        AssertBool(controller.SelectSlot(2)).IsFalse();
        await runner.SimulateKeyPressed(Key.Key2).AwaitInputProcessed();
        AssertInt(controller.ActiveSlot).IsEqual(1);
        AssertThat(equipment.MainWeaponId).IsEqual(WeaponId.Longsword);
        AssertThat(equipment.OffHandWeaponId).IsEqual(WeaponId.None);
        AssertBool(player.IsOnCooldown).IsTrue();
        AssertBool(player.AttackCooldownRemainingSeconds <= cooldownBefore).IsTrue();

        // After recovery completes, shield cycling and unequip work again.
        await runner.AwaitMillis(200);
        AssertBool(player.IsOnCooldown).IsFalse();
        await runner.SimulateKeyPressed(Key.Key2).AwaitInputProcessed();
        AssertThat(equipment.MainWeaponId).IsEqual(WeaponId.Longsword);
        AssertThat(equipment.OffHandWeaponId).IsEqual(WeaponId.OakShield);
        await runner.SimulateKeyPressed(Key.Key1).AwaitInputProcessed();
        AssertInt(controller.ActiveSlot).IsEqual(0);
        AssertThat(player.WeaponKind).IsEqual(WeaponKind.Unarmed);
    }

    [TestCase]
    public async Task RightClickWithCrossbowFiresOnceAfterLanding()
    {
        var (runner, world, player) = await SpecWorld.CreatePlayerWorldAsync();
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

    [TestCase]
    public async Task PlayerCameraIsCurrentFollowsMovementAndSnapsOnSceneEntry()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Hub, autoFree: true);
        await runner.AwaitIdleFrame();

        Node hub = runner.Scene();
        var player = hub.GetNode<Pawn>(SceneNodeNames.Player);
        var camera = player.GetNode<Camera2D>(nameof(Camera2D));

        AssertBool(camera.Enabled).IsTrue();
        AssertBool(camera.IsCurrent()).IsTrue();
        AssertThat(camera.Position).IsEqual(new Vector2(0, -14));
        AssertBool(camera.PositionSmoothingEnabled).IsTrue();

        Vector2 startCenter = camera.GetScreenCenterPosition();
        AssertFloat(startCenter.DistanceTo(player.GlobalPosition + new Vector2(0, -14))).IsLessEqual(0.5f);

        runner.SimulateKeyPress(Key.Right);
        await runner.AwaitMillis(250);
        runner.SimulateKeyRelease(Key.Right);
        await runner.AwaitIdleFrame();

        AssertThat(camera.GlobalPosition).IsEqual(player.GlobalPosition + new Vector2(0, -14));
        AssertFloat(camera.GetScreenCenterPosition().X).IsGreater(startCenter.X + 4.0f);
    }

    [TestCase]
    public async Task PlayerCameraStartsZoomedOut2xAndScrollWheelClampsBetweenMinAndMax()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Hub, autoFree: true);
        await runner.AwaitIdleFrame();

        Node hub = runner.Scene();
        var camera = hub.GetNode<Pawn>(SceneNodeNames.Player).GetNode<PlayerCamera>(nameof(Camera2D));

        AssertFloat(camera.MinZoom).IsEqualApprox(0.5f, 0.001f);
        AssertFloat(camera.MaxZoom).IsEqualApprox(1.0f, 0.001f);
        AssertFloat(camera.TargetZoom).IsEqualApprox(0.5f, 0.001f);
        AssertBool(camera.Zoom.IsEqualApprox(new Vector2(0.5f, 0.5f))).IsTrue();

        // WheelDown at MinZoom stays clamped at 0.5f.
        await runner.SimulateMouseButtonPressed(MouseButton.WheelDown).AwaitInputProcessed();
        AssertFloat(camera.TargetZoom).IsEqualApprox(0.5f, 0.001f);

        // Single WheelUp steps toward MaxZoom and smoothly approaches 0.6f.
        await runner.SimulateMouseButtonPressed(MouseButton.WheelUp).AwaitInputProcessed();
        AssertFloat(camera.TargetZoom).IsEqualApprox(0.6f, 0.001f);
        await runner.AwaitMillis(350);
        AssertFloat(camera.Zoom.X).IsEqualApprox(0.6f, 0.05f);

        // Repeated WheelUp clamps at MaxZoom (1.0f).
        for (int i = 0; i < 10; i++)
        {
            await runner.SimulateMouseButtonPressed(MouseButton.WheelUp).AwaitInputProcessed();
        }

        AssertFloat(camera.TargetZoom).IsEqualApprox(1.0f, 0.001f);
        await runner.AwaitMillis(450);
        AssertFloat(camera.Zoom.X).IsEqualApprox(1.0f, 0.02f);
        AssertFloat(camera.Zoom.Y).IsEqualApprox(1.0f, 0.02f);

        // Repeated WheelDown clamps back at MinZoom (0.5f).
        for (int i = 0; i < 10; i++)
        {
            await runner.SimulateMouseButtonPressed(MouseButton.WheelDown).AwaitInputProcessed();
        }

        AssertFloat(camera.TargetZoom).IsEqualApprox(0.5f, 0.001f);
        await runner.AwaitMillis(450);
        AssertFloat(camera.Zoom.X).IsEqualApprox(0.5f, 0.02f);
    }
}
