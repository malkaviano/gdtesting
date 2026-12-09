using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Enemies;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class TargetSensorsSpec
{
    [TestCase(SpecScenes.BrownBear)]
    [TestCase(SpecScenes.Mage)]
    [TestCase(SpecScenes.Skeleton)]
    [TestCase(SpecScenes.Spider)]
    [TestCase(SpecScenes.Werewolf)]
    [TestCase(SpecScenes.Wolf)]
    [TestCase(SpecScenes.Zombie)]
    public async Task EnemyScenesInstanceDetectAndPursueSensors(string scenePath)
    {
        ISceneRunner runner = ISceneRunner.Load(scenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var pawn = (Pawn)runner.Scene();
        var sensors = pawn.GetNode<TargetSensors>("TargetSensors");
        AssertFloat(sensors.DetectRadius).IsEqual(TargetSensors.DefaultDetectRadius);
        AssertFloat(sensors.PursueRadius).IsEqual(TargetSensors.DefaultPursueRadius);
        AssertInt(sensors._GetConfigurationWarnings().Length).IsEqual(0);
        AssertAreas(pawn, sensors);
    }

    [TestCase]
    public void HostileBodyMaskSelectsTheOpposingBodyLayer()
    {
        AssertThat(PhysicsLayers.HostileBodyMaskFor(Faction.Enemy)).IsEqual(PhysicsLayers.AllyBody);
        AssertThat(PhysicsLayers.HostileBodyMaskFor(Faction.Ally)).IsEqual(PhysicsLayers.EnemyBody);
        AssertThat(PhysicsLayers.HostileBodyMaskFor(Faction.Neutral)).IsEqual(0u);
    }

    [TestCase]
    public void ReportsWarningsForMissingAreasAndInvertedRadii()
    {
        var sensors = new TargetSensors();
        string[] missing = sensors._GetConfigurationWarnings();
        AssertInt(missing.Length).IsEqual(2);
        AssertString(string.Join('\n', missing)).Contains(TargetSensors.DetectAreaName);
        AssertString(string.Join('\n', missing)).Contains(TargetSensors.PursueAreaName);

        var detect = new Area2D { Name = TargetSensors.DetectAreaName };
        detect.AddChild(new CollisionShape2D { Shape = new CircleShape2D() });
        var pursue = new Area2D { Name = TargetSensors.PursueAreaName };
        pursue.AddChild(new CollisionShape2D { Shape = new CircleShape2D() });
        sensors.AddChild(detect);
        sensors.AddChild(pursue);
        sensors.DetectRadius = 80f;
        sensors.PursueRadius = 40f;

        string[] inverted = sensors._GetConfigurationWarnings();
        AssertInt(inverted.Length).IsEqual(1);
        AssertString(inverted[0]).Contains("PursueRadius");

        sensors.PursueRadius = 80f;
        AssertInt(sensors._GetConfigurationWarnings().Length).IsEqual(0);
        sensors.Free();
    }

    [TestCase]
    public async Task RadiusEditsStayOnTheEditedEnemy()
    {
        Pawn first = SpecWorld.InstantiatePawn(SpecScenes.Zombie);
        Pawn second = SpecWorld.InstantiatePawn(SpecScenes.Zombie, new Vector2(0, 80));
        var (runner, _) = await SpecWorld.CreateWorldAsync(first, second);

        var firstSensors = first.GetNode<TargetSensors>("TargetSensors");
        var secondSensors = second.GetNode<TargetSensors>("TargetSensors");
        firstSensors.DetectRadius = 90f;
        await runner.AwaitIdleFrame();

        AssertFloat(firstSensors.DetectRadius).IsEqual(90f);
        AssertFloat(ShapeRadius(first, TargetSensors.DetectAreaName)).IsEqual(90f);
        AssertFloat(secondSensors.DetectRadius).IsEqual(TargetSensors.DefaultDetectRadius);
        AssertFloat(ShapeRadius(second, TargetSensors.DetectAreaName)).IsEqual(TargetSensors.DefaultDetectRadius);
        AssertFloat(ShapeRadius(first, TargetSensors.PursueAreaName)).IsEqual(TargetSensors.DefaultPursueRadius);
    }

    [TestCase]
    public async Task SelectsTheNearestHostileInsideDetect()
    {
        var (runner, world, near, zombie) = await SpecWorld.CreateDuelAsync(
            SpecScenes.Zombie,
            enemyOffset: Vector2.Zero,
            pauseEnemy: true);
        near.GlobalPosition = new Vector2(110, 0);
        Pawn far = SpecWorld.InstantiatePawn(SpecScenes.Player, new Vector2(140, 0));
        world.AddChild(far);
        await SpecSceneTree.AwaitPhysicsFramesAsync(3);

        var sensors = zombie.GetNode<TargetSensors>("TargetSensors");
        AssertObject(sensors.FindNearestDetected(zombie)).IsSame(near);
        AssertBool(sensors.IsInPursueRange(far)).IsTrue();

        sensors.DetectRadius = 50f;
        await SpecSceneTree.AwaitPhysicsFramesAsync(3);
        AssertThat(sensors.FindNearestDetected(zombie)).IsNull();
        AssertBool(sensors.IsInPursueRange(near)).IsTrue();
        AssertFloat(ShapeRadius(zombie, TargetSensors.DetectAreaName)).IsEqual(50f);

        sensors.DetectRadius = TargetSensors.DefaultDetectRadius;
        await SpecSceneTree.AwaitPhysicsFramesAsync(3);
        AssertObject(sensors.FindNearestDetected(zombie)).IsSame(near);

        near.GlobalPosition = new Vector2(220, 0);
        await SpecSceneTree.AwaitPhysicsFramesAsync(3);
        AssertObject(sensors.FindNearestDetected(zombie)).IsSame(far);
        AssertBool(sensors.IsInPursueRange(near)).IsTrue();

        far.GlobalPosition = new Vector2(400, 0);
        near.GlobalPosition = new Vector2(380, 0);
        await SpecSceneTree.AwaitPhysicsFramesAsync(3);
        AssertThat(sensors.FindNearestDetected(zombie)).IsNull();
        AssertBool(sensors.IsInPursueRange(near)).IsFalse();
        AssertBool(sensors.IsInPursueRange(far)).IsFalse();
    }

    [TestCase]
    public async Task KeepsChasingInsidePursueAreaAfterLeavingDetectArea()
    {
        var (runner, _, player, zombie) = await SpecWorld.CreateDuelAsync(
            SpecScenes.Zombie,
            enemyOffset: SpecWorld.DefaultEnemyOffset);
        var sensors = zombie.GetNode<TargetSensors>("TargetSensors");

        await runner.AwaitMillis(400);
        AssertFloat(zombie.Position.X).IsEqualApprox(SpecWorld.DefaultEnemyOffset.X, 0.5f);
        AssertThat(sensors.FindNearestDetected(zombie)).IsNull();
        AssertBool(sensors.IsInPursueRange(player)).IsTrue();

        player.GlobalPosition = zombie.GlobalPosition + Vector2.Left * 120f;
        await runner.AwaitMillis(600);
        AssertObject(sensors.FindNearestDetected(zombie)).IsSame(player);
        AssertFloat(zombie.Position.X).IsLess(SpecWorld.DefaultEnemyOffset.X - 8f);

        float chasingX = zombie.Position.X;
        player.GlobalPosition = zombie.GlobalPosition + Vector2.Left * 190f;
        await SpecSceneTree.AwaitPhysicsFramesAsync(3);
        AssertThat(sensors.FindNearestDetected(zombie)).IsNull();
        AssertBool(sensors.IsInPursueRange(player)).IsTrue();
        await runner.AwaitMillis(600);
        AssertFloat(zombie.Position.X).IsLess(chasingX - 8f);

        player.GlobalPosition = zombie.GlobalPosition + Vector2.Left * 360f;
        await SpecSceneTree.AwaitPhysicsFramesAsync(3);
        AssertThat(sensors.FindNearestDetected(zombie)).IsNull();
        AssertBool(sensors.IsInPursueRange(player)).IsFalse();
        float settledX = zombie.Position.X;
        await runner.AwaitMillis(350);
        AssertFloat(zombie.Position.X).IsEqualApprox(settledX, 0.5f);
    }

    private static void AssertAreas(Pawn pawn, TargetSensors sensors)
    {
        var detect = pawn.GetNode<Area2D>($"TargetSensors/{TargetSensors.DetectAreaName}");
        var pursue = pawn.GetNode<Area2D>($"TargetSensors/{TargetSensors.PursueAreaName}");
        AssertThat(detect.CollisionLayer).IsEqual(0u);
        AssertThat(pursue.CollisionLayer).IsEqual(0u);
        AssertThat(detect.CollisionMask).IsEqual(PhysicsLayers.HostileBodyMaskFor(pawn.Faction));
        AssertThat(pursue.CollisionMask).IsEqual(PhysicsLayers.HostileBodyMaskFor(pawn.Faction));
        AssertBool(detect.Monitorable).IsFalse();
        AssertBool(pursue.Monitorable).IsFalse();
        AssertBool(detect.Monitoring).IsTrue();
        AssertBool(pursue.Monitoring).IsTrue();
        AssertFloat(ShapeRadius(pawn, TargetSensors.DetectAreaName)).IsEqual(sensors.DetectRadius);
        AssertFloat(ShapeRadius(pawn, TargetSensors.PursueAreaName)).IsEqual(sensors.PursueRadius);
    }

    private static float ShapeRadius(Node pawn, string areaName)
    {
        Shape2D? shape = pawn.GetNode<CollisionShape2D>($"TargetSensors/{areaName}/CollisionShape2D").Shape;
        return ((CircleShape2D)shape!).Radius;
    }
}
