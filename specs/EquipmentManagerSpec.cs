using Godot;
using GdUnit4;
using GdTesting.Scenes.Equipment;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Player;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Persistence;
using GdTesting.Simulation.Weapons;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class EquipmentManagerSpec
{
    [TestCase]
    public async Task PlayerLoadoutOwnsOneWeaponInstanceAcrossBothHands()
    {
        var runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();
        var pawn = (Pawn)runner.Scene();
        var equipment = pawn.Equipment;
        var main = equipment.GetNode<WeaponSlot>("Main");
        var off = equipment.GetNode<WeaponSlot>("Off");
        AssertObject(main.Item).IsNull();
        AssertObject(off.Item).IsNull();
        AssertThat(pawn.WeaponKind).IsEqual(WeaponKind.Unarmed);

        await runner.SimulateKeyPressed(Key.Key4).AwaitInputProcessed();
        var greatsword = main.Item!;
        AssertObject(off.Item).IsEqual(greatsword);
        AssertObject(greatsword.GetParent()).IsEqual(main);
        AssertBool(ReferenceEquals(greatsword.Weapon, pawn.EquippedWeapon)).IsTrue();
        AssertString(greatsword.Definition.Type).IsEqual("Greatsword");
        AssertString(greatsword.SceneFilePath).IsEqual(greatsword.Definition.ScenePath);
        AssertInt(equipment.Slots.Select(slot => slot.SlotName).Distinct().Count()).IsEqual(10);
        AssertInt(equipment.Slots.OfType<ArmorSlot>().Select(slot => slot.Position).Distinct().Count()).IsEqual(4);
        AssertInt(equipment.Slots.OfType<AccessorySlot>().Count(slot => slot.Position == AccessoryPosition.RING)).IsEqual(2);

        await runner.SimulateKeyPressed(Key.Key2).AwaitInputProcessed();
        AssertObject(off.Item).IsNull();
        AssertString(main.Item!.Definition.Type).IsEqual("Longsword");
        await runner.AwaitIdleFrame();
        AssertBool(GodotObject.IsInstanceValid(greatsword)).IsFalse();

        await runner.SimulateKeyPressed(Key.Key2).AwaitInputProcessed();
        var shieldStance = main.Item!;
        AssertObject(off.Item).IsEqual(shieldStance);
        var saved = PawnSnapshotSerializer.Deserialize(PawnSnapshotSerializer.Serialize(pawn.CaptureSnapshot()));
        AssertThat(saved.Equipment!.WeaponId).IsEqual(WeaponId.LongswordOakShield);
        AssertBool(pawn.UnequipWeapon()).IsTrue();
        AssertThat(pawn.EquippedWeaponId).IsEqual(WeaponId.None);
        AssertObject(pawn.EquippedDefinition).IsNull();
        AssertObject(main.Item).IsNull();
        AssertObject(off.Item).IsNull();
        AssertThat(pawn.WeaponKind).IsEqual(WeaponKind.Unarmed);
        AssertString(pawn.GetNode<AnimatedSprite2D>("AnimatedSprite2D").SpriteFrames.ResourcePath)
            .IsEqual("res://assets/sprites/character_sprite_frames.tres");
        var unarmedSnapshot = PawnSnapshotSerializer.Deserialize(PawnSnapshotSerializer.Serialize(pawn.CaptureSnapshot()));
        AssertThat(unarmedSnapshot.Equipment!.WeaponId).IsEqual(WeaponId.None);
        pawn.ApplySnapshot(saved);
        AssertBool(main.Item != shieldStance).IsTrue();
        AssertObject(off.Item).IsEqual(main.Item!);
        AssertThat(main.Item!.Definition.Id).IsEqual(WeaponId.LongswordOakShield);
        pawn.ApplySnapshot(unarmedSnapshot);
        AssertThat(pawn.EquippedWeaponId).IsEqual(WeaponId.None);
        AssertObject(pawn.EquippedDefinition).IsNull();
        AssertObject(main.Item).IsNull();
        AssertObject(off.Item).IsNull();
        AssertString(pawn.GetNode<AnimatedSprite2D>("AnimatedSprite2D").SpriteFrames.ResourcePath)
            .IsEqual("res://assets/sprites/character_sprite_frames.tres");
    }

    [TestCase(SpecScenes.Wolf)]
    [TestCase(SpecScenes.Spider)]
    [TestCase(SpecScenes.Zombie)]
    [TestCase(SpecScenes.Werewolf)]
    [TestCase(SpecScenes.Skeleton)]
    [TestCase(SpecScenes.BrownBear)]
    [TestCase("res://scenes/enemies/mage.tscn")]
    public async Task EnemyHasOnlyMainWeaponSlotAndRestoresEquippedOrEmptySnapshot(string path)
    {
        var runner = ISceneRunner.Load(path, autoFree: true);
        await runner.AwaitIdleFrame();
        var pawn = (Pawn)runner.Scene();
        var slot = (WeaponSlot)pawn.Equipment.Slots.Single();
        AssertString(slot.SlotName).IsEqual("main_weapon");
        AssertString(slot.DisplayName).IsEqual("Main Weapon");
        AssertThat(slot.Position).IsEqual(WeaponPosition.MAIN);
        AssertBool(slot.InitialWeapon != WeaponId.None).IsTrue();
        WeaponDefinition expectedDefinition = WeaponCatalog.Get(slot.InitialWeapon);
        AssertObject(slot.Item!.Definition).IsEqual(expectedDefinition);
        var equipped = PawnSnapshotSerializer.Deserialize(PawnSnapshotSerializer.Serialize(pawn.CaptureSnapshot()));
        AssertBool(pawn.UnequipWeapon()).IsTrue();
        var empty = PawnSnapshotSerializer.Deserialize(PawnSnapshotSerializer.Serialize(pawn.CaptureSnapshot()));
        AssertThat(empty.Equipment!.WeaponId).IsEqual(WeaponId.None);
        pawn.ApplySnapshot(equipped);
        AssertObject(slot.Item!.Definition).IsEqual(expectedDefinition);
        pawn.ApplySnapshot(empty);
        AssertObject(slot.Item).IsNull();
        AssertBool(pawn.CanAttack).IsFalse();
    }

    [TestCase]
    public async Task EnemyWithEmptyInitialWeaponSlotSpawnsUnarmedWithoutAttacking()
    {
        var runner = ISceneRunner.Load(SpecScenes.Hub, autoFree: true);
        await runner.AwaitIdleFrame();

        var wolf = GD.Load<PackedScene>(SpecScenes.Wolf).Instantiate<Pawn>();
        try
        {
            wolf.GetNode<EquipmentManager>("EquipmentManager").GetNode<WeaponSlot>("MainWeapon").InitialWeapon = WeaponId.None;
            runner.Scene().AddChild(wolf);
            await runner.AwaitIdleFrame();

            AssertThat(wolf.EquippedWeaponId).IsEqual(WeaponId.None);
            AssertObject(wolf.EquippedDefinition).IsNull();
            AssertObject(wolf.Equipment.Item).IsNull();
            AssertThat(wolf.WeaponKind).IsEqual(WeaponKind.Unarmed);
            AssertBool(wolf.CanAttack).IsFalse();
            AssertBool(wolf.TryTriggerAttack()).IsFalse();
        }
        finally
        {
            if (GodotObject.IsInstanceValid(wolf))
            {
                wolf.Free();
            }
        }
    }

    [TestCase]
    public async Task ApplyingSnapshotRequiresTreeMembershipAndInflatesMountedPawn()
    {
        var runner = ISceneRunner.Load(SpecScenes.Hub, autoFree: true);
        await runner.AwaitIdleFrame();
        var source = runner.Scene().GetNode<Pawn>(SceneNodeNames.Player);
        AssertBool(source.Equipment.Equip(WeaponId.Mace)).IsTrue();
        PawnSnapshot snapshot = source.CaptureSnapshot();
        var restored = GD.Load<PackedScene>(SpecScenes.Player).Instantiate<Pawn>();
        try
        {
            AssertThrown(() => restored.ApplySnapshot(snapshot)).IsInstanceOf<InvalidOperationException>();
            AssertObject(restored.Equipment.Item).IsNull();

            runner.Scene().AddChild(restored);
            restored.ApplySnapshot(snapshot);
            var mace = restored.Equipment.Item!;
            AssertString(mace.Definition.Type).IsEqual("Mace");
            AssertBool(ReferenceEquals(restored.EquippedWeapon, mace.Weapon)).IsTrue();
            AssertString(restored.GetNode<AnimatedSprite2D>("AnimatedSprite2D").SpriteFrames.ResourcePath)
                .IsEqual(mace.Definition.SpriteFramesPath);
        }
        finally
        {
            if (GodotObject.IsInstanceValid(restored))
            {
                restored.Free();
            }
        }
    }

    [TestCase]
    public async Task OffHandAndBothHandDefinitionsRequireMatchingSlots()
    {
        var playerRunner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        var wolfRunner = ISceneRunner.Load(SpecScenes.Wolf, autoFree: true);
        await wolfRunner.AwaitIdleFrame();
        var pawn = (Pawn)playerRunner.Scene();
        var wolf = (Pawn)wolfRunner.Scene();
        WeaponDefinition greatsword = WeaponCatalog.Get(WeaponId.Greatsword);
        var offHandDefinition = new WeaponDefinition(
            greatsword.Id,
            "Off Hand Test",
            greatsword.Type,
            greatsword.Kind,
            WeaponPosition.OFF,
            greatsword.CooldownSeconds,
            greatsword.EngagementRange,
            greatsword.PrimaryMoves,
            greatsword.SecondaryMoves,
            greatsword.SpriteFramesPath);

        AssertBool(pawn.EquipWeapon(offHandDefinition)).IsTrue();
        AssertObject(pawn.Equipment.GetNode<WeaponSlot>("Main").Item).IsNull();
        AssertObject(pawn.Equipment.GetNode<WeaponSlot>("Off").Item).IsEqual(pawn.Equipment.Item!);
        var bite = wolf.Equipment.Item!;
        AssertBool(wolf.EquipWeapon(offHandDefinition)).IsFalse();
        AssertBool(wolf.Equipment.Equip(WeaponId.Greatsword)).IsFalse();
        AssertObject(wolf.Equipment.Item).IsEqual(bite);
    }

    [TestCase]
    public async Task AttackAndRecoveryBlockBothEquipmentOperations()
    {
        var runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();
        var pawn = (Pawn)runner.Scene();
        await runner.SimulateKeyPressed(Key.Key4).AwaitInputProcessed();
        pawn.SetPhysicsProcess(false);
        var previous = pawn.Equipment.Item!;
        AssertBool(pawn.TryTriggerAttack()).IsTrue();
        AssertBool(pawn.Equipment.Equip(WeaponId.Axe)).IsFalse();
        AssertBool(pawn.UnequipWeapon()).IsFalse();

        pawn.Simulation.Step(default, previous.Weapon.PrimaryAttack!.DurationSeconds + 0.001);
        AssertBool(pawn.IsOnCooldown).IsTrue();
        AssertBool(pawn.Equipment.Equip(WeaponId.Axe)).IsFalse();
        AssertBool(pawn.UnequipWeapon()).IsFalse();
        AssertObject(pawn.Equipment.Item).IsEqual(previous);

        pawn.Simulation.Step(default, previous.Weapon.CooldownSeconds + 0.001);
        AssertBool(pawn.Equipment.Equip(WeaponId.Axe)).IsTrue();
        AssertString(pawn.Equipment.Item!.Definition.Type).IsEqual("Axe");
        AssertBool(pawn.UnequipWeapon()).IsTrue();
        var controller = (PlayerController)pawn.Controller!;
        AssertBool(controller.SelectSlot(controller.ActiveSlot)).IsTrue();
        AssertThat(pawn.WeaponKind).IsEqual(WeaponKind.Greatsword);
    }
}
