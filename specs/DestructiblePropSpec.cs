using GdUnit4;
using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Props;
using GdTesting.Scenes.Weapons;
using GdTesting.Simulation.Combat;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class DestructiblePropSpec
{
    [TestCase("longsword_1h", AttackInput.Primary, 22)]
    [TestCase("crossbow", AttackInput.Primary, 55)]
    [TestCase("warhammer_2h", AttackInput.Secondary, 47)]
    public async Task PlayerWeaponCanBreakBarrel(string weapon, AttackInput attack, int distance)
    {
        var runner = ISceneRunner.Load(SpecScenes.Hub, autoFree: true);
        await runner.AwaitIdleFrame();
        var player = runner.Scene().GetNode<Pawn>(SceneNodeNames.Player);
        var barrel = GD.Load<PackedScene>("res://scenes/props/barrel.tscn").Instantiate<DestructibleProp>();
        runner.Scene().AddChild(barrel);
        barrel.GlobalPosition = player.GlobalPosition + Vector2.Right * distance;
        player.EquipWeapon(GD.Load<WeaponProfile>($"res://assets/weapons/{weapon}.tres"));

        AssertBool(player.TryTriggerAttack(attack)).IsTrue();
        await runner.AwaitMillis(650);
        AssertBool(GodotObject.IsInstanceValid(barrel)).IsFalse();
    }
}
