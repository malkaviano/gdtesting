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
public sealed class WerewolfSceneSpec
{
    [TestCase]
    public async Task DefaultsToLargerBodyFasterSpeedAndWerewolfClaws()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Werewolf, autoFree: true);
        await runner.AwaitIdleFrame();

        var werewolf = (Pawn)runner.Scene();
        var anim = werewolf.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        AssertObject(werewolf.Controller).IsInstanceOf<MeleeChaseController>();

        AssertThat(werewolf.Faction).IsEqual(Faction.Enemy);
        AssertThat(werewolf.WeaponKind).IsEqual(WeaponKind.WerewolfClaws);
        AssertInt(werewolf.MaxHealth).IsEqual(4);
        AssertInt(werewolf.Health).IsEqual(4);
        AssertFloat(werewolf.MoveSpeed).IsEqual(68.0f);
        AssertThat(werewolf.Equipment.ActiveLoadout.MainId).IsEqual(WeaponId.WerewolfClaws);
        WeaponDefinition werewolfDef = werewolf.Equipment.ActiveLoadout.Main!;
        AssertFloat(werewolf.EquippedWeapon.EngagementRange).IsEqual(werewolfDef.EngagementRange);
        AssertFloat(werewolf.EquippedWeapon.EngagementRange).IsGreater(0.0f);
        AssertFloat(werewolf.Hurtbox.GetLocalBounds(werewolf.Facing).Size.Y).IsGreater(26.0f);
        AssertThat(anim.Offset).IsEqual(new Vector2(0, -18));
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

    [TestCase(64, 0, -1, 0)]
    [TestCase(-64, 0, 1, 0)]
    [TestCase(0, 64, 0, -1)]
    [TestCase(0, -64, 0, 1)]
    public async Task WerewolfApproachesAndClawsPlayerFromAllFourDirections(
        float spawnOffsetX,
        float spawnOffsetY,
        float expectedPushX,
        float expectedPushY)
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.WerewolfArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var werewolf = world.GetNode<Pawn>(SceneNodeNames.Werewolf);
        werewolf.Position = player.Position + new Vector2(spawnOffsetX, spawnOffsetY);
        Vector2 start = player.Position;
        var expectedPush = new Vector2(expectedPushX, expectedPushY);

        await runner.AwaitMillis(950);

        AssertInt(player.Health).IsLess(player.MaxHealth);
        AssertInt(player.Health).IsGreaterEqual(player.MaxHealth - 2);
        AssertFloat((player.Position - start).Dot(expectedPush)).IsGreater(6.0f);
    }

    [TestCase]
    public async Task WerewolfIsDefeatedInFourCrossbowShots()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.WerewolfArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var werewolf = world.GetNode<Pawn>(SceneNodeNames.Werewolf);
        var controller = (PlayerController)player.Controller!;

        werewolf.SetPhysicsProcess(false);
        werewolf.Position = player.Position + Vector2.Right * 80;
        controller.SelectSlot(2);
        player.Simulation.SetFacing(FacingDirection.Right);

        for (int shot = 0; shot < 4; shot++)
        {
            AssertBool(player.TryTriggerAttack()).IsTrue();
            await runner.AwaitMillis(850);
            AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(0);
            if (shot < 3)
            {
                AssertInt(werewolf.Health).IsEqual(3 - shot);
            }
        }

        AssertObject(world.GetNodeOrNull(SceneNodeNames.Werewolf)).IsNull();
        AssertInt(world.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Enemy)).IsEqual(0);

        var corpse = world.GetChildren().OfType<Corpse>().Single();
        AssertInt(corpse.ZIndex).IsEqual(Corpse.GroundZIndex);
        AssertThat(corpse.Offset).IsEqual(new Vector2(0, -18));
        await runner.AwaitMillis(650);
        AssertBool(corpse.IsPlaying()).IsFalse();
        AssertInt(corpse.Frame).IsEqual(4);
    }
}
