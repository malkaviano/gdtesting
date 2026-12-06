using System;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Debug;
using GdTesting.Scenes.Equipment;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Persistence;
using GdTesting.Simulation.Weapons;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class BodyArmorSpec
{
    [TestCase(ArmorId.LeatherArmor, 128, 32, 7, 1)]
    [TestCase(ArmorId.PlateArmor, 128, 32, 7, 1)]
    [TestCase(ArmorId.LeatherPants, 4, 5, 0, 0)]
    [TestCase(ArmorId.PlatePants, 4, 5, 0, 0)]
    public void RegisteredBodyArmorTexturesMatchExpectedDimensions(
        ArmorId armorId,
        int expectedWidth,
        int expectedHeight,
        int expectedPaletteWidth,
        int expectedPaletteHeight)
    {
        ArmorDefinition def = ArmorCatalog.Get(armorId);
        var overlayTex = ResourceLoader.Load<Texture2D>(def.OverlayTexturePath);
        AssertObject(overlayTex).IsNotNull();
        AssertInt(overlayTex!.GetWidth()).IsEqual(expectedWidth);
        AssertInt(overlayTex.GetHeight()).IsEqual(expectedHeight);

        if (expectedPaletteWidth > 0)
        {
            AssertString(def.PaletteTexturePath ?? string.Empty).IsNotEmpty();
            var paletteTex = ResourceLoader.Load<Texture2D>(def.PaletteTexturePath!);
            AssertObject(paletteTex).IsNotNull();
            AssertInt(paletteTex!.GetWidth()).IsEqual(expectedPaletteWidth);
            AssertInt(paletteTex.GetHeight()).IsEqual(expectedPaletteHeight);
        }
        else
        {
            AssertObject(def.PaletteTexturePath).IsNull();
        }
    }

    [TestCase]
    public async Task PressingCAndPCyclesCuirassAndPantsPermutationsIndependentlyAndRespectsCooldownLock()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();

        var player = (Pawn)runner.Scene();
        var equipment = (HumanEquipment)player.Equipment;
        var anim = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        var helmetOverlay = anim.GetNode<HelmetOverlay>(nameof(HelmetOverlay));
        var bodyOverlay = anim.GetNode<BodyArmorOverlay>(nameof(BodyArmorOverlay));

        AssertThat(equipment.CuirassId).IsEqual(ArmorId.None);
        AssertThat(equipment.GreavesId).IsEqual(ArmorId.None);
        AssertBool(bodyOverlay.HasBodyArmor).IsFalse();
        AssertObject(anim.Material).IsNull();

        // Equip Cap (H x2) + LeatherArmor (C x1) + PlatePants (P x2) as an arbitrary permutation.
        await runner.SimulateKeyPressed(Key.H).AwaitInputProcessed();
        await runner.SimulateKeyPressed(Key.H).AwaitInputProcessed();
        await runner.SimulateKeyPressed(Key.C).AwaitInputProcessed();
        await runner.SimulateKeyPressed(Key.P).AwaitInputProcessed();
        await runner.SimulateKeyPressed(Key.P).AwaitInputProcessed();

        EquippedArmor leatherArmorNode = equipment.CuirassItem!;
        EquippedArmor platePantsNode = equipment.GreavesItem!;
        AssertThat(equipment.HelmetId).IsEqual(ArmorId.Cap);
        AssertThat(equipment.CuirassId).IsEqual(ArmorId.LeatherArmor);
        AssertThat(equipment.GreavesId).IsEqual(ArmorId.PlatePants);
        AssertObject(leatherArmorNode.GetParent()).IsEqual(equipment.Cuirass!);
        AssertObject(platePantsNode.GetParent()).IsEqual(equipment.Greaves!);
        AssertBool(helmetOverlay.Visible).IsTrue();
        AssertBool(bodyOverlay.HasBodyArmor).IsTrue();

        var mat = anim.Material as ShaderMaterial;
        AssertObject(mat).IsNotNull();
        AssertBool(mat!.GetShaderParameter("cuirass_enabled").AsBool()).IsTrue();
        AssertBool(mat.GetShaderParameter("sleeve_lut_enabled").AsBool()).IsTrue();
        AssertBool(mat.GetShaderParameter("pants_enabled").AsBool()).IsTrue();

        // Cycle C -> PlateArmor and verify previous node retired cleanly without altering Helmet or Greaves.
        await runner.SimulateKeyPressed(Key.C).AwaitInputProcessed();
        AssertThat(equipment.CuirassId).IsEqual(ArmorId.PlateArmor);
        AssertThat(equipment.HelmetId).IsEqual(ArmorId.Cap);
        AssertThat(equipment.GreavesId).IsEqual(ArmorId.PlatePants);
        await runner.AwaitIdleFrame();
        AssertBool(GodotObject.IsInstanceValid(leatherArmorNode)).IsFalse();

        // Cooldown lock prevents C and P armor swaps while attacking or recovering.
        AssertBool(player.TryTriggerAttack()).IsTrue();
        await runner.SimulateKeyPressed(Key.C).AwaitInputProcessed();
        await runner.SimulateKeyPressed(Key.P).AwaitInputProcessed();
        AssertThat(equipment.CuirassId).IsEqual(ArmorId.PlateArmor);
        AssertThat(equipment.GreavesId).IsEqual(ArmorId.PlatePants);

        await runner.AwaitMillis(550);
        AssertBool(player.CanChangeWeapon).IsTrue();

        // Unequip both C and P via cycling back to None -> ShaderMaterial clears off AnimatedSprite2D.
        await runner.SimulateKeyPressed(Key.C).AwaitInputProcessed();
        await runner.SimulateKeyPressed(Key.P).AwaitInputProcessed();
        AssertThat(equipment.CuirassId).IsEqual(ArmorId.None);
        AssertThat(equipment.GreavesId).IsEqual(ArmorId.None);
        AssertThat(equipment.HelmetId).IsEqual(ArmorId.Cap);
        AssertObject(equipment.CuirassItem).IsNull();
        AssertObject(equipment.GreavesItem).IsNull();
        AssertBool(bodyOverlay.HasBodyArmor).IsFalse();
        AssertObject(anim.Material).IsNull();
    }

    [TestCase]
    public async Task BodyArmorOverlayTracksFrameRegionWalkBobAndCombatRotationsAcrossWeapons()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();

        var player = (Pawn)runner.Scene();
        var equipment = (HumanEquipment)player.Equipment;
        var anim = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        var bodyOverlay = anim.GetNode<BodyArmorOverlay>(nameof(BodyArmorOverlay));

        AssertBool(equipment.EquipArmor(ArmorId.LeatherArmor)).IsTrue();
        AssertBool(equipment.EquipArmor(ArmorId.LeatherPants)).IsTrue();

        // Unarmed 32x32 walk_down frame 0 has bob y = -1.
        AssertBool(equipment.Unequip(WeaponPosition.BOTH)).IsTrue();
        anim.Animation = "walk_down";
        anim.Frame = 0;
        bodyOverlay.SyncPose(FacingDirection.Down, player.WeaponKind);
        var mat = (ShaderMaterial)anim.Material!;
        AssertThat(mat.GetShaderParameter("frame_region").AsRect2().Size).IsEqual(new Vector2(32, 32));
        AssertInt(mat.GetShaderParameter("torso_facing").AsInt32()).IsEqual((int)FacingDirection.Down);
        AssertThat(mat.GetShaderParameter("torso_offset").AsVector2()).IsEqual(new Vector2(0, -1));

        // Crossbow 64x64 backstep_shot frame 1.
        AssertBool(equipment.EquipLoadout(WeaponId.Crossbow)).IsTrue();
        anim.Animation = "backstep_shot_left";
        anim.Frame = 1;
        bodyOverlay.SyncPose(FacingDirection.Left, player.WeaponKind);
        AssertThat(mat.GetShaderParameter("frame_region").AsRect2().Size).IsEqual(new Vector2(64, 64));
        AssertInt(mat.GetShaderParameter("torso_facing").AsInt32()).IsEqual((int)FacingDirection.Left);
        AssertThat(mat.GetShaderParameter("torso_offset").AsVector2()).IsEqual(new Vector2(2, 4));

        // Greatsword whirlwind_down frame 2 rotates facing to Up with offset (0, 1).
        AssertBool(equipment.EquipLoadout(WeaponId.Greatsword)).IsTrue();
        anim.Animation = "whirlwind_down";
        anim.Frame = 2;
        bodyOverlay.SyncPose(FacingDirection.Down, player.WeaponKind);
        AssertInt(mat.GetShaderParameter("torso_facing").AsInt32()).IsEqual((int)FacingDirection.Up);
        AssertThat(mat.GetShaderParameter("torso_offset").AsVector2()).IsEqual(new Vector2(0, 1));
    }

    [TestCase]
    public async Task SnapshotPreservesFullArmorPermutationAndRejectsBodyArmorOnMainWeaponEquipment()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();

        var source = (Pawn)runner.Scene();
        var sourceEquipment = (HumanEquipment)source.Equipment;
        AssertBool(sourceEquipment.EquipArmor(ArmorId.FullHelm)).IsTrue();
        AssertBool(sourceEquipment.EquipArmor(ArmorId.LeatherArmor)).IsTrue();
        AssertBool(sourceEquipment.EquipArmor(ArmorId.PlatePants)).IsTrue();

        PawnSnapshot saved = PawnSnapshotSerializer.Deserialize(PawnSnapshotSerializer.Serialize(source.CaptureSnapshot()));
        AssertThat(saved.Equipment!.Helmet).IsEqual(ArmorId.FullHelm);
        AssertThat(saved.Equipment.Cuirass).IsEqual(ArmorId.LeatherArmor);
        AssertThat(saved.Equipment.Greaves).IsEqual(ArmorId.PlatePants);

        ISceneRunner destRunner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await destRunner.AwaitIdleFrame();
        var dest = (Pawn)destRunner.Scene();
        var destEquipment = (HumanEquipment)dest.Equipment;
        var destAnim = dest.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        var destBodyOverlay = destAnim.GetNode<BodyArmorOverlay>(nameof(BodyArmorOverlay));

        dest.ApplySnapshot(saved);
        AssertThat(destEquipment.HelmetId).IsEqual(ArmorId.FullHelm);
        AssertThat(destEquipment.CuirassId).IsEqual(ArmorId.LeatherArmor);
        AssertThat(destEquipment.GreavesId).IsEqual(ArmorId.PlatePants);
        AssertThat(destBodyOverlay.CuirassId).IsEqual(ArmorId.LeatherArmor);
        AssertThat(destBodyOverlay.GreavesId).IsEqual(ArmorId.PlatePants);
        AssertObject(destAnim.Material).IsNotNull();

        ISceneRunner wolfRunner = ISceneRunner.Load(SpecScenes.Wolf, autoFree: true);
        await wolfRunner.AwaitIdleFrame();
        var wolf = (Pawn)wolfRunner.Scene();
        var wolfSnapshot = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            wolf.Id,
            new HealthSnapshot(wolf.MaxHealth, wolf.MaxHealth),
            FacingDirection.Right,
            0.0,
            new EquipmentSnapshot(WeaponId.WolfBite, WeaponId.None, ArmorId.None, ArmorId.LeatherArmor, ArmorId.None));
        AssertThrown(() => wolf.Equipment.RestoreSnapshot(wolfSnapshot.Equipment)).IsInstanceOf<InvalidOperationException>();
    }

    [TestCase]
    public async Task PawnPreviewUpdatesBodyArmorOverlayWhenInitialArmorChanges()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();

        var player = (Pawn)runner.Scene();
        var equipment = (HumanEquipment)player.Equipment;
        var preview = player.GetNode<PawnPreview>(nameof(PawnPreview));
        var anim = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        var bodyOverlay = anim.GetNode<BodyArmorOverlay>(nameof(BodyArmorOverlay));

        equipment.Cuirass!.InitialArmor = ArmorId.PlateArmor;
        equipment.Greaves!.InitialArmor = ArmorId.LeatherPants;
        AssertBool(preview.SyncFromPawn()).IsTrue();
        AssertBool(bodyOverlay.HasBodyArmor).IsTrue();
        AssertThat(bodyOverlay.CuirassId).IsEqual(ArmorId.PlateArmor);
        AssertThat(bodyOverlay.GreavesId).IsEqual(ArmorId.LeatherPants);
        AssertObject(anim.Material).IsNotNull();

        equipment.Cuirass.InitialArmor = ArmorId.None;
        equipment.Greaves.InitialArmor = ArmorId.None;
        AssertBool(preview.SyncFromPawn()).IsTrue();
        AssertBool(bodyOverlay.HasBodyArmor).IsFalse();
        AssertObject(anim.Material).IsNull();
    }
}
