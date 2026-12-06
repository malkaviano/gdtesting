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
public sealed class WolfSceneSpec
{
    [TestCase]
    public async Task DefaultsToSmallerBodyAndWolfBiteWeapon()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Wolf, autoFree: true);
        await runner.AwaitIdleFrame();

        var wolf = (Pawn)runner.Scene();
        var anim = wolf.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        AssertObject(wolf.Controller).IsInstanceOf<MeleeChaseController>();

        AssertThat(wolf.Faction).IsEqual(Faction.Enemy);
        AssertThat(wolf.WeaponKind).IsEqual(WeaponKind.WolfBite);
        AssertInt(wolf.MaxHealth).IsEqual(2);
        AssertInt(wolf.Health).IsEqual(2);
        AssertFloat(wolf.MoveSpeed).IsEqual(52.0f);
        AssertThat(wolf.Equipment.ActiveLoadout.MainId).IsEqual(WeaponId.WolfBite);
        WeaponDefinition wolfDef = wolf.Equipment.ActiveLoadout.Main!;
        AssertFloat(wolf.EquippedWeapon.EngagementRange).IsEqual(wolfDef.EngagementRange);
        AssertFloat(wolf.EquippedWeapon.EngagementRange).IsGreater(0.0f);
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

    [TestCase]
    public async Task WolfBiteJumpsForwardByConfiguredDistanceAndRecovers()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Wolf, autoFree: true);
        await runner.AwaitIdleFrame();

        var wolf = (Pawn)runner.Scene();
        var anim = wolf.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        Vector2 start = wolf.Position;
        WeaponDefinition definition = wolf.Equipment.ActiveLoadout.Main!;
        float pounceDistance = definition.PrimaryMoves.Single().Motion.Distance;
        AssertFloat(pounceDistance).IsGreater(0.0f);

        AssertBool(wolf.TryTriggerAttack()).IsTrue();
        AssertString(anim.Animation.ToString()).IsEqual("attack_right");

        await runner.AwaitMillis(900);

        Vector2 travel = wolf.Position - start;
        AssertFloat(travel.X).IsEqualApprox(pounceDistance, 0.001f);
        AssertFloat(travel.Y).IsEqualApprox(0.0f, 0.001f);
        AssertBool(wolf.IsAttacking).IsFalse();
        AssertString(anim.Animation.ToString()).IsEqual("idle_right");
    }

    [TestCase(60, 0, -1, 0)]
    [TestCase(-60, 0, 1, 0)]
    [TestCase(0, 60, 0, -1)]
    [TestCase(0, -60, 0, 1)]
    public async Task WolfApproachesPouncesAndBitesPlayerFromAllFourDirections(
        float spawnOffsetX,
        float spawnOffsetY,
        float expectedPushX,
        float expectedPushY)
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.WolfArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var wolf = world.GetNode<Pawn>(SceneNodeNames.Wolf);
        wolf.Position = player.Position + new Vector2(spawnOffsetX, spawnOffsetY);
        Vector2 start = player.Position;
        var expectedPush = new Vector2(expectedPushX, expectedPushY);

        await runner.AwaitMillis(1100);

        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
        AssertFloat((player.Position - start).Dot(expectedPush)).IsGreater(4.0f);
    }

    [TestCase]
    public async Task WolfIsDefeatedInTwoHits()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.WolfArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var wolf = world.GetNode<Pawn>(SceneNodeNames.Wolf);
        var controller = (PlayerController)player.Controller!;

        wolf.SetPhysicsProcess(false);
        wolf.Position = player.Position + Vector2.Left * 60;
        controller.SelectSlot(2);
        player.Simulation.SetFacing(FacingDirection.Left);

        for (int shot = 0; shot < 2; shot++)
        {
            AssertBool(player.TryTriggerAttack()).IsTrue();
            await runner.AwaitMillis(850);
            AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(0);
            if (shot == 0)
            {
                AssertInt(wolf.Health).IsEqual(1);
            }
        }

        AssertObject(world.GetNodeOrNull(SceneNodeNames.Wolf)).IsNull();
        AssertInt(world.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Enemy)).IsEqual(0);

        var corpse = world.GetChildren().OfType<Corpse>().Single();
        AssertInt(corpse.ZIndex).IsEqual(Corpse.GroundZIndex);
        AssertThat(corpse.Offset).IsEqual(new Vector2(0, -13));
        await runner.AwaitMillis(650);
        AssertBool(corpse.IsPlaying()).IsFalse();
        AssertInt(corpse.Frame).IsEqual(4);
    }
}
