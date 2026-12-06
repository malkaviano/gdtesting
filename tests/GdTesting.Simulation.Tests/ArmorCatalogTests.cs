using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Weapons;
using Xunit;

namespace GdTesting.Simulation.Tests;

public sealed class ArmorCatalogTests
{
    [Fact]
    public void CatalogDefinesAllThreeHelmetsWithValidPaths()
    {
        Assert.Equal(3, ArmorCatalog.All.Count);
        Assert.Equal(3, ArmorCatalog.ForPosition(ArmorPosition.HELMET).Count);
        Assert.Empty(ArmorCatalog.ForPosition(ArmorPosition.CUIRASS));

        Assert.Equal("Cloth Hood", ArmorCatalog.Get(ArmorId.Hood).Name);
        Assert.Equal("res://assets/sprites/helmet_hood_32x32.png", ArmorCatalog.Get(ArmorId.Hood).OverlayTexturePath);
        Assert.Equal("Leather Cap", ArmorCatalog.Get(ArmorId.Cap).Name);
        Assert.Equal("res://assets/sprites/helmet_cap_32x32.png", ArmorCatalog.Get(ArmorId.Cap).OverlayTexturePath);
        Assert.Equal("Full Helm", ArmorCatalog.Get(ArmorId.FullHelm).Name);
        Assert.Equal("res://assets/sprites/helmet_full_32x32.png", ArmorCatalog.Get(ArmorId.FullHelm).OverlayTexturePath);

        Assert.False(ArmorCatalog.TryGet(ArmorId.None, out ArmorDefinition? missing));
        Assert.Null(missing);
        Assert.Throws<ArgumentOutOfRangeException>(() => ArmorCatalog.Get(ArmorId.None));
        Assert.Throws<ArgumentOutOfRangeException>(() => ArmorCatalog.Get((ArmorId)999));
    }

    [Fact]
    public void ArmorLoadoutUpdatesIndividualSlotPositionsImmutably()
    {
        ArmorLoadout loadout = ArmorLoadout.Empty.With(ArmorPosition.HELMET, ArmorId.FullHelm);
        Assert.Equal(ArmorId.FullHelm, loadout.Get(ArmorPosition.HELMET));
        Assert.Equal(ArmorId.None, loadout.Get(ArmorPosition.CUIRASS));
        Assert.Equal(ArmorId.None, ArmorLoadout.Empty.Helmet);
    }

    [Fact]
    public void PlayerHeadAnchorsMatchIdleWalkBobAndAttackAnimations()
    {
        Assert.Equal(new HeadPose(FacingDirection.Right, 0, 0), PlayerHeadAnchors.Resolve("idle_right", 0, WeaponKind.Longsword, FacingDirection.Down));

        Assert.Equal(new HeadPose(FacingDirection.Down, 0, -1), PlayerHeadAnchors.Resolve("walk_down", 0, WeaponKind.Unarmed, FacingDirection.Down));
        Assert.Equal(new HeadPose(FacingDirection.Down, 0, 0), PlayerHeadAnchors.Resolve("walk_down", 1, WeaponKind.Unarmed, FacingDirection.Down));
        Assert.Equal(new HeadPose(FacingDirection.Down, 0, -1), PlayerHeadAnchors.Resolve("walk_down", 2, WeaponKind.Unarmed, FacingDirection.Down));
        Assert.Equal(new HeadPose(FacingDirection.Down, 0, 0), PlayerHeadAnchors.Resolve("walk_down", 3, WeaponKind.Unarmed, FacingDirection.Down));

        // 1H slash vs 2H heavy slash vs Crossbow attack tracks.
        Assert.Equal(new HeadPose(FacingDirection.Left, -3, 1), PlayerHeadAnchors.Resolve("attack_left", 1, WeaponKind.Longsword, FacingDirection.Left));
        Assert.Equal(new HeadPose(FacingDirection.Right, 3, 1), PlayerHeadAnchors.Resolve("attack_right", 2, WeaponKind.Greatsword, FacingDirection.Right));
        Assert.Equal(new HeadPose(FacingDirection.Left, 2, 0), PlayerHeadAnchors.Resolve("attack_left", 1, WeaponKind.Crossbow, FacingDirection.Left));

        // Other combat clips.
        Assert.Equal(new HeadPose(FacingDirection.Right, 3, 0), PlayerHeadAnchors.Resolve("thrust_right", 2, WeaponKind.Longsword, FacingDirection.Right));
        Assert.Equal(new HeadPose(FacingDirection.Up, 0, -2), PlayerHeadAnchors.Resolve("offhand_thrust_up", 2, WeaponKind.Longsword, FacingDirection.Up));
        Assert.Equal(new HeadPose(FacingDirection.Left, -2, 0), PlayerHeadAnchors.Resolve("paired_cut_left", 3, WeaponKind.Longsword, FacingDirection.Left));
        Assert.Equal(new HeadPose(FacingDirection.Right, 2, 0), PlayerHeadAnchors.Resolve("swipe_throw_right", 3, WeaponKind.Longsword, FacingDirection.Right));
        Assert.Equal(new HeadPose(FacingDirection.Left, -3, 2), PlayerHeadAnchors.Resolve("overhead_slam_left", 2, WeaponKind.Longsword, FacingDirection.Left));
        Assert.Equal(new HeadPose(FacingDirection.Left, -3, 2), PlayerHeadAnchors.Resolve("ground_slam_left", 2, WeaponKind.Greatsword, FacingDirection.Left));
        Assert.Equal(new HeadPose(FacingDirection.Left, 2, 4), PlayerHeadAnchors.Resolve("backstep_shot_left", 1, WeaponKind.Crossbow, FacingDirection.Left));

        // Greatsword whirlwind rotates facing across spin frames.
        Assert.Equal(new HeadPose(FacingDirection.Down, 0, 1), PlayerHeadAnchors.Resolve("whirlwind_down", 0, WeaponKind.Greatsword, FacingDirection.Down));
        Assert.Equal(new HeadPose(FacingDirection.Left, 0, 0), PlayerHeadAnchors.Resolve("whirlwind_down", 1, WeaponKind.Greatsword, FacingDirection.Down));
        Assert.Equal(new HeadPose(FacingDirection.Up, 0, 1), PlayerHeadAnchors.Resolve("whirlwind_down", 2, WeaponKind.Greatsword, FacingDirection.Down));
        Assert.Equal(new HeadPose(FacingDirection.Right, 0, 0), PlayerHeadAnchors.Resolve("whirlwind_down", 5, WeaponKind.Greatsword, FacingDirection.Down));
        Assert.Equal(new HeadPose(FacingDirection.Right, 0, 0), PlayerHeadAnchors.Resolve("whirlwind_right", 0, WeaponKind.Greatsword, FacingDirection.Right));

        // Unknown animation gracefully falls back.
        Assert.Equal(new HeadPose(FacingDirection.Up, 0, 0), PlayerHeadAnchors.Resolve("unknown_clip", 99, WeaponKind.Unarmed, FacingDirection.Up));
    }
}
