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
    private const string WerewolfScenePath = "res://scenes/enemies/werewolf.tscn";
    private const string ArenaScenePath = "res://scenes/arenas/werewolf_arena.tscn";

    [TestCase]
    public async Task DefaultsToLargerBodyFasterSpeedAndWerewolfClaws()
    {
        ISceneRunner runner = ISceneRunner.Load(WerewolfScenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var werewolf = (Pawn)runner.Scene();
        var anim = werewolf.GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        AssertObject(werewolf.Controller).IsInstanceOf<ChaseAndStrikeController>();

        AssertThat(werewolf.Faction).IsEqual(Faction.Enemy);
        AssertThat(werewolf.WeaponKind).IsEqual(WeaponKind.WerewolfClaws);
        AssertInt(werewolf.MaxHealth).IsEqual(4);
        AssertInt(werewolf.Health).IsEqual(4);
        AssertFloat(werewolf.MoveSpeed).IsEqual(68.0f);
        AssertFloat(werewolf.EquippedWeapon.EngagementRange).IsEqual(werewolf.EquippedProfile!.EngagementRange);
        AssertFloat(werewolf.EquippedWeapon.EngagementRange).IsGreater(0.0f);
        AssertFloat(MeasureBodyHeight(werewolf)).IsGreater(26.0f);
        AssertThat(anim.Offset).IsEqual(new Vector2(0, -18));
        AssertString(anim.Animation.ToString()).IsEqual("idle_left");
    }

    private static float MeasureBodyHeight(Pawn pawn)
    {
        if (pawn.GetNodeOrNull<CollisionPolygon2D>("CollisionPolygon2D") is { Polygon.Length: > 0 } polygon)
        {
            float minY = polygon.Polygon.Min(vertex => (polygon.Transform * vertex).Y);
            float maxY = polygon.Polygon.Max(vertex => (polygon.Transform * vertex).Y);
            return maxY - minY;
        }

        return ((CapsuleShape2D)pawn.GetNode<CollisionShape2D>("CollisionShape2D").Shape).Height;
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
        ISceneRunner runner = ISceneRunner.Load(ArenaScenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>("Player");
        var werewolf = world.GetNode<Pawn>("Werewolf");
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
        ISceneRunner runner = ISceneRunner.Load(ArenaScenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>("Player");
        var werewolf = world.GetNode<Pawn>("Werewolf");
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

        AssertObject(world.GetNodeOrNull("Werewolf")).IsNull();
        AssertInt(world.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Enemy)).IsEqual(0);
    }
}
