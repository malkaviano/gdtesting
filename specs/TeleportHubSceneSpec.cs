using System;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.World;
using GdTesting.Simulation;
using GdTesting.Simulation.Persistence;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class TeleportHubSceneSpec
{
    [AfterTest]
    public void ClearWorldState()
    {
        OwnershipSpawner.DefaultStore.Clear();
        GameMaster.Instance?.Transitions.Clear();
    }

    [TestCase]
    public async Task HubHasNoEnemiesAndEightValidTwoWayPads()
    {
        ISceneRunner hubRunner = ISceneRunner.Load(SpecScenes.Hub, autoFree: true);
        await hubRunner.AwaitIdleFrame();

        var hub = hubRunner.Scene();
        AssertInt(hub.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Enemy)).IsEqual(0);

        var pads = hub.GetChildren().OfType<TeleportPad>().ToArray();
        AssertInt(pads.Length).IsEqual(8);
        AssertInt(pads.Select(p => p.TargetScenePath).Distinct(StringComparer.OrdinalIgnoreCase).Count()).IsEqual(8);

        foreach (TeleportPad pad in pads)
        {
            AssertBool(ResourceLoader.Exists(pad.TargetScenePath)).IsTrue();
            AssertThat(pad.Match(new SceneTransitionContext(pad.TargetScenePath))).IsEqual(EntryMatch.LinkedScene);

            ISceneRunner arenaRunner = ISceneRunner.Load(pad.TargetScenePath, autoFree: true);
            await arenaRunner.AwaitIdleFrame();

            var arena = arenaRunner.Scene();
            AssertInt(arena.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Ally)).IsEqual(1);
            bool isYard = pad.TargetScenePath == SpecScenes.VillageYard;
            int enemies = arena.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Enemy);
            if (isYard)
            {
                AssertInt(enemies).IsEqual(0);
                AssertInt(arena.GetChildren().OfType<StaticBody2D>().Count()).IsGreater(0);
            }
            else
            {
                AssertInt(enemies).IsGreaterEqual(1);
            }

            var returnPad = arena.GetChildren().OfType<TeleportPad>().Single();
            AssertString(returnPad.TargetScenePath).IsEqual(SpecScenes.Hub);
            AssertThat(returnPad.Match(new SceneTransitionContext(SpecScenes.Hub))).IsEqual(EntryMatch.LinkedScene);
        }
    }

    [TestCase]
    public async Task PlayerTriggeringTeleportPadTransitionsInBothDirectionsAndEnemiesDoNot()
    {
        try
        {
            Node hub = await SpecSceneTree.LoadCurrentSceneAsync(SpecScenes.Hub);
            var hubPlayer = hub.GetNode<Pawn>(SceneNodeNames.Player);
            var bearPad = hub.GetNode<TeleportPad>(SceneNodeNames.BearPad);

            hubPlayer.Position = bearPad.Position;
            Node arena = await SpecSceneTree.AwaitCurrentSceneAsync(SpecScenes.BrownBearArena, departingScene: hub);
            AssertString(arena.SceneFilePath).IsEqual(SpecScenes.BrownBearArena);

            var arenaPlayer = arena.GetNode<Pawn>(SceneNodeNames.Player);
            var bear = arena.GetNode<Pawn>(SceneNodeNames.BrownBear);
            var returnPad = arena.GetNode<TeleportPad>(SceneNodeNames.ReturnPad);

            // Enemy walking onto a TeleportPad must not trigger a scene change.
            bear.SetPhysicsProcess(false);
            bear.Position = returnPad.Position;
            await SpecSceneTree.AwaitPhysicsFramesAsync(6);
            AssertBool(ReferenceEquals(((SceneTree)Engine.GetMainLoop()).CurrentScene, arena)).IsTrue();

            // Player walking onto the ReturnPad transitions back to the Hub.
            arenaPlayer.Position = returnPad.Position;
            Node returnedHub = await SpecSceneTree.AwaitCurrentSceneAsync(SpecScenes.Hub, departingScene: arena);
            AssertString(returnedHub.SceneFilePath).IsEqual(SpecScenes.Hub);
            AssertObject(returnedHub.GetNodeOrNull<Pawn>(SceneNodeNames.Player)).IsNotNull();
        }
        finally
        {
            await SpecSceneTree.ClearCurrentSceneAsync();
        }
    }

    [TestCase]
    public void TeleportPadSampleRingOffsetProducesExactRadiusDeterministicAndRejectsInvalid()
    {
        AssertThat(TeleportPad.SampleRingOffset(0.0f, seed: 7)).IsEqual(Vector2.Zero);

        Vector2 a = TeleportPad.SampleRingOffset(24.0f, seed: 42);
        Vector2 b = TeleportPad.SampleRingOffset(24.0f, seed: 42);
        AssertThat(b).IsEqual(a);
        AssertFloat(a.Length()).IsEqualApprox(24.0f, 0.001f);

        AssertThrown(() => TeleportPad.SampleRingOffset(-1.0f)).IsInstanceOf<ArgumentOutOfRangeException>();
        AssertThrown(() => TeleportPad.SampleRingOffset(float.NaN)).IsInstanceOf<ArgumentOutOfRangeException>();
        AssertThrown(() => TeleportPad.SampleRingOffset(float.PositiveInfinity)).IsInstanceOf<ArgumentOutOfRangeException>();
    }
}
