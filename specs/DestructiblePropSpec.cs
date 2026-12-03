using GdUnit4;
using Godot;
using GdTesting.Scenes.Combat;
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
    [TestCase(SceneNodeNames.Player)]
    [TestCase(SceneNodeNames.Skeleton)]
    public async Task IntactBarrelBlocksMovementAndDebrisCanBeCrossed(string pawnName)
    {
        var runner = ISceneRunner.Load(SpecScenes.SkeletonArena, autoFree: true);
        await runner.AwaitIdleFrame();
        var arena = runner.Scene();
        arena.GetNode<Pawn>(SceneNodeNames.Skeleton).SetPhysicsProcess(false);
        var pawn = arena.GetNode<Pawn>(pawnName);
        var barrel = GD.Load<PackedScene>("res://scenes/props/barrel.tscn").Instantiate<DestructibleProp>();
        barrel.Position = pawn.Position + Vector2.Right * 32;
        barrel.MaxHealth = 2;
        arena.AddChild(barrel);
        var sprite = barrel.GetNode<Sprite2D>(nameof(Sprite2D));
        var collider = barrel.GetNode<CollisionShape2D>("GeometryCollider");
        var intact = sprite.Texture;
        var hit = new HitInfo(1, Vector2.Zero, pawn);
        barrel.ReceiveHit(hit);
        AssertObject(sprite.Texture).IsEqual(intact);
        AssertBool(collider.Disabled).IsFalse();

        Vector2 destination = pawn.Position + Vector2.Right * 64;
        var collision = pawn.MoveAndCollide(destination - pawn.Position);
        AssertObject(collision).IsNotNull();
        AssertObject(collision!.GetCollider()).IsEqual(barrel);
        AssertFloat(pawn.Position.X).IsLess(barrel.Position.X);

        barrel.ReceiveHit(hit);
        await runner.AwaitIdleFrame();
        AssertObject(sprite.Texture).IsEqual(barrel.DestroyedTexture!);
        AssertBool(collider.Disabled).IsTrue();
        AssertBool(collider.Visible).IsFalse();
        AssertObject(pawn.MoveAndCollide(destination - pawn.Position)).IsNull();
        AssertBool(pawn.Position.IsEqualApprox(destination)).IsTrue();
    }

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
        AssertBool(GodotObject.IsInstanceValid(barrel)).IsTrue();
        var sprite = barrel.GetNode<Sprite2D>(nameof(Sprite2D));
        var collider = barrel.GetNode<CollisionShape2D>("GeometryCollider");
        AssertString(sprite.Texture.ResourcePath).IsEqual("res://assets/sprites/barrel_destroyed_24x16.png");
        AssertInt((int)barrel.CollisionLayer).IsEqual(0);
        AssertInt((int)barrel.GetNode<Area2D>("HurtboxArea").CollisionLayer).IsEqual(0);
        AssertBool(collider.Disabled).IsTrue();
        AssertBool(collider.Visible).IsFalse();
    }
}
