using System;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Debug;
using GdTesting.Scenes.Equipment;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Player;
using GdTesting.Scenes.World;
using GdTesting.Simulation;
using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Persistence;
using GdTesting.Simulation.Weapons;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class HelmetArmorSpec
{
    [TestCase(ArmorId.Hood)]
    [TestCase(ArmorId.Cap)]
    [TestCase(ArmorId.FullHelm)]
    public void AllRegisteredHelmetOverlayTexturesHaveFourFrames(ArmorId armorId)
    {
        ArmorDefinition def = ArmorCatalog.Get(armorId);
        var texture = ResourceLoader.Load<Texture2D>(def.OverlayTexturePath);
        AssertObject(texture).IsNotNull();
        AssertInt(texture!.GetWidth()).IsEqual(128);
        AssertInt(texture.GetHeight()).IsEqual(32);
    }

    [TestCase]
    public async Task PressingHCyclesHelmetsMountsNodesUpdatesOverlayAndRespectsCooldownLock()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();

        var player = (Pawn)runner.Scene();
        var equipment = (HumanEquipment)player.Equipment;
        var anim = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        var overlay = anim.GetNode<HelmetOverlay>(nameof(HelmetOverlay));

        AssertThat(equipment.HelmetId).IsEqual(ArmorId.None);
        AssertObject(equipment.HelmetItem).IsNull();
        AssertBool(overlay.Visible).IsFalse();

        // Cycle None -> Hood -> Cap -> FullHelm -> None.
        await runner.SimulateKeyPressed(Key.H).AwaitInputProcessed();
        EquippedArmor hoodNode = equipment.HelmetItem!;
        AssertThat(equipment.HelmetId).IsEqual(ArmorId.Hood);
        AssertObject(hoodNode.GetParent()).IsEqual(equipment.Helmet!);
        AssertBool(overlay.Visible).IsTrue();
        AssertThat(overlay.HelmetId).IsEqual(ArmorId.Hood);
        AssertString(overlay.Texture!.ResourcePath).IsEqual(ArmorCatalog.Get(ArmorId.Hood).OverlayTexturePath);
        AssertInt(overlay.Frame).IsEqual((int)FacingDirection.Right);
        AssertThat(overlay.Position).IsEqual(anim.Offset);

        await runner.SimulateKeyPressed(Key.H).AwaitInputProcessed();
        AssertThat(equipment.HelmetId).IsEqual(ArmorId.Cap);
        AssertString(overlay.Texture!.ResourcePath).IsEqual(ArmorCatalog.Get(ArmorId.Cap).OverlayTexturePath);
        await runner.AwaitIdleFrame();
        AssertBool(GodotObject.IsInstanceValid(hoodNode)).IsFalse();

        await runner.SimulateKeyPressed(Key.H).AwaitInputProcessed();
        AssertThat(equipment.HelmetId).IsEqual(ArmorId.FullHelm);
        AssertString(overlay.Texture!.ResourcePath).IsEqual(ArmorCatalog.Get(ArmorId.FullHelm).OverlayTexturePath);

        // Lock helmet swaps while an attack or post-attack cooldown is active.
        AssertBool(player.TryTriggerAttack()).IsTrue();
        await runner.SimulateKeyPressed(Key.H).AwaitInputProcessed();
        AssertThat(equipment.HelmetId).IsEqual(ArmorId.FullHelm);

        await runner.AwaitMillis(550);
        AssertBool(player.CanChangeWeapon).IsTrue();

        await runner.SimulateKeyPressed(Key.H).AwaitInputProcessed();
        AssertThat(equipment.HelmetId).IsEqual(ArmorId.None);
        AssertObject(equipment.HelmetItem).IsNull();
        AssertBool(overlay.Visible).IsFalse();
    }

    [TestCase]
    public async Task HelmetOverlayTracksWalkBobAttackOffsetsWhirlwindSpinAndHitFlash()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();

        var player = (Pawn)runner.Scene();
        var equipment = (HumanEquipment)player.Equipment;
        var anim = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        var overlay = anim.GetNode<HelmetOverlay>(nameof(HelmetOverlay));

        AssertBool(equipment.EquipArmor(ArmorId.FullHelm)).IsTrue();

        // Walk bob: frames 0 & 2 drop 1 px (-1), frames 1 & 3 are neutral (0).
        anim.Animation = "walk_down";
        anim.Frame = 0;
        overlay.SyncPose(FacingDirection.Down, player.WeaponKind);
        AssertInt(overlay.Frame).IsEqual((int)FacingDirection.Down);
        AssertThat(overlay.Position).IsEqual(anim.Offset + new Vector2(0, -1));

        anim.Frame = 1;
        overlay.SyncPose(FacingDirection.Down, player.WeaponKind);
        AssertThat(overlay.Position).IsEqual(anim.Offset);

        // Armed slash head offset & Greatsword whirlwind facing spin.
        AssertBool(equipment.EquipLoadout(WeaponId.Longsword)).IsTrue();
        anim.Animation = "attack_left";
        anim.Frame = 1;
        overlay.SyncPose(FacingDirection.Left, player.WeaponKind);
        AssertInt(overlay.Frame).IsEqual((int)FacingDirection.Left);
        AssertThat(overlay.Position).IsEqual(anim.Offset + new Vector2(-3, 1));

        AssertBool(equipment.EquipLoadout(WeaponId.Greatsword)).IsTrue();
        anim.Animation = "whirlwind_down";
        anim.Frame = 2;
        overlay.SyncPose(FacingDirection.Down, player.WeaponKind);
        AssertInt(overlay.Frame).IsEqual((int)FacingDirection.Up);
        AssertThat(overlay.Position).IsEqual(anim.Offset + new Vector2(0, 1));

        // Hit flash propagates anim.SelfModulate onto HelmetOverlay.
        GameMaster.Instance.ApplyHit(new HitInfo(player, player, 1, Vector2.Zero));
        await runner.AwaitIdleFrame();
        AssertBool(overlay.SelfModulate != Colors.White).IsTrue();
    }

    [TestCase]
    public async Task SnapshotPreservesHelmetAcrossRestoreAndRejectsHelmetOnMainWeaponEquipment()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();

        var source = (Pawn)runner.Scene();
        var sourceEquipment = (HumanEquipment)source.Equipment;
        AssertBool(sourceEquipment.EquipArmor(ArmorId.Hood)).IsTrue();
        EquippedArmor sourceItem = sourceEquipment.HelmetItem!;
        PawnSnapshot saved = PawnSnapshotSerializer.Deserialize(PawnSnapshotSerializer.Serialize(source.CaptureSnapshot()));
        AssertThat(saved.Equipment!.Helmet).IsEqual(ArmorId.Hood);

        ISceneRunner destRunner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await destRunner.AwaitIdleFrame();
        var dest = (Pawn)destRunner.Scene();
        var destEquipment = (HumanEquipment)dest.Equipment;
        var destOverlay = dest.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D)).GetNode<HelmetOverlay>(nameof(HelmetOverlay));

        dest.ApplySnapshot(saved);
        AssertThat(destEquipment.HelmetId).IsEqual(ArmorId.Hood);
        AssertObject(destEquipment.HelmetItem).IsNotNull();
        AssertBool(!ReferenceEquals(destEquipment.HelmetItem, sourceItem)).IsTrue();
        AssertBool(destOverlay.Visible).IsTrue();
        AssertThat(destOverlay.HelmetId).IsEqual(ArmorId.Hood);

        ISceneRunner wolfRunner = ISceneRunner.Load(SpecScenes.Wolf, autoFree: true);
        await wolfRunner.AwaitIdleFrame();
        var wolf = (Pawn)wolfRunner.Scene();
        var wolfSnapshot = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            wolf.Id,
            new HealthSnapshot(wolf.MaxHealth, wolf.MaxHealth),
            FacingDirection.Right,
            0.0,
            new EquipmentSnapshot(WeaponId.WolfBite, WeaponId.None, ArmorId.Cap));
        AssertThrown(() => wolf.Equipment.RestoreSnapshot(wolfSnapshot.Equipment)).IsInstanceOf<InvalidOperationException>();
    }

    [TestCase]
    public async Task PawnPreviewUpdatesHelmetOverlayWhenInitialArmorChanges()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();

        var player = (Pawn)runner.Scene();
        var equipment = (HumanEquipment)player.Equipment;
        var preview = player.GetNode<PawnPreview>(nameof(PawnPreview));
        var overlay = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D)).GetNode<HelmetOverlay>(nameof(HelmetOverlay));

        equipment.Helmet!.InitialArmor = ArmorId.Cap;
        AssertBool(preview.SyncFromPawn()).IsTrue();
        AssertBool(overlay.Visible).IsTrue();
        AssertThat(overlay.HelmetId).IsEqual(ArmorId.Cap);
        AssertInt(overlay.Frame).IsEqual((int)preview.Facing);

        preview.ApplyIdlePose(FacingDirection.Left);
        AssertInt(overlay.Frame).IsEqual((int)FacingDirection.Left);

        equipment.Helmet.InitialArmor = ArmorId.None;
        AssertBool(preview.SyncFromPawn()).IsTrue();
        AssertBool(overlay.Visible).IsFalse();
    }
}
