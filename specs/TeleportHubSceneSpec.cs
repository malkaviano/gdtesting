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
    private const string HubScenePath = "res://scenes/demo_world.tscn";

    [TestCase]
    public async Task HubHasNoEnemiesAndSixValidTwoWayArenaPads()
    {
        ISceneRunner hubRunner = ISceneRunner.Load(HubScenePath, autoFree: true);
        await hubRunner.AwaitIdleFrame();

        var hub = hubRunner.Scene();
        AssertInt(hub.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Enemy)).IsEqual(0);

        var pads = hub.GetChildren().OfType<TeleportPad>().ToArray();
        AssertInt(pads.Length).IsEqual(6);

        foreach (TeleportPad pad in pads)
        {
            AssertBool(ResourceLoader.Exists(pad.TargetScenePath)).IsTrue();

            ISceneRunner arenaRunner = ISceneRunner.Load(pad.TargetScenePath, autoFree: true);
            await arenaRunner.AwaitIdleFrame();

            var arena = arenaRunner.Scene();
            AssertInt(arena.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Player)).IsEqual(1);
            AssertInt(arena.GetChildren().OfType<Pawn>().Count(pawn => pawn.Faction == Faction.Enemy)).IsEqual(1);

            var returnPad = arena.GetChildren().OfType<TeleportPad>().Single();
            AssertString(returnPad.TargetScenePath).IsEqual(HubScenePath);
        }
    }

    [TestCase]
    public async Task PlayerTriggeringTeleportPadEmitsTargetInBothDirectionsAndEnemiesDoNot()
    {
        ISceneRunner hubRunner = ISceneRunner.Load(HubScenePath, autoFree: true);
        await hubRunner.AwaitIdleFrame();

        var hub = hubRunner.Scene();
        var hubPlayer = hub.GetNode<Pawn>("Player");
        var bearPad = hub.GetNode<TeleportPad>("BearPad");
        bearPad.AutoChangeScene = false;

        string? hubRequestedTarget = null;
        bearPad.TeleportRequested += path => hubRequestedTarget = path;

        hubPlayer.Position = bearPad.Position;
        await hubRunner.AwaitMillis(120);
        AssertString(hubRequestedTarget ?? string.Empty).IsEqual("res://scenes/arenas/brown_bear_arena.tscn");

        ISceneRunner arenaRunner = ISceneRunner.Load("res://scenes/arenas/brown_bear_arena.tscn", autoFree: true);
        await arenaRunner.AwaitIdleFrame();

        var arena = arenaRunner.Scene();
        var arenaPlayer = arena.GetNode<Pawn>("Player");
        var bear = arena.GetNode<Pawn>("BrownBear");
        var returnPad = arena.GetNode<TeleportPad>("ReturnPad");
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
        AssertString(arenaRequestedTarget ?? string.Empty).IsEqual(HubScenePath);
    }
}
