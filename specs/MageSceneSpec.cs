using GdUnit4;
using Godot;
using GdTesting.Scenes.Enemies;
using GdTesting.Scenes.Equipment;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Projectiles;
using GdTesting.Scenes.Weapons;
using GdTesting.Scenes.World;
using GdTesting.Simulation;
using GdTesting.Simulation.Weapons;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class MageSceneSpec
{
    [TestCase(80, 0, FacingDirection.Right)]
    [TestCase(-80, 0, FacingDirection.Left)]
    [TestCase(0, -60, FacingDirection.Up)]
    [TestCase(0, 60, FacingDirection.Down)]
    [TestCase(60, -40, FacingDirection.Right)]
    public async Task FireboltHitsPlayerFromStaffTip(int x, int y, FacingDirection facing)
    {
        var runner = ISceneRunner.Load("res://scenes/arenas/mage_arena.tscn", autoFree: true);
        await runner.AwaitIdleFrame();
        var mage = runner.Scene().GetNode<Pawn>("Mage");
        var player = runner.Scene().GetNode<Pawn>("Player");
        var sprite = mage.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        var caster = mage.GetNode<SpellCaster>(nameof(SpellCaster));
        WeaponDefinition staff = mage.Equipment.ActiveLoadout.Main!;
        string clip = $"cast_{facing.ToAnimationSuffix()}";
        var frames = sprite.SpriteFrames!;
        foreach (FacingDirection dir in Enum.GetValues<FacingDirection>())
        {
            string deathClip = AnimationNames.ForDirection(AnimationNames.Death, dir);
            AssertBool(frames.HasAnimation(deathClip)).IsTrue();
            AssertThat(frames.GetAnimationLoopMode(deathClip)).IsEqual(SpriteFrames.LoopMode.None);
            AssertInt(frames.GetFrameCount(deathClip)).IsEqual(5);
        }
        double windup = (frames.GetFrameDuration(clip, 0) + frames.GetFrameDuration(clip, 1)) / frames.GetAnimationSpeed(clip);
        AssertFloat((float)staff.PrimaryMoves.Single().Effects.Single().TriggerTimeSeconds).IsEqualApprox((float)windup, 0.0001f);
        AssertThat(mage.Faction).IsEqual(Faction.Enemy);
        AssertThat(mage.WeaponKind).IsEqual(WeaponKind.MageStaff);
        AssertObject(mage.Controller).IsInstanceOf<RangedChaseController>();
        AssertThat(mage.BodyCenter).IsEqual(mage.GlobalPosition + Vector2.Up * 13);
        player.GlobalPosition += mage.BodyCenter + new Vector2(x, y) - player.BodyCenter;
        Vector2 targetPosition = player.BodyCenter;

        List<(Vector2 Origin, Vector2 Aim)> releases = [];
        caster.CastReleased += (origin, direction) => releases.Add((origin, direction));
        await runner.AwaitMillis(150);
        AssertString(sprite.Animation.ToString()).IsEqual(clip);
        AssertInt(releases.Count).IsEqual(0);
        await runner.AwaitMillis(650);
        AssertInt(releases.Count).IsEqual(1);
        System.Numerics.Vector2 expectedTip = staff.CastTipOffsets!.Value.For(facing);
        AssertThat(releases[0].Origin).IsEqual(mage.ToGlobal(new Vector2(expectedTip.X, expectedTip.Y)));
        AssertBool(releases[0].Aim.IsEqualApprox((targetPosition - releases[0].Origin).Normalized())).IsTrue();
        AssertString(sprite.Animation.ToString()).IsEqual($"idle_{facing.ToAnimationSuffix()}");
        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
        AssertInt(runner.Scene().GetChildren().OfType<Projectile>().Count()).IsEqual(0);
    }

    [TestCase]
    public async Task DodgedFireboltKeepsItsAimAndExpires()
    {
        var runner = ISceneRunner.Load("res://scenes/arenas/mage_arena.tscn", autoFree: true);
        await runner.AwaitIdleFrame();
        var arena = runner.Scene();
        var mage = arena.GetNode<Pawn>("Mage");
        var player = arena.GetNode<Pawn>("Player");
        player.GlobalPosition = mage.GlobalPosition + Vector2.Right * 80;
        await runner.AwaitMillis(120);
        AssertBool(mage.IsAttacking).IsTrue();
        player.GlobalPosition += Vector2.Down * 60;
        await runner.AwaitMillis(350);
        var bolt = arena.GetChildren().OfType<Projectile>().Single();
        AssertString(bolt.SceneFilePath).IsEqual("res://scenes/projectiles/firebolt.tscn");
        await runner.AwaitMillis(1250);
        AssertBool(GodotObject.IsInstanceValid(bolt)).IsFalse();
        AssertInt(player.Health).IsEqual(player.MaxHealth);
    }

    [TestCase]
    public async Task DefeatingMageDuringWindupCancelsRelease()
    {
        var runner = ISceneRunner.Load("res://scenes/arenas/mage_arena.tscn", autoFree: true);
        await runner.AwaitIdleFrame();
        var mage = runner.Scene().GetNode<Pawn>("Mage");
        var player = runner.Scene().GetNode<Pawn>("Player");
        player.GlobalPosition = mage.GlobalPosition + Vector2.Right * 65;
        int releases = 0;
        mage.GetNode<SpellCaster>(nameof(SpellCaster)).CastReleased += (_, _) => releases++;
        await runner.AwaitMillis(100);
        AssertBool(mage.IsAttacking).IsTrue();
        GameMaster.Instance.ApplyHit(new GdTesting.Scenes.Combat.HitInfo(player, mage, mage.Health, Vector2.Zero));
        await runner.AwaitMillis(400);
        AssertBool(GodotObject.IsInstanceValid(mage)).IsFalse();
        AssertInt(releases).IsEqual(0);
        var corpse = runner.Scene().GetChildren().OfType<Corpse>().Single();
        AssertInt(corpse.ZIndex).IsEqual(Corpse.GroundZIndex);
        await runner.AwaitMillis(250);
        AssertBool(corpse.IsPlaying()).IsFalse();
        AssertInt(corpse.Frame).IsEqual(4);
    }

    [TestCase]
    public async Task MageReceivesMeleeImpactWhileCasting()
    {
        var runner = ISceneRunner.Load("res://scenes/arenas/mage_arena.tscn", autoFree: true);
        await runner.AwaitIdleFrame();
        var arena = runner.Scene();
        var mage = arena.GetNode<Pawn>("Mage");
        var player = arena.GetNode<Pawn>("Player");
        Vector2 start = mage.GlobalPosition;
        player.GlobalPosition = start + Vector2.Left * 22;
        ((HumanEquipment)player.Equipment).EquipLoadout(WeaponId.Mace);
        AssertBool(player.TryTriggerAttack()).IsTrue();
        await runner.AwaitMillis(230);
        AssertInt(mage.Health).IsEqual(mage.MaxHealth - 1);
        AssertFloat(mage.GlobalPosition.X).IsGreater(start.X);
        AssertBool(arena.GetChildren().OfType<GpuParticles2D>()
            .Any(effect => effect.SceneFilePath == "res://scenes/effects/blood_splash.tscn")).IsTrue();
    }
}
