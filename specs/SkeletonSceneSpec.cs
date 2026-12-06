using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Enemies;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Player;
using GdTesting.Scenes.Projectiles;
using GdTesting.Scenes.World;
using GdTesting.Simulation;
using GdTesting.Simulation.Weapons;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class SkeletonSceneSpec
{
    [TestCase]
    public async Task DefaultsToNormalWalkSpeedAndSkeletonAxeWeapon()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Skeleton, autoFree: true);
        await runner.AwaitIdleFrame();

        var skeleton = (Pawn)runner.Scene();
        var anim = skeleton.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        AssertObject(skeleton.Controller).IsInstanceOf<MeleeChaseController>();

        AssertThat(skeleton.Faction).IsEqual(Faction.Enemy);
        AssertThat(skeleton.WeaponKind).IsEqual(WeaponKind.SkeletonAxe);
        AssertInt(skeleton.MaxHealth).IsEqual(2);
        AssertInt(skeleton.Health).IsEqual(2);
        AssertFloat(skeleton.MoveSpeed).IsEqual(48.0f);
        AssertThat(skeleton.Equipment.ActiveLoadout.MainId).IsEqual(WeaponId.SkeletonAxe);
        WeaponDefinition skeletonDef = skeleton.Equipment.ActiveLoadout.Main!;
        AssertFloat(skeleton.EquippedWeapon.EngagementRange).IsEqual(skeletonDef.EngagementRange);
        AssertFloat(skeleton.EquippedWeapon.EngagementRange).IsGreater(0.0f);
        AssertThat(anim.Offset).IsEqual(new Vector2(0, -14));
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

    [TestCase(48, 0, -1, 0)]
    [TestCase(-48, 0, 1, 0)]
    [TestCase(0, 48, 0, -1)]
    [TestCase(0, -48, 0, 1)]
    public async Task SkeletonApproachesAndChopsPlayerFromAllFourDirections(
        float spawnOffsetX,
        float spawnOffsetY,
        float expectedPushX,
        float expectedPushY)
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.SkeletonArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var skeleton = world.GetNode<Pawn>(SceneNodeNames.Skeleton);
        skeleton.Position = player.Position + new Vector2(spawnOffsetX, spawnOffsetY);
        Vector2 start = player.Position;
        var expectedPush = new Vector2(expectedPushX, expectedPushY);

        await runner.AwaitMillis(900);

        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
        AssertFloat((player.Position - start).Dot(expectedPush)).IsGreater(4.0f);
    }

    [TestCase(23, 22)]
    [TestCase(22, 23)]
    public async Task FirstAxeChopHitsStationaryPlayerOnDiagonal(float offsetX, float offsetY)
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.SkeletonArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var skeleton = world.GetNode<Pawn>(SceneNodeNames.Skeleton);
        // Offset the collider centers so each case favors a different cardinal swing.
        skeleton.GlobalPosition += player.BodyCenter - skeleton.BodyCenter + new Vector2(offsetX, offsetY);

        var tree = world.GetTree();
        int maxTicks = 2 * Engine.PhysicsTicksPerSecond;
        for (int tick = 0; tick < maxTicks && !skeleton.IsOnCooldown; tick++)
        {
            await world.ToSignal(tree, SceneTree.SignalName.PhysicsFrame);
        }

        AssertBool(skeleton.IsOnCooldown).IsTrue();
        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
    }

    [TestCase]
    public async Task SkeletonIsDefeatedInTwoCrossbowShots()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.SkeletonArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var skeleton = world.GetNode<Pawn>(SceneNodeNames.Skeleton);
        var controller = (PlayerController)player.Controller!;

        skeleton.SetPhysicsProcess(false);
        skeleton.Simulation.SetFacing(FacingDirection.Right);
        skeleton.Position = player.Position + Vector2.Right * 44;
        controller.SelectSlot(2);
        player.Simulation.SetFacing(FacingDirection.Right);

        for (int shot = 0; shot < 2; shot++)
        {
            AssertBool(player.TryTriggerAttack()).IsTrue();
            await runner.AwaitMillis(850);
            AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(0);
            if (shot == 0)
            {
                AssertInt(skeleton.Health).IsEqual(1);
            }
        }

        AssertObject(world.GetNodeOrNull(SceneNodeNames.Skeleton)).IsNull();
        AssertInt(world.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Enemy)).IsEqual(0);

        var corpse = world.GetChildren().OfType<Corpse>().Single();
        AssertInt(corpse.ZIndex).IsEqual(Corpse.GroundZIndex);
        AssertThat(corpse.Offset).IsEqual(new Vector2(0, -14));
        AssertString(corpse.Animation.ToString()).IsEqual("death_right");

        // Wait for the 0.52 s collapse animation to settle on the permanent bone pile frame and ensure it does not block movement.
        await runner.AwaitMillis(650);
        AssertBool(GodotObject.IsInstanceValid(corpse)).IsTrue();
        AssertBool(corpse.IsPlaying()).IsFalse();
        AssertInt(corpse.Frame).IsEqual(4);

        Vector2 walkStart = corpse.GlobalPosition + Vector2.Left * 8;
        player.GlobalPosition = walkStart;
        AssertObject(player.MoveAndCollide(Vector2.Right * 16)).IsNull();
    }

    [TestCase]
    public async Task CorpseResolvesDirectionalFallbackAndSkipsWhenAbsent()
    {
        var directional = new SpriteFrames();
        directional.AddAnimation("death_left");
        directional.AddAnimation(AnimationNames.Death);
        AssertString(Corpse.ResolveDeathAnimation(directional, FacingDirection.Left)!).IsEqual("death_left");
        AssertString(Corpse.ResolveDeathAnimation(directional, FacingDirection.Up)!).IsEqual(AnimationNames.Death);

        var genericOnly = new SpriteFrames();
        genericOnly.AddAnimation(AnimationNames.Death);
        AssertString(Corpse.ResolveDeathAnimation(genericOnly, FacingDirection.Right)!).IsEqual(AnimationNames.Death);

        var noDeath = new SpriteFrames();
        AssertObject(Corpse.ResolveDeathAnimation(noDeath, FacingDirection.Down)).IsNull();

        ISceneRunner wolfRunner = ISceneRunner.Load(SpecScenes.WolfArena, autoFree: true);
        await wolfRunner.AwaitIdleFrame();
        var world = wolfRunner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var wolf = world.GetNode<Pawn>(SceneNodeNames.Wolf);
        wolf.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D)).SpriteFrames = noDeath;
        GameMaster.Instance.ApplyHit(new GdTesting.Scenes.Combat.HitInfo(player, wolf, wolf.Health, Vector2.Zero));
        await wolfRunner.AwaitIdleFrame();

        AssertInt(world.GetChildren().OfType<Corpse>().Count()).IsEqual(0);
    }
}
