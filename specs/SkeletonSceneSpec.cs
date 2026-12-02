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
public sealed class SkeletonSceneSpec
{
    private const string SkeletonScenePath = "res://scenes/enemies/skeleton.tscn";
    private const string ArenaScenePath = "res://scenes/arenas/skeleton_arena.tscn";

    [TestCase]
    public async Task DefaultsToNormalWalkSpeedAndSkeletonAxeWeapon()
    {
        ISceneRunner runner = ISceneRunner.Load(SkeletonScenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var skeleton = (Pawn)runner.Scene();
        var anim = skeleton.GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        AssertObject(skeleton.Controller).IsInstanceOf<ChaseAndStrikeController>();

        AssertThat(skeleton.Faction).IsEqual(Faction.Enemy);
        AssertThat(skeleton.WeaponKind).IsEqual(WeaponKind.SkeletonAxe);
        AssertInt(skeleton.MaxHealth).IsEqual(2);
        AssertInt(skeleton.Health).IsEqual(2);
        AssertFloat(skeleton.MoveSpeed).IsEqual(48.0f);
        AssertFloat(skeleton.EquippedWeapon.EngagementRange).IsEqual(skeleton.EquippedProfile!.EngagementRange);
        AssertFloat(skeleton.EquippedWeapon.EngagementRange).IsGreater(0.0f);
        AssertThat(anim.Offset).IsEqual(new Vector2(0, -14));
        AssertString(anim.Animation.ToString()).IsEqual("idle_left");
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
        ISceneRunner runner = ISceneRunner.Load(ArenaScenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>("Player");
        var skeleton = world.GetNode<Pawn>("Skeleton");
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
        ISceneRunner runner = ISceneRunner.Load(ArenaScenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>("Player");
        var skeleton = world.GetNode<Pawn>("Skeleton");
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
        ISceneRunner runner = ISceneRunner.Load(ArenaScenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>("Player");
        var skeleton = world.GetNode<Pawn>("Skeleton");
        var controller = (PlayerController)player.Controller!;

        skeleton.SetPhysicsProcess(false);
        skeleton.Position = player.Position + Vector2.Right * 70;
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

        AssertObject(world.GetNodeOrNull("Skeleton")).IsNull();
        AssertInt(world.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Enemy)).IsEqual(0);
    }
}
