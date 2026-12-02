using System;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Debug;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Weapons;
using GdTesting.Simulation;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class PawnEditorPreviewSpec
{
    [TestCase]
    public async Task FacingPropertyIsEditorOnlyAndNotSerialized()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Wolf, autoFree: true);
        await runner.AwaitIdleFrame();

        var wolf = (Pawn)runner.Scene();
        var preview = wolf.GetNode<PawnPreview>(nameof(PawnPreview));
        Godot.Collections.Dictionary? facingProp = preview.GetPropertyList()
            .FirstOrDefault(prop => prop["name"].AsStringName() == PawnPreview.PropertyName.Facing);

        AssertObject(facingProp).IsNotNull();
        var usage = (PropertyUsageFlags)facingProp!["usage"].AsInt64();
        AssertBool((usage & PropertyUsageFlags.Editor) != 0).IsTrue();
        AssertBool((usage & PropertyUsageFlags.Storage) == 0).IsTrue();
        AssertBool(preview.IsProcessing()).IsFalse();
    }

    [TestCase]
    public async Task PreviewFacingDoesNotMutateInitialFacingAndSyncsWhenPawnChanges()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Wolf, autoFree: true);
        await runner.AwaitIdleFrame();

        var wolf = (Pawn)runner.Scene();
        var anim = wolf.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        var preview = wolf.GetNode<PawnPreview>(nameof(PawnPreview));

        AssertThat(wolf.InitialFacing).IsEqual(FacingDirection.Left);
        AssertThat(preview.Facing).IsEqual(FacingDirection.Left);

        preview.Facing = FacingDirection.Up;
        AssertThat(wolf.InitialFacing).IsEqual(FacingDirection.Left);
        AssertThat(preview.Facing).IsEqual(FacingDirection.Up);

        wolf.InitialFacing = FacingDirection.Right;
        AssertBool(preview.SyncFromPawn()).IsTrue();
        AssertThat(preview.Facing).IsEqual(FacingDirection.Right);
        AssertString(anim.Animation.ToString()).IsEqual("idle_right");
    }

    [TestCase(SpecScenes.Player)]
    [TestCase(SpecScenes.BrownBear)]
    [TestCase(SpecScenes.Wolf)]
    [TestCase(SpecScenes.Spider)]
    [TestCase(SpecScenes.Zombie)]
    [TestCase(SpecScenes.Skeleton)]
    [TestCase(SpecScenes.Werewolf)]
    public async Task ApplyIdlePoseRendersAllFourDirectionsForEveryActorScene(string scenePath)
    {
        ISceneRunner runner = ISceneRunner.Load(scenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var pawn = (Pawn)runner.Scene();
        pawn.SetPhysicsProcess(false);
        var anim = pawn.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        var preview = pawn.GetNodeOrNull<PawnPreview>(nameof(PawnPreview));
        AssertObject(preview).IsNotNull();

        foreach (FacingDirection facing in Enum.GetValues<FacingDirection>())
        {
            string expectedAnimation = AnimationNames.ForDirection(AnimationNames.Idle, facing);
            AssertBool(preview!.ApplyIdlePose(facing)).IsTrue();
            AssertString(anim.Animation.ToString()).IsEqual(expectedAnimation);
            AssertInt(anim.Frame).IsEqual(0);
        }

        AssertBool(preview!.ApplyIdlePose(FacingDirection.Up, syncAutoplay: true)).IsTrue();
        AssertString(anim.Autoplay).IsEqual("idle_up");
    }

    [TestCase]
    public async Task SyncFromPawnUpdatesSpriteFramesWhenInitialWeaponChanges()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();

        var player = (Pawn)runner.Scene();
        var anim = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        var preview = player.GetNode<PawnPreview>(nameof(PawnPreview));
        var crossbow = ResourceLoader.Load<WeaponProfile>("res://assets/weapons/crossbow.tres");

        player.InitialWeapon = crossbow;
        AssertBool(preview.SyncFromPawn()).IsTrue();

        AssertObject(anim.SpriteFrames).IsEqual(crossbow.Frames!);
        AssertString(anim.Animation.ToString()).IsEqual("idle_down");
    }

    [TestCase]
    public async Task PawnContinuesWorkingWhenPawnPreviewIsDetached()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Wolf, autoFree: true);
        await runner.AwaitIdleFrame();

        var wolf = (Pawn)runner.Scene();
        var preview = wolf.GetNode<PawnPreview>(nameof(PawnPreview));
        wolf.RemoveChild(preview);
        try
        {
            AssertBool(wolf.TryTriggerAttack()).IsTrue();
            await runner.AwaitMillis(50);
            AssertBool(wolf.IsAttacking).IsTrue();
        }
        finally
        {
            wolf.AddChild(preview);
        }
    }
}
