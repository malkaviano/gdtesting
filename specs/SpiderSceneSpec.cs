using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Enemies;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Player;
using GdTesting.Scenes.Projectiles;
using GdTesting.Scenes.Weapons;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class SpiderSceneSpec
{
    [TestCase]
    public async Task DefaultsToTopDownBodyAndSpiderVenomWeapon()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Spider, autoFree: true);
        await runner.AwaitIdleFrame();

        var spider = (Pawn)runner.Scene();
        var anim = spider.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        AssertObject(spider.Controller).IsInstanceOf<RangedChaseController>();

        AssertThat(spider.Faction).IsEqual(Faction.Enemy);
        AssertThat(spider.WeaponKind).IsEqual(WeaponKind.SpiderVenom);
        AssertInt(spider.MaxHealth).IsEqual(2);
        AssertInt(spider.Health).IsEqual(2);
        AssertFloat(spider.MoveSpeed).IsEqual(42.0f);
        AssertThat(spider.Equipment.ActiveLoadout.MainId).IsEqual(WeaponId.SpiderVenom);
        WeaponDefinition spiderDef = spider.Equipment.ActiveLoadout.Main!;
        AssertFloat(spider.EquippedWeapon.EngagementRange).IsEqual(spiderDef.EngagementRange);
        AssertFloat(spider.EquippedWeapon.EngagementRange).IsGreater(50.0f);
        AssertThat(anim.Offset).IsEqual(new Vector2(0, -10));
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

    [TestCase(80, 0)]
    [TestCase(-80, 0)]
    [TestCase(0, 80)]
    [TestCase(0, -80)]
    [TestCase(60, -50)]
    public async Task SpiderSpitsVenomAndHitsPlayerFromAllDirections(float offsetX, float offsetY)
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.SpiderArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var spider = world.GetNode<Pawn>(SceneNodeNames.Spider);
        spider.Position = player.Position + new Vector2(offsetX, offsetY);
        spider.Equipment.Equip(WeaponId.SpiderVenom);

        await runner.AwaitMillis(1100);

        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
        AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(0);
    }

    [TestCase]
    public async Task VenomSpritePointsAlongItsWorldSpaceFlight()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.SpiderArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var arena = (Node2D)runner.Scene();
        arena.Rotation = 0.3f;
        var spider = arena.GetNode<Pawn>(SceneNodeNames.Spider);
        WeaponDefinition weapon = spider.Equipment.ActiveLoadout.Main!;
        var aim = new System.Numerics.Vector2(-3, -4);
        ProjectileLauncher.Fire(weapon.ProjectileEmitter!, spider, spider.BodyCenter, FacingDirection.Up, aim, new ProjectileSpec(135, 2), 0);

        var projectile = arena.GetChildren().OfType<Projectile>().Single();
        AssertString(projectile.Animation.ToString()).IsEqual("venom_up");
        Vector2 tipDirection = projectile.GlobalTransform.BasisXform(Vector2.Up);
        AssertBool(tipDirection.Normalized().IsEqualApprox(new Vector2(-0.6f, -0.8f))).IsTrue();
    }

    [TestCase]
    public async Task SpiderChasesIntoRangeThenSpitsVenom()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.SpiderArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var spider = world.GetNode<Pawn>(SceneNodeNames.Spider);
        spider.Position = player.Position + new Vector2(130, 0);
        spider.Equipment.Equip(WeaponId.SpiderVenom);

        await runner.AwaitMillis(1850);

        AssertFloat(spider.Position.X).IsLess(player.Position.X + 120);
        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
    }

    [TestCase]
    public async Task SpiderIsDefeatedInTwoCrossbowShots()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.SpiderArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var spider = world.GetNode<Pawn>(SceneNodeNames.Spider);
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

        AssertObject(world.GetNodeOrNull(SceneNodeNames.Spider)).IsNull();
        AssertInt(world.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Enemy)).IsEqual(0);

        var corpse = world.GetChildren().OfType<Corpse>().Single();
        AssertInt(corpse.ZIndex).IsEqual(Corpse.GroundZIndex);
        AssertThat(corpse.Offset).IsEqual(new Vector2(0, -10));
        await runner.AwaitMillis(650);
        AssertBool(corpse.IsPlaying()).IsFalse();
        AssertInt(corpse.Frame).IsEqual(4);
    }
}
