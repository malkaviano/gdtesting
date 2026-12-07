using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.World;
using GdTesting.Simulation;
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
    public async Task HubHasNoEnemiesAndSevenValidTwoWayArenaPads()
    {
        ISceneRunner hubRunner = ISceneRunner.Load(SpecScenes.Hub, autoFree: true);
        await hubRunner.AwaitIdleFrame();

        var hub = hubRunner.Scene();
        AssertInt(hub.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Enemy)).IsEqual(0);

        var pads = hub.GetChildren().OfType<TeleportPad>().ToArray();
        AssertInt(pads.Length).IsEqual(7);

        foreach (TeleportPad pad in pads)
        {
            AssertBool(ResourceLoader.Exists(pad.TargetScenePath)).IsTrue();

            ISceneRunner arenaRunner = ISceneRunner.Load(pad.TargetScenePath, autoFree: true);
            await arenaRunner.AwaitIdleFrame();

            var arena = arenaRunner.Scene();
            AssertInt(arena.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Player)).IsEqual(1);
            AssertInt(arena.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Enemy)).IsEqual(1);

            var returnPad = arena.GetChildren().OfType<TeleportPad>().Single();
            AssertString(returnPad.TargetScenePath).IsEqual(SpecScenes.Hub);
        }
    }

    [TestCase]
    public async Task PlayerTriggeringTeleportPadEmitsTargetInBothDirectionsAndEnemiesDoNot()
    {
        ISceneRunner hubRunner = ISceneRunner.Load(SpecScenes.Hub, autoFree: true);
        await hubRunner.AwaitIdleFrame();

        var hub = hubRunner.Scene();
        var hubPlayer = hub.GetNode<Pawn>(SceneNodeNames.Player);
        var bearPad = hub.GetNode<TeleportPad>(SceneNodeNames.BearPad);
        bearPad.AutoChangeScene = false;

        string? hubRequestedTarget = null;
        bearPad.TeleportRequested += path => hubRequestedTarget = path;

        hubPlayer.Position = bearPad.Position;
        await hubRunner.AwaitMillis(120);
        AssertString(hubRequestedTarget ?? string.Empty).IsEqual(SpecScenes.BrownBearArena);

        ISceneRunner arenaRunner = ISceneRunner.Load(SpecScenes.BrownBearArena, autoFree: true);
        await arenaRunner.AwaitIdleFrame();

        var arena = arenaRunner.Scene();
        var arenaPlayer = arena.GetNode<Pawn>(SceneNodeNames.Player);
        var bear = arena.GetNode<Pawn>(SceneNodeNames.BrownBear);
        var returnPad = arena.GetNode<TeleportPad>(SceneNodeNames.ReturnPad);
        returnPad.AutoChangeScene = false;

        string? arenaRequestedTarget = null;
        returnPad.TeleportRequested += path => arenaRequestedTarget = path;

        // Enemy walking onto a TeleportPad must not trigger a scene change.
        bear.SetPhysicsProcess(false);
        bear.Position = returnPad.Position;
        await arenaRunner.AwaitMillis(120);
        AssertObject(arenaRequestedTarget).IsNull();

        // Player walking onto the ReturnPad requests transition back to the Hub.
        arenaPlayer.Position = returnPad.Position;
        await arenaRunner.AwaitMillis(120);
        AssertString(arenaRequestedTarget ?? string.Empty).IsEqual(SpecScenes.Hub);
    }
}
