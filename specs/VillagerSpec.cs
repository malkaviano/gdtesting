using GdUnit4;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Villagers;
using GdTesting.Simulation;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class VillagerSpec
{
    [TestCase("farmer")]
    [TestCase("smith")]
    [TestCase("hooded_clerk")]
    [TestCase("child")]
    public async Task NeutralVillagerHasDirectionalLoopsAndReturnsHome(string role)
    {
        var pawn = SpecWorld.InstantiatePawn($"res://scenes/villagers/{role}.tscn", new Vector2(80, 50));
        var controller = pawn.GetNode<VillagerController>("Controller");
        controller.RoutineIntervalSeconds = 0;
        controller.PauseSeconds = 0.5;
        await SpecWorld.CreateWorldAsync(() => pawn.SetPhysicsProcess(false), pawn);
        AssertThat(pawn.Faction).IsEqual(Faction.Neutral);
        AssertThat(pawn.CollisionLayer).IsEqual(PhysicsLayers.NeutralBody);
        AssertThat(pawn.GetNode<Area2D>("HurtboxArea").CollisionLayer).IsEqual(0u);

        var sprite = pawn.GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        AssertString(sprite.Animation.ToString()).IsEqual("idle_down");
        AssertString(sprite.SpriteFrames.ResourcePath).IsEqual($"res://assets/sprites/{role}_frames.tres");
        foreach (FacingDirection facing in Enum.GetValues<FacingDirection>())
        {
            foreach (string clip in new[] { "idle", "walk" })
            {
                string name = $"{clip}_{facing.ToAnimationSuffix()}";
                AssertThat(sprite.SpriteFrames.GetAnimationLoopMode(name)).IsEqual(SpriteFrames.LoopMode.Linear);
                AssertInt(sprite.SpriteFrames.GetFrameCount(name)).IsGreater(1);
            }
        }

        AssertBool(controller.WalkOffset.IsZeroApprox()).IsFalse();
        AssertThat(controller.ReadIntent(pawn, controller.PauseSeconds).MoveDirection)
            .IsEqual(System.Numerics.Vector2.Zero);
        var outbound = controller.ReadIntent(pawn, 1.0 / 60);
        AssertThat(new Vector2(outbound.MoveDirection.X, outbound.MoveDirection.Y))
            .IsEqual(controller.WalkOffset.Normalized());

        pawn.Position += controller.WalkOffset;
        AssertThat(controller.ReadIntent(pawn, 1.0 / 60).MoveDirection).IsEqual(System.Numerics.Vector2.Zero);
        controller.ReadIntent(pawn, controller.PauseSeconds);
        AssertThat(controller.ReadIntent(pawn, 1.0 / 60).MoveDirection).IsEqual(-outbound.MoveDirection);
    }

    [TestCase]
    public async Task FarmerTurnsBackWhenThePlayerBlocksTheRoute()
    {
        var player = SpecWorld.InstantiatePawn(SpecScenes.Player, new Vector2(18, 0));
        var farmer = SpecWorld.InstantiatePawn("res://scenes/villagers/farmer.tscn");
        var controller = farmer.GetNode<VillagerController>("Controller");
        controller.PauseSeconds = 0.1;
        controller.RoutineIntervalSeconds = 0;
        await SpecWorld.CreateWorldAsync(player, farmer);
        AssertBool(player.TestMove(player.GlobalTransform, Vector2.Left * 18)).IsTrue();

        var sprite = farmer.GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        for (int i = 0; i < 60 && sprite.Animation != "walk_left"; i++)
        {
            await SpecSceneTree.AwaitPhysicsFramesAsync(1);
        }

        AssertString(sprite.Animation.ToString()).IsEqual("walk_left");
        AssertFloat(farmer.Position.X).IsGreater(0);
        AssertFloat(farmer.Position.X).IsLess(player.Position.X);
    }

    [TestCase]
    public async Task ChildHasSmallerFootprintAndBodyThanAnAdult()
    {
        var adult = SpecWorld.InstantiatePawn("res://scenes/villagers/farmer.tscn");
        var child = SpecWorld.InstantiatePawn("res://scenes/villagers/child.tscn", new Vector2(50, 0));
        await SpecWorld.CreateWorldAsync(adult, child);
        var feet = child.GetNode<CollisionShape2D>("GeometryCollider").Shape.GetRect();
        var adultFeet = adult.GetNode<CollisionShape2D>("GeometryCollider").Shape.GetRect();
        AssertFloat(feet.Size.X).IsLess(adultFeet.Size.X);
        AssertFloat(feet.Size.Y).IsLess(adultFeet.Size.Y);
        AssertFloat(child.Hurtbox.GetLocalBounds(FacingDirection.Down).Size.Y)
            .IsLess(adult.Hurtbox.GetLocalBounds(FacingDirection.Down).Size.Y);
    }

    [TestCase("farmer", "scatter_grain")]
    [TestCase("smith", "hammer")]
    [TestCase("hooded_clerk", "read")]
    [TestCase("child", "hop")]
    public async Task EachRoutineAlternatesWithOrdinaryWalks(string role, string activity)
    {
        var pawn = SpecWorld.InstantiatePawn($"res://scenes/villagers/{role}.tscn", new Vector2(80, 50));
        var controller = pawn.GetNode<VillagerController>("Controller");

        // Exercise two cycles independently of the timings chosen for the village.
        controller.PauseSeconds = 0.25;
        controller.RoutineIntervalSeconds = 2;
        controller.SpecialLoopSeconds = 0.5;
        if (controller is SmithController smith)
        {
            smith.AfterHammerPauseSeconds = 0.25;
        }
        if (controller is HoodedClerkController clerk)
        {
            clerk.FirstPauseSeconds = clerk.SecondPauseSeconds = 0.25;
        }
        await SpecWorld.CreateWorldAsync(() => pawn.SetPhysicsProcess(false), pawn);
        AssertThat(pawn.UnarmedFrames!.GetAnimationLoopMode(activity)).IsEqual(SpriteFrames.LoopMode.Linear);

        // Advance the controller clock without waiting for two full real-time cycles.
        const double delta = 1.0 / 60;
        int completed = 0;
        bool walked = false;
        bool performed = false;
        for (int i = 0; i < 60 * 40 && completed < 2; i++)
        {
            bool wasInRoutine = controller.InRoutine;
            var intent = controller.ReadIntent(pawn, delta);
            Vector2 direction = new(intent.MoveDirection.X, intent.MoveDirection.Y);
            pawn.Position += direction * (float)(pawn.MoveSpeed * delta);
            if (!controller.InRoutine && direction != Vector2.Zero)
            {
                walked = true;
            }

            if (controller.IdleAnimationOverride is { } clip)
            {
                AssertBool(controller.InRoutine).IsTrue();
                AssertString(clip).IsEqual(activity);
                AssertThat(direction).IsEqual(Vector2.Zero);
                performed = true;
            }

            if (wasInRoutine && !controller.InRoutine)
            {
                AssertBool(walked && performed).IsTrue();
                completed++;
                walked = performed = false;
            }
        }

        AssertInt(completed).IsEqual(2);
    }

    [TestCase]
    public async Task SmithUsesSeparateInspectorTimersForWalkingHammeringAndResting()
    {
        var smith = SpecWorld.InstantiatePawn("res://scenes/villagers/smith.tscn");
        var controller = smith.GetNode<SmithController>("Controller");
        controller.Set(nameof(controller.PauseSeconds), 0.5);
        controller.Set(nameof(controller.RoutineIntervalSeconds), 1.0);
        controller.Set(nameof(controller.SpecialLoopSeconds), 0.75);
        controller.Set(nameof(controller.AfterHammerPauseSeconds), 0.25);
        await SpecWorld.CreateWorldAsync(() => smith.SetPhysicsProcess(false), smith);

        controller.ReadIntent(smith, 0.5);
        AssertFloat(controller.ReadIntent(smith, 0.25).MoveDirection.X).IsLess(0);
        AssertBool(controller.InRoutine).IsFalse();
        controller.ReadIntent(smith, 0.25);
        AssertBool(controller.InRoutine).IsTrue();
        AssertObject(controller.IdleAnimationOverride).IsNull();

        // Travel does not consume the hammer timer.
        smith.Position = new Vector2(17, -7);
        controller.ReadIntent(smith, 0.25);
        controller.ReadIntent(smith, 0.5);
        AssertString(controller.IdleAnimationOverride!).IsEqual("hammer");
        controller.ReadIntent(smith, 0.25);
        AssertObject(controller.IdleAnimationOverride).IsNull();
        controller.ReadIntent(smith, 0.125);
        AssertBool(controller.InRoutine).IsTrue();
        controller.ReadIntent(smith, 0.25);
        AssertBool(controller.InRoutine).IsFalse();

        controller.RoutineIntervalSeconds = 0;
        controller.ReadIntent(smith, 1.0);
        AssertBool(controller.InRoutine).IsFalse();
    }

    [TestCase]
    public async Task BlockedSmithSkipsHammeringAndRestartsTheInterval()
    {
        var player = SpecWorld.InstantiatePawn(SpecScenes.Player, new Vector2(9, -4));
        var smith = SpecWorld.InstantiatePawn("res://scenes/villagers/smith.tscn");
        var controller = smith.GetNode<SmithController>("Controller");
        controller.RoutineIntervalSeconds = 1;
        await SpecWorld.CreateWorldAsync(() => smith.SetPhysicsProcess(false), player, smith);

        controller.ReadIntent(smith, 1);
        AssertBool(controller.InRoutine).IsFalse();
        AssertObject(controller.IdleAnimationOverride).IsNull();
        player.Position = new Vector2(100, 0);
        await SpecSceneTree.AwaitPhysicsFramesAsync(2);
        controller.ReadIntent(smith, 0.5);
        AssertBool(controller.InRoutine).IsFalse();
        controller.ReadIntent(smith, 0.5);
        AssertBool(controller.InRoutine).IsTrue();
    }
}
