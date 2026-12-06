using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Enemies;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Player;
using GdTesting.Scenes.Projectiles;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class ZombieSceneSpec
{
    [TestCase]
    public async Task DefaultsToSlowShambleAndZombieBiteWeapon()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Zombie, autoFree: true);
        await runner.AwaitIdleFrame();

        var zombie = (Pawn)runner.Scene();
        var anim = zombie.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        AssertObject(zombie.Controller).IsInstanceOf<MeleeChaseController>();

        AssertThat(zombie.Faction).IsEqual(Faction.Enemy);
        AssertThat(zombie.WeaponKind).IsEqual(WeaponKind.ZombieBite);
        AssertInt(zombie.MaxHealth).IsEqual(3);
        AssertInt(zombie.Health).IsEqual(3);
        AssertFloat(zombie.MoveSpeed).IsEqual(24.0f);
        AssertThat(zombie.Equipment.ActiveLoadout.MainId).IsEqual(WeaponId.ZombieBite);
        WeaponDefinition zombieDef = zombie.Equipment.ActiveLoadout.Main!;
        AssertFloat(zombie.EquippedWeapon.EngagementRange).IsEqual(zombieDef.EngagementRange);
        AssertFloat(zombie.EquippedWeapon.EngagementRange).IsGreater(0.0f);
        var bite = (GrabMeleeEffect)zombie.EquippedWeapon.PrimaryAttack!.Effect!;
        AssertFloat(bite.Radius).IsGreater(0.0f);
        AssertFloat((float)bite.HoldDurationSeconds).IsEqualApprox(2.0f, 0.0001f);
        AssertBool(bite.AbortOnMiss).IsTrue();
        AssertThat(anim.Offset).IsEqual(new Vector2(0, -13));
        AssertString(anim.Animation.ToString()).IsEqual("idle_right");

        SpriteFrames frames = anim.SpriteFrames!;
        foreach (FacingDirection facing in Enum.GetValues<FacingDirection>())
        {
            string deathClip = AnimationNames.ForDirection(AnimationNames.Death, facing);
            AssertBool(frames.HasAnimation(deathClip)).IsTrue();
            AssertThat(frames.GetAnimationLoopMode(deathClip)).IsEqual(SpriteFrames.LoopMode.None);
            AssertInt(frames.GetFrameCount(deathClip)).IsEqual(5);
        }
    }

    [TestCase(36, 0)]
    [TestCase(-36, 0)]
    [TestCase(0, 36)]
    [TestCase(0, -36)]
    public async Task ZombieApproachesBitesAndHoldsPlayerFromAllFourDirections(float spawnOffsetX, float spawnOffsetY)
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.ZombieArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var zombie = world.GetNode<Pawn>(SceneNodeNames.Zombie);
        zombie.Position = player.Position + new Vector2(spawnOffsetX, spawnOffsetY);

        await runner.AwaitMillis(1400);

        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
        AssertBool(player.IsHeld).IsTrue();
    }

    [TestCase]
    public async Task DefeatingGrabbingZombieReleasesPlayerHoldEarly()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.ZombieArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var zombie = world.GetNode<Pawn>(SceneNodeNames.Zombie);
        var controller = (PlayerController)player.Controller!;
        controller.SelectSlot(1);
        zombie.Position = player.Position + Vector2.Right * 17;

        await runner.AwaitMillis(100);
        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
        AssertBool(player.IsHeld).IsTrue();

        for (int swing = 0; swing < 2; swing++)
        {
            player.Simulation.SetFacing(FacingDirection.Right);
            AssertBool(player.TryTriggerAttack()).IsTrue();
            await runner.AwaitMillis(560);
        }

        AssertBool(player.IsHeld).IsTrue();
        player.Simulation.SetFacing(FacingDirection.Right);
        AssertBool(player.TryTriggerAttack()).IsTrue();
        await runner.AwaitMillis(220);

        await runner.AwaitIdleFrame();
        AssertObject(world.GetNodeOrNull(SceneNodeNames.Zombie)).IsNull();
        AssertBool(player.IsHeld).IsFalse();
    }

    [TestCase]
    public async Task ZombieReleasesPlayerAfterBiteAndRespectsCooldown()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.ZombieArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var zombie = world.GetNode<Pawn>(SceneNodeNames.Zombie);
        zombie.Position = player.Position + Vector2.Right * 17;

        await runner.AwaitMillis(100);
        AssertBool(player.IsHeld).IsTrue();
        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
        AssertBool(zombie.IsAttacking).IsTrue();

        // After the 2.00 s bite concludes, hold ends cleanly and Zombie enters its 1.50 s cooldown.
        await runner.AwaitMillis(2000);
        AssertBool(zombie.IsAttacking).IsFalse();
        AssertBool(zombie.IsOnCooldown).IsTrue();
        AssertBool(player.IsHeld).IsFalse();
        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);

        // Player can walk away freely during the Zombie's cooldown without taking a second bite.
        Vector2 escapeStart = player.Position;
        runner.SimulateKeyPress(Key.A);
        await runner.AwaitMillis(350);
        runner.SimulateKeyRelease(Key.A);

        AssertFloat(player.Position.X).IsLess(escapeStart.X - 15.0f);
        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
    }

    [TestCase]
    public async Task ZombieAbortsBiteIntoCooldownWhenGrabMisses()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.ZombieArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var zombie = world.GetNode<Pawn>(SceneNodeNames.Zombie);
        zombie.Position = Vector2.Right * 150;

        AssertBool(zombie.TryTriggerAttack()).IsTrue();
        var tree = zombie.GetTree();
        for (int tick = 0; tick < 3 && zombie.IsAttacking; tick++)
        {
            await zombie.ToSignal(tree, SceneTree.SignalName.PhysicsFrame);
        }

        AssertBool(zombie.IsAttacking).IsFalse();
        AssertBool(zombie.IsOnCooldown).IsTrue();
        var sprite = zombie.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        AssertString(sprite.Animation.ToString()).IsEqual(zombie.Simulation.CurrentIdleAnimation);
    }

    [TestCase]
    public async Task ZombieIsDefeatedInThreeCrossbowShots()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.ZombieArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var zombie = world.GetNode<Pawn>(SceneNodeNames.Zombie);
        var controller = (PlayerController)player.Controller!;

        zombie.SetPhysicsProcess(false);
        zombie.Position = player.Position + Vector2.Right * 70;
        controller.SelectSlot(2);
        player.Simulation.SetFacing(FacingDirection.Right);

        for (int shot = 0; shot < 3; shot++)
        {
            AssertBool(player.TryTriggerAttack()).IsTrue();
            await runner.AwaitMillis(850);
            AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(0);
            if (shot < 2)
            {
                AssertInt(zombie.Health).IsEqual(2 - shot);
            }
        }

        AssertObject(world.GetNodeOrNull(SceneNodeNames.Zombie)).IsNull();
        AssertInt(world.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Enemy)).IsEqual(0);

        var corpse = world.GetChildren().OfType<Corpse>().Single();
        AssertInt(corpse.ZIndex).IsEqual(Corpse.GroundZIndex);
        AssertThat(corpse.Offset).IsEqual(new Vector2(0, -13));
        await runner.AwaitMillis(650);
        AssertBool(corpse.IsPlaying()).IsFalse();
        AssertInt(corpse.Frame).IsEqual(4);
    }
}
