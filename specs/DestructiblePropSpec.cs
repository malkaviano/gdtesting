using GdUnit4;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Equipment;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Props;
using GdTesting.Scenes.World;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class DestructiblePropSpec
{
    [TestCase(SceneNodeNames.Player, "barrel")]
    [TestCase(SceneNodeNames.Skeleton, "barrel")]
    [TestCase(SceneNodeNames.Player, "barrel_24px")]
    [TestCase(SceneNodeNames.Skeleton, "barrel_24px")]
    public async Task IntactBarrelBlocksMovementAndDebrisCanBeCrossed(string pawnName, string barrelScene)
    {
        var runner = ISceneRunner.Load(SpecScenes.SkeletonArena, autoFree: true);
        await runner.AwaitIdleFrame();
        var arena = runner.Scene();
        arena.GetNode<Pawn>(SceneNodeNames.Skeleton).SetPhysicsProcess(false);
        var pawn = arena.GetNode<Pawn>(pawnName);
        var barrel = GD.Load<PackedScene>($"res://scenes/props/{barrelScene}.tscn").Instantiate<DestructibleProp>();
        barrel.Position = pawn.Position + Vector2.Right * 32;
        barrel.MaxHealth = 2;
        arena.AddChild(barrel);
        var sprite = barrel.GetNode<Sprite2D>(nameof(Sprite2D));
        var collider = barrel.GetNode<CollisionShape2D>("GeometryCollider");
        var intact = sprite.Texture;
        var hit = new HitInfo(pawn, barrel, 1, Vector2.Zero);
        GameMaster.Instance.ApplyHit(hit);
        AssertObject(sprite.Texture).IsEqual(intact);
        AssertBool(collider.Disabled).IsFalse();

        Vector2 destination = pawn.Position + Vector2.Right * 64;
        var collision = pawn.MoveAndCollide(destination - pawn.Position);
        AssertObject(collision).IsNotNull();
        AssertObject(collision!.GetCollider()).IsEqual(barrel);
        AssertFloat(pawn.Position.X).IsLess(barrel.Position.X);

        GameMaster.Instance.ApplyHit(hit);
        await runner.AwaitIdleFrame();
        AssertObject(sprite.Texture).IsEqual(barrel.DestroyedTexture!);
        AssertBool(collider.Disabled).IsTrue();
        AssertBool(collider.Visible).IsFalse();
        AssertObject(pawn.MoveAndCollide(destination - pawn.Position)).IsNull();
        AssertBool(pawn.Position.IsEqualApprox(destination)).IsTrue();
    }

    [TestCase("barrel", WeaponId.Longsword, AttackInput.Primary, 22)]
    [TestCase("barrel", WeaponId.Crossbow, AttackInput.Primary, 55)]
    [TestCase("barrel", WeaponId.Warhammer, AttackInput.Secondary, 47)]
    [TestCase("barrel_24px", WeaponId.Longsword, AttackInput.Primary, 22)]
    [TestCase("barrel_24px", WeaponId.Crossbow, AttackInput.Primary, 55)]
    [TestCase("barrel_24px", WeaponId.Warhammer, AttackInput.Secondary, 47)]
    public async Task PlayerWeaponCanBreakBarrel(string barrelScene, WeaponId weapon, AttackInput attack, int distance)
    {
        var runner = ISceneRunner.Load(SpecScenes.Hub, autoFree: true);
        await runner.AwaitIdleFrame();
        var player = runner.Scene().GetNode<Pawn>(SceneNodeNames.Player);
        var barrel = runner.Scene().GetChildren().OfType<DestructibleProp>()
            .First(prop => prop.SceneFilePath == $"res://scenes/props/{barrelScene}.tscn");
        barrel.GlobalPosition = player.GlobalPosition + Vector2.Right * distance;
        ((HumanEquipment)player.Equipment).EquipLoadout(weapon);

        AssertBool(player.TryTriggerAttack(attack)).IsTrue();
        await runner.AwaitMillis(650);
        AssertBool(GodotObject.IsInstanceValid(barrel)).IsTrue();
        var sprite = barrel.GetNode<Sprite2D>(nameof(Sprite2D));
        var collider = barrel.GetNode<CollisionShape2D>("GeometryCollider");
        string debrisSize = barrelScene == "barrel_24px" ? "32x24" : "24x16";
        AssertString(sprite.Texture.ResourcePath).IsEqual($"res://assets/sprites/barrel_destroyed_{debrisSize}.png");
        AssertInt((int)barrel.CollisionLayer).IsEqual(0);
        AssertInt((int)barrel.GetNode<Area2D>("HurtboxArea").CollisionLayer).IsEqual(0);
        AssertBool(collider.Disabled).IsTrue();
        AssertBool(collider.Visible).IsFalse();
    }
}
