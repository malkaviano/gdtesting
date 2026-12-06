using Godot;
using GdUnit4;
using GdTesting.Scenes.Equipment;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Player;
using GdTesting.Scenes.Projectiles;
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
    public async Task IndependentMainAndOffHandSlotsComposeLoadoutPreserveNodesAndTranslateSprites()
    {
        var runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();
        var pawn = (Pawn)runner.Scene();
        var equipment = (HumanEquipment)pawn.Equipment;
        var sprite = pawn.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        WeaponSlot main = equipment.Main!;
        WeaponSlot off = equipment.Off!;
        EquipmentSlot[] expectedSlots =
        [
            main,
            off,
            equipment.Helmet!,
            equipment.Cuirass!,
            equipment.Greaves!,
            equipment.Boots!,
            equipment.Necklace!,
            equipment.Bracelet!,
            equipment.Ring1!,
            equipment.Ring2!,
        ];
        AssertInt(expectedSlots.Count(slot => slot is not null)).IsEqual(10);
        AssertBool(equipment.Slots.SequenceEqual(expectedSlots)).IsTrue();
        AssertBool(equipment.Unequip(WeaponPosition.BOTH)).IsTrue();
        AssertObject(main.Item).IsNull();
        AssertObject(off.Item).IsNull();
        AssertThat(pawn.WeaponKind).IsEqual(WeaponKind.Unarmed);

        // Two-handed weapon occupies both slots with one shared node instance.
        await runner.SimulateKeyPressed(Key.Key4).AwaitInputProcessed();
        EquippedWeapon greatsword = main.Item!;
        AssertObject(off.Item).IsEqual(greatsword);
        AssertObject(greatsword.GetParent()).IsEqual(main);
        AssertThat(equipment.MainWeaponId).IsEqual(WeaponId.Greatsword);
        AssertThat(equipment.OffHandWeaponId).IsEqual(WeaponId.None);
        AssertString(greatsword.Definition.Type).IsEqual("Greatsword");
        AssertString(greatsword.SceneFilePath).IsEqual(greatsword.Definition.ScenePath);
        AssertInt(equipment.Slots.Select(slot => slot.SlotName).Distinct().Count()).IsEqual(10);
        AssertInt(equipment.Slots.OfType<ArmorSlot>().Select(slot => slot.Position).Distinct().Count()).IsEqual(4);
        AssertInt(equipment.Slots.OfType<AccessorySlot>().Count(slot => slot.Position == AccessoryPosition.RING)).IsEqual(2);

        // Switching to bare Longsword clears Off and frees the replaced two-handed node.
        await runner.SimulateKeyPressed(Key.Key2).AwaitInputProcessed();
        EquippedWeapon longswordNode = main.Item!;
        AssertObject(off.Item).IsNull();
        AssertString(longswordNode.Definition.Type).IsEqual("Longsword");
        await runner.AwaitIdleFrame();
        AssertBool(GodotObject.IsInstanceValid(greatsword)).IsFalse();

        // Equipping OakShield into Off preserves MainItem node identity and translates to the combined sprite.
        await runner.SimulateKeyPressed(Key.Key2).AwaitInputProcessed();
        EquippedWeapon shieldNode = off.Item!;
        AssertBool(ReferenceEquals(main.Item, longswordNode)).IsTrue();
        AssertBool(!ReferenceEquals(shieldNode, longswordNode)).IsTrue();
        AssertObject(shieldNode.GetParent()).IsEqual(off);
        AssertThat(equipment.MainWeaponId).IsEqual(WeaponId.Longsword);
        AssertThat(equipment.OffHandWeaponId).IsEqual(WeaponId.OakShield);
        AssertString(sprite.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_1h_longsword_oak_shield_frames.tres");

        // Swapping Main to Axe while OakShield stays in Off keeps the shield node and translates to axe+oak_shield.
        AssertBool(equipment.Equip(WeaponId.Axe)).IsTrue();
        AssertBool(ReferenceEquals(off.Item, shieldNode)).IsTrue();
        AssertThat(equipment.MainWeaponId).IsEqual(WeaponId.Axe);
        AssertThat(equipment.OffHandWeaponId).IsEqual(WeaponId.OakShield);
        AssertString(sprite.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_1h_axe_oak_shield_frames.tres");

        // Snapshot round-trip preserves independent (Main, Off) pair with fresh nodes on restore.
        AssertBool(equipment.EquipLoadout(WeaponId.Longsword, WeaponId.OakShield)).IsTrue();
        var prevMain = main.Item!;
        var prevOff = off.Item!;
        var saved = PawnSnapshotSerializer.Deserialize(PawnSnapshotSerializer.Serialize(pawn.CaptureSnapshot()));
        AssertThat(saved.Equipment!.MainWeapon).IsEqual(WeaponId.Longsword);
        AssertThat(saved.Equipment.OffHandWeapon).IsEqual(WeaponId.OakShield);

        AssertBool(equipment.Unequip(WeaponPosition.OFF)).IsTrue();
        AssertThat(equipment.MainWeaponId).IsEqual(WeaponId.Longsword);
        AssertThat(equipment.OffHandWeaponId).IsEqual(WeaponId.None);
        AssertObject(main.Item).IsNotNull();
        AssertObject(off.Item).IsNull();
        AssertString(sprite.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_1h_longsword_frames.tres");

        AssertBool(equipment.Unequip(WeaponPosition.MAIN)).IsTrue();
        AssertThat(equipment.MainWeaponId).IsEqual(WeaponId.None);
        AssertThat(equipment.OffHandWeaponId).IsEqual(WeaponId.None);
        AssertObject(main.Item).IsNull();
        AssertObject(off.Item).IsNull();
        AssertThat(pawn.WeaponKind).IsEqual(WeaponKind.Unarmed);
        AssertString(sprite.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_sprite_frames.tres");
        var unarmedSnapshot = PawnSnapshotSerializer.Deserialize(PawnSnapshotSerializer.Serialize(pawn.CaptureSnapshot()));
        AssertThat(unarmedSnapshot.Equipment!.MainWeapon).IsEqual(WeaponId.None);
        AssertThat(unarmedSnapshot.Equipment.OffHandWeapon).IsEqual(WeaponId.None);

        pawn.ApplySnapshot(saved);
        AssertBool(!ReferenceEquals(main.Item, prevMain)).IsTrue();
        AssertBool(!ReferenceEquals(off.Item, prevOff)).IsTrue();
        AssertThat(main.Item!.Definition.Id).IsEqual(WeaponId.Longsword);
        AssertThat(off.Item!.Definition.Id).IsEqual(WeaponId.OakShield);
        AssertString(sprite.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_1h_longsword_oak_shield_frames.tres");

        pawn.ApplySnapshot(unarmedSnapshot);
        AssertThat(equipment.MainWeaponId).IsEqual(WeaponId.None);
        AssertThat(equipment.OffHandWeaponId).IsEqual(WeaponId.None);
        AssertObject(main.Item).IsNull();
        AssertObject(off.Item).IsNull();
        AssertString(sprite.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_sprite_frames.tres");
    }

    [TestCase]
    public async Task UnauthoredMainOffPairFallsBackToMainSpriteAndExecutesSecondaryMove()
    {
        var runner = ISceneRunner.Load(SpecScenes.Hub, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var sprite = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));

        var playerEquipment = (HumanEquipment)player.Equipment;
        AssertBool(playerEquipment.EquipLoadout(WeaponId.Axe, WeaponId.Dagger)).IsTrue();
        AssertThat(playerEquipment.MainWeaponId).IsEqual(WeaponId.Axe);
        AssertThat(playerEquipment.OffHandWeaponId).IsEqual(WeaponId.Dagger);
        AssertString(sprite.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_1h_axe_frames.tres");

        AssertBool(player.TryTriggerAttack(AttackInput.Secondary)).IsTrue();
        await runner.AwaitMillis(280);
        AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(1);
    }

    [TestCase(SpecScenes.Wolf)]
    [TestCase(SpecScenes.Spider)]
    [TestCase(SpecScenes.Zombie)]
    [TestCase(SpecScenes.Werewolf)]
    [TestCase(SpecScenes.Skeleton)]
    [TestCase(SpecScenes.BrownBear)]
    public async Task EnemyHasOnlyMainWeaponSlotAndRestoresEquippedOrEmptySnapshot(string path)
    {
        var runner = ISceneRunner.Load(path, autoFree: true);
        await runner.AwaitIdleFrame();
        var pawn = (Pawn)runner.Scene();
        var equipment = (MainWeaponEquipment)pawn.Equipment;
        var slot = (WeaponSlot)equipment.Slots.Single();
        AssertObject(slot).IsEqual(equipment.MainWeapon!);
        AssertString(slot.SlotName).IsEqual("main_weapon");
        AssertString(slot.DisplayName).IsEqual("Main Weapon");
        AssertThat(slot.Position).IsEqual(WeaponPosition.MAIN);
        AssertBool(slot.InitialWeapon != WeaponId.None).IsTrue();
        WeaponDefinition expectedDefinition = WeaponCatalog.Get(slot.InitialWeapon);
        AssertObject(slot.Item!.Definition).IsEqual(expectedDefinition);
        var equipped = PawnSnapshotSerializer.Deserialize(PawnSnapshotSerializer.Serialize(pawn.CaptureSnapshot()));
        AssertBool(equipment.Unequip()).IsTrue();
        var empty = PawnSnapshotSerializer.Deserialize(PawnSnapshotSerializer.Serialize(pawn.CaptureSnapshot()));
        AssertThat(empty.Equipment!.MainWeapon).IsEqual(WeaponId.None);
        AssertThrown(() => equipment.RestoreSnapshot(new EquipmentSnapshot(WeaponId.WolfBite, WeaponId.OakShield)))
            .IsInstanceOf<InvalidOperationException>();
        AssertThrown(() => equipment.RestoreSnapshot(new EquipmentSnapshot(WeaponId.Greatsword)))
            .IsInstanceOf<InvalidOperationException>();
        pawn.ApplySnapshot(equipped);
        AssertObject(slot.Item!.Definition).IsEqual(expectedDefinition);
        pawn.ApplySnapshot(empty);
        AssertObject(slot.Item).IsNull();
        AssertBool(pawn.CanAttack).IsFalse();
    }

    [TestCase]
    public async Task MageUsesHumanEquipmentWithStaffAndRestoresSnapshots()
    {
        var runner = ISceneRunner.Load("res://scenes/enemies/mage.tscn", autoFree: true);
        await runner.AwaitIdleFrame();
        var mage = (Pawn)runner.Scene();
        var equipment = (HumanEquipment)mage.Equipment;
        EquipmentSlot[] expectedSlots =
        [
            equipment.Main!,
            equipment.Off!,
            equipment.Helmet!,
            equipment.Cuirass!,
            equipment.Greaves!,
            equipment.Boots!,
            equipment.Necklace!,
            equipment.Bracelet!,
            equipment.Ring1!,
            equipment.Ring2!,
        ];
        AssertInt(expectedSlots.Count(slot => slot is not null)).IsEqual(10);
        AssertBool(equipment.Slots.SequenceEqual(expectedSlots)).IsTrue();
        AssertThat(equipment.Main!.InitialWeapon).IsEqual(WeaponId.MageStaff);
        AssertThat(equipment.MainWeaponId).IsEqual(WeaponId.MageStaff);
        AssertThat(equipment.OffHandWeaponId).IsEqual(WeaponId.None);
        AssertObject(equipment.MainItem).IsNotNull();
        AssertObject(equipment.OffHandItem).IsNull();

        AssertBool(equipment.Equip(WeaponId.OakShield)).IsTrue();
        AssertThat(equipment.MainWeaponId).IsEqual(WeaponId.MageStaff);
        AssertThat(equipment.OffHandWeaponId).IsEqual(WeaponId.OakShield);
        var armed = PawnSnapshotSerializer.Deserialize(PawnSnapshotSerializer.Serialize(mage.CaptureSnapshot()));

        AssertBool(equipment.Unequip(WeaponPosition.BOTH)).IsTrue();
        var empty = PawnSnapshotSerializer.Deserialize(PawnSnapshotSerializer.Serialize(mage.CaptureSnapshot()));
        AssertThat(empty.Equipment!.MainWeapon).IsEqual(WeaponId.None);
        AssertThat(empty.Equipment.OffHandWeapon).IsEqual(WeaponId.None);

        mage.ApplySnapshot(armed);
        AssertThat(equipment.MainWeaponId).IsEqual(WeaponId.MageStaff);
        AssertThat(equipment.OffHandWeaponId).IsEqual(WeaponId.OakShield);
        AssertBool(mage.CanAttack).IsTrue();

        mage.ApplySnapshot(empty);
        AssertObject(equipment.MainItem).IsNull();
        AssertObject(equipment.OffHandItem).IsNull();
        AssertBool(mage.CanAttack).IsFalse();
    }

    [TestCase]
    public async Task EnemyWithEmptyInitialWeaponSlotSpawnsUnarmedWithoutAttacking()
    {
        var runner = ISceneRunner.Load(SpecScenes.Hub, autoFree: true);
        await runner.AwaitIdleFrame();

        var wolf = GD.Load<PackedScene>(SpecScenes.Wolf).Instantiate<Pawn>();
        try
        {
            var wolfEquipment = wolf.GetNode<MainWeaponEquipment>("EquipmentManager");
            wolfEquipment.MainWeapon!.InitialWeapon = WeaponId.None;
            runner.Scene().AddChild(wolf);
            await runner.AwaitIdleFrame();

            AssertThat(wolfEquipment.MainWeaponId).IsEqual(WeaponId.None);
            AssertObject(wolfEquipment.MainDefinition).IsNull();
            AssertObject(wolfEquipment.MainItem).IsNull();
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
        AssertBool(((HumanEquipment)source.Equipment).EquipLoadout(WeaponId.Mace)).IsTrue();
        PawnSnapshot snapshot = source.CaptureSnapshot();
        var restored = GD.Load<PackedScene>(SpecScenes.Player).Instantiate<Pawn>();
        try
        {
            var restoredEquipment = (HumanEquipment)restored.Equipment;
            AssertThrown(() => restored.ApplySnapshot(snapshot)).IsInstanceOf<InvalidOperationException>();
            AssertObject(restoredEquipment.MainItem).IsNull();

            runner.Scene().AddChild(restored);
            restored.ApplySnapshot(snapshot);
            var mace = restoredEquipment.MainItem!;
            AssertString(mace.Definition.Type).IsEqual("Mace");
            AssertBool(ReferenceEquals(restoredEquipment.MainDefinition, mace.Definition)).IsTrue();
            AssertString(restored.GetNode<AnimatedSprite2D>("AnimatedSprite2D").SpriteFrames.ResourcePath)
                .IsEqual(mace.Definition.SpriteFramesPath!);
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
        var playerEquipment = (HumanEquipment)pawn.Equipment;
        var wolfEquipment = (MainWeaponEquipment)wolf.Equipment;

        AssertBool(playerEquipment.Unequip(WeaponPosition.BOTH)).IsTrue();
        AssertBool(playerEquipment.Equip(WeaponId.OakShield)).IsTrue();
        AssertObject(playerEquipment.Main!.Item).IsNull();
        AssertObject(playerEquipment.Off!.Item).IsEqual(playerEquipment.OffHandItem!);
        AssertBool(pawn.CanAttack).IsFalse();

        var bite = wolfEquipment.MainItem!;
        AssertBool(wolfEquipment.Equip(WeaponId.OakShield)).IsFalse();
        AssertBool(wolfEquipment.Equip(WeaponId.Greatsword)).IsFalse();
        AssertObject(wolfEquipment.MainItem).IsEqual(bite);
    }

    [TestCase]
    public async Task AttackAndRecoveryBlockBothEquipmentOperations()
    {
        var runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();
        var pawn = (Pawn)runner.Scene();
        var equipment = (HumanEquipment)pawn.Equipment;
        AssertBool(equipment.Unequip(WeaponPosition.BOTH)).IsTrue();
        await runner.SimulateKeyPressed(Key.Key4).AwaitInputProcessed();
        pawn.SetPhysicsProcess(false);
        var previous = equipment.MainItem!;
        AssertBool(pawn.TryTriggerAttack()).IsTrue();
        AssertBool(equipment.Equip(WeaponId.Axe)).IsFalse();
        AssertBool(equipment.Unequip(WeaponPosition.BOTH)).IsFalse();

        pawn.Simulation.Step(default, pawn.EquippedWeapon.PrimaryAttack!.DurationSeconds + 0.001);
        AssertBool(pawn.IsOnCooldown).IsTrue();
        AssertBool(equipment.Equip(WeaponId.Axe)).IsFalse();
        AssertBool(equipment.Unequip(WeaponPosition.BOTH)).IsFalse();
        AssertObject(equipment.MainItem).IsEqual(previous);

        pawn.Simulation.Step(default, pawn.EquippedWeapon.CooldownSeconds + 0.001);
        AssertBool(equipment.Equip(WeaponId.Axe)).IsTrue();
        AssertString(equipment.MainItem!.Definition.Type).IsEqual("Axe");
        AssertBool(equipment.Unequip(WeaponPosition.MAIN)).IsTrue();
        var controller = (PlayerController)pawn.Controller!;
        AssertBool(controller.SelectSlot(controller.ActiveSlot)).IsTrue();
        AssertThat(pawn.WeaponKind).IsEqual(WeaponKind.Greatsword);
    }

    [TestCase]
    public async Task SpecializedEquipmentManagersValidateExportedSlotsAndControllerCompatibility()
    {
        ISceneRunner wolfRunner = ISceneRunner.Load(SpecScenes.Wolf, autoFree: true);
        ISceneRunner playerRunner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await playerRunner.AwaitIdleFrame();

        var wolf = (Pawn)wolfRunner.Scene();
        var wolfEquipment = (MainWeaponEquipment)wolf.Equipment;
        AssertInt(wolfEquipment._GetConfigurationWarnings().Length).IsEqual(0);

        WeaponId originalWolfWeapon = wolfEquipment.MainWeapon!.InitialWeapon;
        wolfEquipment.MainWeapon.InitialWeapon = WeaponId.Greatsword;
        AssertInt(wolfEquipment._GetConfigurationWarnings().Length).IsEqual(1);
        wolfEquipment.MainWeapon.InitialWeapon = originalWolfWeapon;

        WeaponSlot? originalSlot = wolfEquipment.MainWeapon;
        wolfEquipment.MainWeapon = null;
        AssertInt(wolfEquipment._GetConfigurationWarnings().Length).IsEqual(1);
        wolfEquipment.MainWeapon = originalSlot;
        AssertInt(wolfEquipment._GetConfigurationWarnings().Length).IsEqual(0);

        var player = (Pawn)playerRunner.Scene();
        var playerEquipment = (HumanEquipment)player.Equipment;
        WeaponId originalPlayerMain = playerEquipment.Main!.InitialWeapon;
        WeaponId originalPlayerOff = playerEquipment.Off!.InitialWeapon;
        playerEquipment.Main.InitialWeapon = WeaponId.None;
        playerEquipment.Off.InitialWeapon = WeaponId.None;
        AssertInt(playerEquipment._GetConfigurationWarnings().Length).IsEqual(0);

        playerEquipment.Off.InitialWeapon = WeaponId.Longsword;
        AssertInt(playerEquipment._GetConfigurationWarnings().Length).IsEqual(1);
        playerEquipment.Off.InitialWeapon = WeaponId.None;

        WeaponSlot? originalOff = playerEquipment.Off;
        playerEquipment.Off = null;
        AssertInt(playerEquipment._GetConfigurationWarnings().Length).IsEqual(1);
        playerEquipment.Off = originalOff;
        AssertInt(playerEquipment._GetConfigurationWarnings().Length).IsEqual(0);
        playerEquipment.Main.InitialWeapon = originalPlayerMain;
        playerEquipment.Off.InitialWeapon = originalPlayerOff;

        var mismatchedController = new PlayerController();
        try
        {
            AssertThrown(() => mismatchedController.Attach(wolf)).IsInstanceOf<InvalidOperationException>();
        }
        finally
        {
            mismatchedController.Free();
        }
    }
}
