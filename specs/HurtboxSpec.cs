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
    public async Task EveryActorExposesHurtboxGeometryForAllFacings(string scenePath)
    {
        ISceneRunner runner = ISceneRunner.Load(scenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var pawn = (Pawn)runner.Scene();
        bool isPlayer = scenePath == SpecScenes.Player;
        AssertThat(pawn.CollisionLayer).IsEqual(isPlayer ? PhysicsLayers.AllyBody : PhysicsLayers.EnemyBody);
        var hurtboxArea = pawn.GetNode<Area2D>("HurtboxArea");
        AssertThat(hurtboxArea.CollisionLayer).IsEqual(isPlayer ? PhysicsLayers.AllyHurtbox : PhysicsLayers.EnemyHurtbox);
        AssertThat(pawn.Facing).IsEqual(FacingDirection.Right);
        AssertThat(pawn.Hurtbox.ActiveFacing).IsEqual(FacingDirection.Right);
        AssertThat(pawn.BodyCenter).IsEqual(pawn.Hurtbox.WorldCenter);

        foreach (FacingDirection facing in Enum.GetValues<FacingDirection>())
        {
            AssertBool(pawn.Hurtbox.HasGeometry(facing)).IsTrue();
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
        IHurtbox hurtbox = spider.Hurtbox;
        var collider = (CollisionShape2D)((SimpleHurtbox)hurtbox).Collider!;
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
        IHurtbox hurtbox = wolf.Hurtbox;
        var oriented = (OrientedHurtbox)hurtbox;
        var horizontal = (CollisionPolygon2D)oriented.HorizontalCollider!;
        var vertical = (CollisionShape2D)oriented.VerticalCollider!;
        Rect2 sideBounds = hurtbox.GetLocalBounds(FacingDirection.Left);
        Rect2 mirroredBounds = new(new Vector2(-sideBounds.End.X, sideBounds.Position.Y), sideBounds.Size);
        Rect2 frontBounds = hurtbox.GetLocalBounds(FacingDirection.Up);
        AssertFloat(sideBounds.Size.X).IsGreater(frontBounds.Size.X);
        AssertFloat(frontBounds.Size.Y).IsGreater(sideBounds.Size.Y);

        foreach (FacingDirection facing in Enum.GetValues<FacingDirection>())
        {
            hurtbox.SetFacing(facing);
            bool side = facing is FacingDirection.Left or FacingDirection.Right;
            AssertBool(horizontal.Disabled).IsEqual(!side);
            AssertBool(horizontal.Visible).IsEqual(side);
            AssertBool(vertical.Disabled).IsEqual(side);
            AssertBool(vertical.Visible).IsEqual(!side);

            Rect2 bounds = facing switch
            {
                FacingDirection.Left => sideBounds,
                FacingDirection.Right => mirroredBounds,
                _ => frontBounds,
            };
            AssertBool(hurtbox.GetLocalBounds(facing).IsEqualApprox(bounds)).IsTrue();
            AssertBool(hurtbox.TryMeasureWorldSupportExtent(wolf.BodyCenter, Vector2.Right, out float extent)).IsTrue();
            AssertFloat(extent).IsEqualApprox(bounds.End.X - hurtbox.LocalCenter.X, 0.01f);

            Vector2 leftFront = SurfaceTrace.FindLocalFrontSurface(hurtbox, FacingDirection.Left);
            AssertFloat(leftFront.X).IsEqualApprox(sideBounds.Position.X, 0.01f);
            Vector2 topFront = SurfaceTrace.FindLocalFrontSurface(hurtbox, FacingDirection.Up);
            AssertFloat(topFront.Y).IsEqualApprox(frontBounds.Position.Y, 0.01f);
        }
    }

    [TestCase(SpecScenes.BrownBear)]
    [TestCase(SpecScenes.Wolf)]
    [TestCase(SpecScenes.Werewolf)]
    public async Task CenterMarkerOverridesGeometryUntilRemoved(string scenePath)
    {
        ISceneRunner runner = ISceneRunner.Load(scenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var pawn = (Pawn)runner.Scene();
        pawn.SetPhysicsProcess(false);
        var marker = pawn.GetChildren().OfType<HurtboxCenter>().Single();
        marker.Name = "Chest";
        var unrelated = new Marker2D { Name = "HurtboxCenter", Position = new Vector2(80, 80) };
        pawn.AddChild(unrelated);
        IHurtbox hurtbox = pawn.Hurtbox;
        pawn.Position = new Vector2(50, 70);
        pawn.Rotation = 0.5f;
        marker.Position += new Vector2(2, 1);

        foreach (FacingDirection facing in Enum.GetValues<FacingDirection>())
        {
            AssertThat(hurtbox.GetLocalCenter(facing)).IsEqual(marker.Position);
            hurtbox.SetFacing(facing);
            AssertBool(pawn.BodyCenter.IsEqualApprox(marker.GlobalPosition)).IsTrue();
        }

        marker.Free();
        foreach (FacingDirection facing in Enum.GetValues<FacingDirection>())
        {
            Rect2 bounds = hurtbox.GetLocalBounds(facing);
            AssertBool(hurtbox.GetLocalCenter(facing).IsEqualApprox(bounds.GetCenter())).IsTrue();
        }
    }

    [TestCase(SpecScenes.BrownBear)]
    [TestCase(SpecScenes.Wolf)]
    [TestCase(SpecScenes.Werewolf)]
    public async Task PreviewMirrorsEveryVertexAboutThePawnOrigin(string scenePath)
    {
        ISceneRunner runner = ISceneRunner.Load(scenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var pawn = (Pawn)runner.Scene();
        pawn.SetPhysicsProcess(false);
        var preview = pawn.GetNode<PawnPreview>(nameof(PawnPreview));
        var polygon = (MirroredHurtboxPolygon)((OrientedHurtbox)pawn.Hurtbox).HorizontalCollider!;
        preview.ApplyIdlePose(FacingDirection.Left);
        Vector2[] left = Array.ConvertAll(polygon.Polygon, vertex => polygon.Transform * vertex);

        foreach (FacingDirection facing in new[] { FacingDirection.Right, FacingDirection.Up, FacingDirection.Left, FacingDirection.Right })
        {
            preview.ApplyIdlePose(facing);
            if (facing == FacingDirection.Up)
            {
                continue;
            }

            Vector2[] vertices = polygon.Polygon;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector2 expected = facing == FacingDirection.Left ? left[i] : new Vector2(-left[i].X, left[i].Y);
                AssertBool((polygon.Transform * vertices[i]).IsEqualApprox(expected)).IsTrue();
            }

            Vector2 leftFront = SurfaceTrace.FindLocalFrontSurface(pawn.Hurtbox, FacingDirection.Left);
            Vector2 rightFront = SurfaceTrace.FindLocalFrontSurface(pawn.Hurtbox, FacingDirection.Right);
            AssertFloat(rightFront.X).IsEqualApprox(-leftFront.X, 0.01f);
        }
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

        AssertBool(preview.ApplyIdlePose(FacingDirection.Right)).IsTrue();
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
        var hurtboxNode = (Node)spider.Hurtbox;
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
        var hurtbox = (SimpleHurtbox)spider.Hurtbox;
        Node2D? originalCollider = hurtbox.Collider;
        hurtbox.Collider = null;
        try
        {
            AssertBool(hurtbox._GetConfigurationWarnings().Length > 0).IsTrue();
            AssertThrown(() => hurtbox.SetFacing(FacingDirection.Down)).IsInstanceOf<InvalidOperationException>();
            AssertThrown(() => hurtbox.GetLocalCenter(FacingDirection.Down)).IsInstanceOf<InvalidOperationException>();
        }
        finally
        {
            hurtbox.Collider = originalCollider;
            hurtbox.SetFacing(FacingDirection.Right);
        }
    }

    [TestCase]
    public async Task OrientedHurtboxRequiresBothAxesAtStartup()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Wolf, autoFree: true);
        await runner.AwaitIdleFrame();

        var wolf = (Pawn)runner.Scene();
        var hurtbox = (OrientedHurtbox)wolf.Hurtbox;
        Node2D? vertical = hurtbox.VerticalCollider;
        try
        {
            hurtbox.VerticalCollider = null;
            AssertBool(hurtbox.HasGeometry(FacingDirection.Up)).IsFalse();
            AssertBool(hurtbox._GetConfigurationWarnings().Length > 0).IsTrue();
            AssertThrown(hurtbox._Ready).IsInstanceOf<InvalidOperationException>();
        }
        finally
        {
            hurtbox.VerticalCollider = vertical;
        }
    }
}
