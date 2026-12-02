using System;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Debug;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class HurtboxSpec
{
    [TestCase(SpecScenes.Player)]
    [TestCase(SpecScenes.BrownBear)]
    [TestCase(SpecScenes.Wolf)]
    [TestCase(SpecScenes.Spider)]
    [TestCase(SpecScenes.Zombie)]
    [TestCase(SpecScenes.Skeleton)]
    [TestCase(SpecScenes.Werewolf)]
    public async Task EveryActorSceneExposesEncapsulatedHurtboxAndRenamedCollider(string scenePath)
    {
        ISceneRunner runner = ISceneRunner.Load(scenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var pawn = (Pawn)runner.Scene();
        var hurtboxNode = pawn.GetNodeOrNull<Hurtbox>(nameof(Hurtbox));
        AssertObject(hurtboxNode).IsNotNull();
        AssertObject(pawn.Hurtbox).IsEqual(hurtboxNode);
        AssertThat(pawn.Facing).IsEqual(FacingDirection.Right);
        AssertThat(pawn.Hurtbox.ActiveFacing).IsEqual(FacingDirection.Right);
        AssertThat(pawn.BodyCenter).IsEqual(pawn.Hurtbox.WorldCenter);
        AssertObject(pawn.GetNodeOrNull(Hurtbox.DefaultColliderNodeName)).IsNotNull();
        AssertObject(pawn.GetNodeOrNull("CollisionShape2D")).IsNull();
        AssertObject(pawn.GetNodeOrNull("CollisionPolygon2D")).IsNull();

        foreach (FacingDirection facing in Enum.GetValues<FacingDirection>())
        {
            Vector2 boundsSize = pawn.Hurtbox.GetLocalBounds(facing).Size;
            AssertFloat(boundsSize.X).IsGreater(0.0f);
            AssertFloat(boundsSize.Y).IsGreater(0.0f);
        }
    }

    [TestCase]
    public async Task SingleColliderHurtboxRemainsActiveAcrossAllOrientations()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Spider, autoFree: true);
        await runner.AwaitIdleFrame();

        var spider = (Pawn)runner.Scene();
        spider.SetPhysicsProcess(false);
        var hurtbox = (Hurtbox)spider.Hurtbox;
        var collider = (CollisionShape2D)hurtbox.DefaultCollider!;
        Vector2 expectedCenter = hurtbox.LocalCenter;
        Rect2 expectedBounds = hurtbox.GetLocalBounds(FacingDirection.Down);

        foreach (FacingDirection facing in Enum.GetValues<FacingDirection>())
        {
            hurtbox.SetFacing(facing);
            AssertThat(hurtbox.ActiveFacing).IsEqual(facing);
            AssertBool(collider.Disabled).IsFalse();
            AssertBool(collider.Visible).IsTrue();
            AssertThat(hurtbox.LocalCenter).IsEqual(expectedCenter);
            AssertThat(hurtbox.GetLocalBounds(facing)).IsEqual(expectedBounds);
        }
    }

    [TestCase]
    public async Task DirectionalHurtboxSwitchesActiveColliderAndUpdatesSurfaceTraceGeometry()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Wolf, autoFree: true);
        await runner.AwaitIdleFrame();

        var wolf = (Pawn)runner.Scene();
        wolf.SetPhysicsProcess(false);
        var hurtbox = (Hurtbox)wolf.Hurtbox;

        var leftShape = new CollisionShape2D
        {
            Name = "LeftCollider",
            Position = new Vector2(-4.0f, -10.0f),
            Shape = new RectangleShape2D { Size = new Vector2(36.0f, 12.0f) },
        };
        var upShape = new CollisionShape2D
        {
            Name = "UpCollider",
            Position = new Vector2(0.0f, -18.0f),
            Shape = new RectangleShape2D { Size = new Vector2(14.0f, 34.0f) },
        };
        wolf.AddChild(leftShape);
        wolf.AddChild(upShape);
        hurtbox.LeftCollider = leftShape;
        hurtbox.UpCollider = upShape;

        hurtbox.SetFacing(FacingDirection.Left);
        AssertBool(leftShape.Disabled).IsFalse();
        AssertBool(leftShape.Visible).IsTrue();
        AssertBool(upShape.Disabled).IsTrue();
        AssertBool(upShape.Visible).IsFalse();
        AssertThat(hurtbox.LocalCenter).IsEqual(new Vector2(-4.0f, -10.0f));
        AssertThat(hurtbox.GetLocalBounds(FacingDirection.Left).Size).IsEqual(new Vector2(36.0f, 12.0f));

        await runner.AwaitMillis(50);
        PhysicsDirectSpaceState2D space = wolf.GetWorld2D().DirectSpaceState;
        Vector2 leftWorldFront = SurfaceTrace.FindFrontSurface(space, hurtbox, FacingDirection.Left);
        AssertFloat(leftWorldFront.DistanceTo(wolf.ToGlobal(new Vector2(-22.0f, -10.0f)))).IsLessEqual(0.5f);

        hurtbox.SetFacing(FacingDirection.Up);
        AssertBool(upShape.Disabled).IsFalse();
        AssertBool(upShape.Visible).IsTrue();
        AssertBool(leftShape.Disabled).IsTrue();
        AssertBool(leftShape.Visible).IsFalse();
        AssertThat(hurtbox.LocalCenter).IsEqual(new Vector2(0.0f, -18.0f));
        AssertThat(hurtbox.GetLocalBounds(FacingDirection.Up).Size).IsEqual(new Vector2(14.0f, 34.0f));

        // Analytical gizmo estimation for Left continues reading LeftCollider even while UpCollider is active.
        Vector2 estimatedLeft = SurfaceTrace.EstimateLocalFrontSurface(hurtbox, FacingDirection.Left);
        AssertFloat(estimatedLeft.DistanceTo(new Vector2(-22.0f, -10.0f))).IsLessEqual(0.5f);
    }

    [TestCase]
    public async Task PawnPreviewAndRuntimeFacingKeepHurtboxSynchronized()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Wolf, autoFree: true);
        await runner.AwaitIdleFrame();

        var wolf = (Pawn)runner.Scene();
        var preview = wolf.GetNode<PawnPreview>(nameof(PawnPreview));

        AssertThat(wolf.Hurtbox.ActiveFacing).IsEqual(FacingDirection.Right);
        AssertBool(preview.ApplyIdlePose(FacingDirection.Up)).IsTrue();
        AssertThat(wolf.Hurtbox.ActiveFacing).IsEqual(FacingDirection.Up);

        AssertBool(preview.ApplyIdlePose(FacingDirection.Right, syncAutoplay: true)).IsTrue();
        AssertThat(wolf.Hurtbox.ActiveFacing).IsEqual(FacingDirection.Right);

        wolf.Simulation.SetFacing(FacingDirection.Left);
        await runner.AwaitMillis(50);
        AssertThat(wolf.Hurtbox.ActiveFacing).IsEqual(FacingDirection.Left);
    }

    [TestCase]
    public async Task PawnFailsFastWhenHurtboxChildIsMissing()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Spider, autoFree: true);
        await runner.AwaitIdleFrame();

        var spider = (Pawn)runner.Scene();
        spider.SetPhysicsProcess(false);
        var hurtboxNode = spider.GetNode<Hurtbox>(nameof(Hurtbox));
        spider.RemoveChild(hurtboxNode);
        try
        {
            AssertBool(spider._GetConfigurationWarnings().Length > 0).IsTrue();
            AssertThrown(() => _ = spider.Hurtbox).IsInstanceOf<InvalidOperationException>();
        }
        finally
        {
            spider.AddChild(hurtboxNode);
        }
    }

    [TestCase]
    public async Task HurtboxFailsFastWhenColliderIsMissing()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Spider, autoFree: true);
        await runner.AwaitIdleFrame();

        var spider = (Pawn)runner.Scene();
        spider.SetPhysicsProcess(false);
        var hurtbox = (Hurtbox)spider.Hurtbox;
        Node2D? originalDefault = hurtbox.DefaultCollider;
        hurtbox.DefaultCollider = null;
        try
        {
            AssertBool(hurtbox._GetConfigurationWarnings().Length > 0).IsTrue();
            AssertThrown(() => hurtbox.SetFacing(FacingDirection.Down)).IsInstanceOf<InvalidOperationException>();
            AssertThrown(() => hurtbox.GetLocalCenter(FacingDirection.Down)).IsInstanceOf<InvalidOperationException>();
        }
        finally
        {
            hurtbox.DefaultCollider = originalDefault;
            hurtbox.SetFacing(FacingDirection.Right);
        }
    }
}
