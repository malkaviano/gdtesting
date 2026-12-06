using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Combat;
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
public sealed class BrownBearSceneSpec
{
    [TestCase]
    public async Task FlankReceivesHitsOnlyWhenBearFacesSideways()
    {
        var runner = ISceneRunner.Load(SpecScenes.BrownBear, autoFree: true);
        var bear = (Pawn)runner.Scene();
        var space = bear.GetWorld2D().DirectSpaceState;
        using var query = new PhysicsPointQueryParameters2D
        {
            CollisionMask = PhysicsLayers.EnemyHurtbox,
            CollideWithAreas = true,
            CollideWithBodies = false,
        };

        foreach (var facing in new[] { FacingDirection.Up, FacingDirection.Left, FacingDirection.Down, FacingDirection.Right })
        {
            bear.Simulation.SetFacing(facing);
            await bear.ToSignal(bear.GetTree(), SceneTree.SignalName.PhysicsFrame);
            await bear.ToSignal(bear.GetTree(), SceneTree.SignalName.PhysicsFrame);

            query.Position = bear.ToGlobal(new Vector2(0, -17));
            AssertInt(space.IntersectPoint(query).Count).IsEqual(1);
            query.Position = bear.ToGlobal(new Vector2(-22, -17));
            bool sideways = facing is FacingDirection.Left or FacingDirection.Right;
            AssertBool(space.IntersectPoint(query).Count > 0).IsEqual(sideways);

            query.Position = bear.ToGlobal(new Vector2(-27, -17));
            AssertBool(space.IntersectPoint(query).Count > 0).IsEqual(facing == FacingDirection.Left);
            query.Position = bear.ToGlobal(new Vector2(27, -17));
            AssertBool(space.IntersectPoint(query).Count > 0).IsEqual(facing == FacingDirection.Right);
        }
    }

    [TestCase]
    public async Task HorizontalBoltsAtMuzzleHeightHitAndDefeatBear()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.BrownBearArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var bear = world.GetNode<Pawn>(SceneNodeNames.BrownBear);
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var controller = (PlayerController)player.Controller!;

        AssertThat(bear.Faction).IsEqual(Faction.Enemy);
        AssertThat(bear.WeaponKind).IsEqual(WeaponKind.BearClaws);
        AssertObject(bear.Controller).IsInstanceOf<MeleeChaseController>();

        bear.SetPhysicsProcess(false);
        controller.SelectSlot(2);
        player.Simulation.SetFacing(FacingDirection.Right);

        for (int shot = 0; shot < 3; shot++)
        {
            AssertBool(player.TryTriggerAttack()).IsTrue();
            await runner.AwaitMillis(850);
            AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(0);
            if (shot < 2)
            {
                AssertInt(bear.Health).IsEqual(2 - shot);
            }
        }

        AssertObject(world.GetNodeOrNull(SceneNodeNames.BrownBear)).IsNull();
        AssertInt(world.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Enemy)).IsEqual(0);

        var corpse = world.GetChildren().OfType<Corpse>().Single();
        AssertInt(corpse.ZIndex).IsEqual(Corpse.GroundZIndex);
        AssertThat(corpse.Offset).IsEqual(new Vector2(0, -17));
        SpriteFrames frames = corpse.SpriteFrames!;
        foreach (FacingDirection facing in Enum.GetValues<FacingDirection>())
        {
            string deathClip = AnimationNames.ForDirection(AnimationNames.Death, facing);
            AssertBool(frames.HasAnimation(deathClip)).IsTrue();
            AssertThat(frames.GetAnimationLoopMode(deathClip)).IsEqual(SpriteFrames.LoopMode.None);
            AssertInt(frames.GetFrameCount(deathClip)).IsEqual(5);
        }
        await runner.AwaitMillis(700);
        AssertBool(corpse.IsPlaying()).IsFalse();
        AssertInt(corpse.Frame).IsEqual(4);
    }

    [TestCase]
    public async Task DefaultSwordHitsOnceAndBearSwipesBackWithDamageAndKnockback()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.BrownBearArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        await runner.SimulateKeyPressed(Key.Key4).AwaitInputProcessed();
        var bear = world.GetNode<Pawn>(SceneNodeNames.BrownBear);
        bear.Position = player.Position + Vector2.Right * 28;
        int initialHealth = player.Health;
        Vector2 start = player.Position;

        player.Simulation.SetFacing(FacingDirection.Right);
        AssertBool(player.TryTriggerAttack()).IsTrue();

        await runner.AwaitMillis(750);

        AssertInt(bear.Health).IsEqual(2);
        AssertInt(player.Health).IsEqual(initialHealth - 1);
        AssertBool(player.Position.X < start.X - 10).IsTrue();
    }

    [TestCase(55, 0, -1, 0)]
    [TestCase(-55, 0, 1, 0)]
    [TestCase(0, 55, 0, -1)]
    [TestCase(0, -55, 0, 1)]
    public async Task BearApproachesAndHitsPlayerFromAllFourDirections(
        float spawnOffsetX,
        float spawnOffsetY,
        float expectedPushX,
        float expectedPushY)
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.BrownBearArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        await runner.SimulateKeyPressed(Key.Key4).AwaitInputProcessed();
        var bear = world.GetNode<Pawn>(SceneNodeNames.BrownBear);
        bear.Position = player.Position + new Vector2(spawnOffsetX, spawnOffsetY);
        Vector2 start = player.Position;
        var expectedPush = new Vector2(expectedPushX, expectedPushY);

        await runner.AwaitMillis(1350);

        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
        AssertFloat((player.Position - start).Dot(expectedPush)).IsGreater(8.0f);
    }

    [TestCase(FacingDirection.Right, 36, 0)]
    [TestCase(FacingDirection.Left, -30, 0)]
    [TestCase(FacingDirection.Down, 0, 35)]
    [TestCase(FacingDirection.Up, 0, -27)]
    public async Task PlayerMeleeWeaponsHitBearFromAllFourDirectionsAtContact(
        FacingDirection facing,
        float bearOffsetX,
        float bearOffsetY)
    {
        foreach (int slot in new[] { 1, 3 })
        {
            ISceneRunner runner = ISceneRunner.Load(SpecScenes.BrownBearArena, autoFree: true);
            await runner.AwaitIdleFrame();

            var world = runner.Scene();
            var player = world.GetNode<Pawn>(SceneNodeNames.Player);
            var bear = world.GetNode<Pawn>(SceneNodeNames.BrownBear);
            var controller = (PlayerController)player.Controller!;

            bear.SetPhysicsProcess(false);
            bear.Position = player.Position + new Vector2(bearOffsetX, bearOffsetY);
            controller.SelectSlot(slot);
            player.Simulation.SetFacing(facing);

            AssertBool(player.TryTriggerAttack()).IsTrue();
            await runner.AwaitMillis(650);

            AssertInt(bear.Health).IsEqual(2);
        }
    }
}
