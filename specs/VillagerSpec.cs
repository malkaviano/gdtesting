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
        var (_, _, pawn) = await SpecWorld.CreatePawnWorldAsync(
            $"res://scenes/villagers/{role}.tscn", new Vector2(80, 50), pausePawn: true);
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

        var controller = (VillagerController)pawn.Controller!;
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
        farmer.GetNode<VillagerController>("Controller").PauseSeconds = 0.1;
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
}
