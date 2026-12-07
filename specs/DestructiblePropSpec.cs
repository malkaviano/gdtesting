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
    [TestCase(SpecScenes.Player, SpecScenes.Barrel)]
    [TestCase(SpecScenes.Skeleton, SpecScenes.Barrel)]
    [TestCase(SpecScenes.Player, SpecScenes.Barrel24)]
    [TestCase(SpecScenes.Skeleton, SpecScenes.Barrel24)]
    public async Task IntactBarrelBlocksMovementAndDebrisCanBeCrossed(string pawnScene, string barrelScene)
    {
        Pawn pawn = SpecWorld.InstantiatePawn(pawnScene);
        DestructibleProp barrel = SpecWorld.InstantiateProp(barrelScene, Vector2.Right * 32);
        barrel.MaxHealth = 2;
        (ISceneRunner runner, _) = await SpecWorld.CreateWorldAsync(() => pawn.SetPhysicsProcess(false), pawn, barrel);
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

    [TestCase(SpecScenes.Barrel, WeaponId.Longsword, AttackInput.Primary, 22)]
    [TestCase(SpecScenes.Barrel, WeaponId.Crossbow, AttackInput.Primary, 55)]
    [TestCase(SpecScenes.Barrel, WeaponId.Warhammer, AttackInput.Secondary, 47)]
    [TestCase(SpecScenes.Barrel24, WeaponId.Longsword, AttackInput.Primary, 22)]
    [TestCase(SpecScenes.Barrel24, WeaponId.Crossbow, AttackInput.Primary, 55)]
    [TestCase(SpecScenes.Barrel24, WeaponId.Warhammer, AttackInput.Secondary, 47)]
    public async Task PlayerWeaponCanBreakBarrel(string barrelScene, WeaponId weapon, AttackInput attack, int distance)
    {
        Pawn player = SpecWorld.InstantiatePawn(SpecScenes.Player);
        DestructibleProp barrel = SpecWorld.InstantiateProp(barrelScene, Vector2.Right * distance);
        (ISceneRunner runner, _) = await SpecWorld.CreateWorldAsync(player, barrel);
        ((HumanEquipment)player.Equipment).EquipLoadout(weapon);

        AssertBool(player.TryTriggerAttack(attack)).IsTrue();
        await runner.AwaitMillis(650);
        AssertBool(GodotObject.IsInstanceValid(barrel)).IsTrue();
        var sprite = barrel.GetNode<Sprite2D>(nameof(Sprite2D));
        var collider = barrel.GetNode<CollisionShape2D>("GeometryCollider");
        string debrisSize = barrelScene == SpecScenes.Barrel24 ? "32x24" : "24x16";
        AssertString(sprite.Texture.ResourcePath).IsEqual($"res://assets/sprites/barrel_destroyed_{debrisSize}.png");
        AssertInt((int)barrel.CollisionLayer).IsEqual(0);
        AssertInt((int)barrel.GetNode<Area2D>("HurtboxArea").CollisionLayer).IsEqual(0);
        AssertBool(collider.Disabled).IsTrue();
        AssertBool(collider.Visible).IsFalse();
    }
}
