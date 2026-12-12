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
    [TestCase(SpecScenes.Player, SpecScenes.Crate)]
    [TestCase(SpecScenes.Skeleton, SpecScenes.Crate)]
    public async Task IntactPropBlocksMovementAndDebrisCanBeCrossed(string pawnScene, string propScene)
    {
        Pawn pawn = SpecWorld.InstantiatePawn(pawnScene);
        DestructibleProp prop = SpecWorld.InstantiateProp(propScene, Vector2.Right * 32);
        prop.MaxHealth = 2;
        (ISceneRunner runner, _) = await SpecWorld.CreateWorldAsync(() => pawn.SetPhysicsProcess(false), pawn, prop);
        var sprite = prop.GetNode<Sprite2D>(nameof(Sprite2D));
        var collider = prop.GetNode<CollisionShape2D>("GeometryCollider");
        var intact = sprite.Texture;
        var hit = new HitInfo(pawn, prop, 1, Vector2.Zero);
        GameMaster.Instance.ApplyHit(hit);
        AssertObject(sprite.Texture).IsEqual(intact);
        AssertBool(collider.Disabled).IsFalse();

        Vector2 destination = pawn.Position + Vector2.Right * 64;
        var collision = pawn.MoveAndCollide(destination - pawn.Position);
        AssertObject(collision).IsNotNull();
        AssertObject(collision!.GetCollider()).IsEqual(prop);
        AssertFloat(pawn.Position.X).IsLess(prop.Position.X);

        GameMaster.Instance.ApplyHit(hit);
        await runner.AwaitIdleFrame();
        AssertObject(sprite.Texture).IsEqual(prop.DestroyedTexture!);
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
    [TestCase(SpecScenes.Crate, WeaponId.Longsword, AttackInput.Primary, 22)]
    [TestCase(SpecScenes.Crate, WeaponId.Crossbow, AttackInput.Primary, 55)]
    [TestCase(SpecScenes.Crate, WeaponId.Warhammer, AttackInput.Secondary, 47)]
    public async Task PlayerWeaponCanBreakProp(string propScene, WeaponId weapon, AttackInput attack, int distance)
    {
        Pawn player = SpecWorld.InstantiatePawn(SpecScenes.Player);
        DestructibleProp prop = SpecWorld.InstantiateProp(propScene, Vector2.Right * distance);
        (ISceneRunner runner, _) = await SpecWorld.CreateWorldAsync(player, prop);
        ((HumanEquipment)player.Equipment).EquipLoadout(weapon);

        AssertBool(player.TryTriggerAttack(attack)).IsTrue();
        await runner.AwaitMillis(650);
        AssertBool(GodotObject.IsInstanceValid(prop)).IsTrue();
        var sprite = prop.GetNode<Sprite2D>(nameof(Sprite2D));
        var collider = prop.GetNode<CollisionShape2D>("GeometryCollider");
        string debrisFile = propScene switch
        {
            SpecScenes.Barrel => "barrel_destroyed_24x16.png",
            SpecScenes.Barrel24 => "barrel_destroyed_32x24.png",
            SpecScenes.Crate => "crate_destroyed_32x24.png",
            _ => throw new ArgumentOutOfRangeException(nameof(propScene)),
        };
        AssertString(sprite.Texture.ResourcePath).IsEqual($"res://assets/sprites/{debrisFile}");
        AssertInt(sprite.ZIndex).IsEqual(-1);
        AssertBool(prop.IsAlive).IsFalse();
        AssertInt((int)prop.CollisionLayer).IsEqual(0);
        AssertInt((int)prop.GetNode<Area2D>("HurtboxArea").CollisionLayer).IsEqual(0);
        AssertBool(collider.Disabled).IsTrue();
        AssertBool(collider.Visible).IsFalse();
    }
}
