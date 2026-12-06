using Godot;
using GdUnit4;
using GdTesting.Scenes.Equipment;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Player;
using GdTesting.Scenes.Weapons;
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
        AssertString(greatsword.SceneFilePath).IsEqual(greatsword.Definition.Scene);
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
        AssertString(saved.Equipment!.ProfilePath!).IsEqual("res://resources/weapons/longsword_1h_oak_shield.json");
        AssertBool(pawn.UnequipWeapon()).IsTrue();
        AssertObject(pawn.EquippedProfile).IsNull();
        AssertObject(main.Item).IsNull();
        AssertObject(off.Item).IsNull();
        AssertThat(pawn.WeaponKind).IsEqual(WeaponKind.Unarmed);
        AssertString(pawn.GetNode<AnimatedSprite2D>("AnimatedSprite2D").SpriteFrames.ResourcePath)
            .IsEqual("res://assets/sprites/character_sprite_frames.tres");
        var unarmedSnapshot = PawnSnapshotSerializer.Deserialize(PawnSnapshotSerializer.Serialize(pawn.CaptureSnapshot()));
        AssertObject(unarmedSnapshot.Equipment!.ProfilePath).IsNull();
        pawn.ApplySnapshot(saved);
        AssertBool(main.Item != shieldStance).IsTrue();
        AssertObject(off.Item).IsEqual(main.Item!);
        AssertString(main.Item!.Profile.ResourcePath).IsEqual("res://assets/weapons/longsword_1h_oak_shield.tres");
        pawn.ApplySnapshot(unarmedSnapshot);
        AssertObject(pawn.EquippedProfile).IsNull();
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
        AssertObject(slot.InitialWeapon).IsNotNull();
        WeaponProfile expectedProfile = WeaponDefinition.LoadProfile(slot.InitialWeapon!);
        AssertObject(slot.Item!.Profile).IsEqual(expectedProfile);
        var equipped = PawnSnapshotSerializer.Deserialize(PawnSnapshotSerializer.Serialize(pawn.CaptureSnapshot()));
        AssertBool(pawn.UnequipWeapon()).IsTrue();
        var empty = PawnSnapshotSerializer.Deserialize(PawnSnapshotSerializer.Serialize(pawn.CaptureSnapshot()));
        AssertObject(empty.Equipment!.ProfilePath).IsNull();
        pawn.ApplySnapshot(equipped);
        AssertObject(slot.Item!.Profile).IsEqual(expectedProfile);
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
            wolf.GetNode<EquipmentManager>("EquipmentManager").GetNode<WeaponSlot>("MainWeapon").InitialWeapon = null;
            runner.Scene().AddChild(wolf);
            await runner.AwaitIdleFrame();

            AssertObject(wolf.EquippedProfile).IsNull();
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
        AssertBool(source.Equipment.Equip(GD.Load<Json>("res://resources/weapons/mace_1h.json"))).IsTrue();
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
                .IsEqual(mace.Profile.Frames!.ResourcePath);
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
        var offHandProfile = (WeaponProfile)GD.Load<WeaponProfile>("res://assets/weapons/greatsword_2h.tres").Duplicate();
        var json = new Json();
        var data = offHandProfile.EquipmentDefinition!.Data.AsGodotDictionary().Duplicate();
        data["Position"] = "OFF";
        json.Data = data;
        offHandProfile.EquipmentDefinition = json;

        AssertBool(pawn.EquipWeapon(offHandProfile)).IsTrue();
        AssertObject(pawn.Equipment.GetNode<WeaponSlot>("Main").Item).IsNull();
        AssertObject(pawn.Equipment.GetNode<WeaponSlot>("Off").Item).IsEqual(pawn.Equipment.Item!);
        var bite = wolf.Equipment.Item!;
        AssertBool(wolf.EquipWeapon(offHandProfile)).IsFalse();
        AssertBool(wolf.Equipment.Equip(GD.Load<Json>("res://resources/weapons/greatsword_2h.json"))).IsFalse();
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
        var axe = GD.Load<Json>("res://resources/weapons/axe_1h.json");
        AssertBool(pawn.TryTriggerAttack()).IsTrue();
        AssertBool(pawn.Equipment.Equip(axe)).IsFalse();
        AssertBool(pawn.UnequipWeapon()).IsFalse();

        pawn.Simulation.Step(default, previous.Weapon.PrimaryAttack!.DurationSeconds + 0.001);
        AssertBool(pawn.IsOnCooldown).IsTrue();
        AssertBool(pawn.Equipment.Equip(axe)).IsFalse();
        AssertBool(pawn.UnequipWeapon()).IsFalse();
        AssertObject(pawn.Equipment.Item).IsEqual(previous);

        pawn.Simulation.Step(default, previous.Weapon.CooldownSeconds + 0.001);
        AssertBool(pawn.Equipment.Equip(axe)).IsTrue();
        AssertString(pawn.Equipment.Item!.Definition.Type).IsEqual("Axe");
        AssertBool(pawn.UnequipWeapon()).IsTrue();
        var controller = (PlayerController)pawn.Controller!;
        AssertBool(controller.SelectSlot(controller.ActiveSlot)).IsTrue();
        AssertThat(pawn.WeaponKind).IsEqual(WeaponKind.Greatsword2H);
    }
}
