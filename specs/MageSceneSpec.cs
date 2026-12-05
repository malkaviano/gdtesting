using GdUnit4;
using Godot;
using GdTesting.Scenes.Enemies;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Weapons;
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
    public async Task ReleasesOneCastFromStaffTowardPlayer(int x, int y, FacingDirection facing)
    {
        var runner = ISceneRunner.Load("res://scenes/arenas/mage_arena.tscn", autoFree: true);
        await runner.AwaitIdleFrame();
        var mage = runner.Scene().GetNode<Pawn>("Mage");
        var player = runner.Scene().GetNode<Pawn>("Player");
        var sprite = mage.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        var caster = mage.GetNode<SpellCaster>(nameof(SpellCaster));
        var staff = (StaffWeaponProfile)mage.EquippedProfile!;
        string clip = $"cast_{facing.ToAnimationSuffix()}";
        var frames = sprite.SpriteFrames;
        double windup = (frames.GetFrameDuration(clip, 0) + frames.GetFrameDuration(clip, 1)) / frames.GetAnimationSpeed(clip);
        AssertFloat((float)staff.PrimaryMoves.Single().Effects.Single().TriggerTimeSeconds).IsEqualApprox((float)windup, 0.0001f);
        AssertThat(mage.Faction).IsEqual(Faction.Enemy);
        AssertThat(mage.WeaponKind).IsEqual(WeaponKind.MageStaff);
        AssertObject(mage.Controller).IsInstanceOf<RangedChaseController>();
        AssertThat(mage.BodyCenter).IsEqual(mage.GlobalPosition + Vector2.Up * 13);
        player.GlobalPosition += mage.BodyCenter + new Vector2(x, y) - player.BodyCenter;

        List<(Vector2 Origin, Vector2 Aim)> releases = [];
        caster.CastReleased += (origin, direction) => releases.Add((origin, direction));
        await runner.AwaitMillis(150);
        AssertString(sprite.Animation.ToString()).IsEqual(clip);
        AssertInt(releases.Count).IsEqual(0);
        await runner.AwaitMillis(650);
        AssertInt(releases.Count).IsEqual(1);
        AssertThat(releases[0].Origin).IsEqual(mage.ToGlobal(staff.TipOffsets[facing]));
        AssertBool(releases[0].Aim.IsEqualApprox(new Vector2(x, y).Normalized())).IsTrue();
        AssertString(sprite.Animation.ToString()).IsEqual($"idle_{facing.ToAnimationSuffix()}");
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
        mage.ReceiveHit(new GdTesting.Scenes.Combat.HitInfo(mage.Health, Vector2.Zero, player));
        await runner.AwaitMillis(400);
        AssertBool(GodotObject.IsInstanceValid(mage)).IsFalse();
        AssertInt(releases).IsEqual(0);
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
        player.EquipWeapon(GD.Load<WeaponProfile>("res://assets/weapons/mace_1h.tres"));
        AssertBool(player.TryTriggerAttack()).IsTrue();
        await runner.AwaitMillis(230);
        AssertInt(mage.Health).IsEqual(mage.MaxHealth - 1);
        AssertFloat(mage.GlobalPosition.X).IsGreater(start.X);
        AssertBool(arena.GetChildren().OfType<GpuParticles2D>()
            .Any(effect => effect.SceneFilePath == "res://scenes/effects/blood_splash.tscn")).IsTrue();
    }
}
