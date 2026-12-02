using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;
using Xunit;

namespace GdTesting.Simulation.Tests;

public sealed class WeaponTests
{
    [Fact]
    public void UnarmedCannotAttack()
    {
        Weapon weapon = WeaponCatalog.Create(WeaponKind.Unarmed);

        Assert.IsType<UnarmedWeapon>(weapon);
        Assert.False(weapon.CanAttack);
        Assert.Null(weapon.ResolveAttack(AttackInput.Primary));
        Assert.Null(weapon.ResolveAttack(AttackInput.Secondary));
    }

    [Fact]
    public void LongswordDefinesSlashAndThrustMoves()
    {
        Weapon weapon = WeaponCatalog.Create(WeaponKind.Longsword1H);

        Assert.IsType<LongswordWeapon>(weapon);
        Assert.True(weapon.CanAttack);
        var slash = Assert.IsType<MeleeStrikeEffect>(weapon.PrimaryAttack!.Effect);
        Assert.Equal(MeleeOrigin.FrontSurface, slash.Origin);
        Assert.Equal("thrust", weapon.SecondaryAttack!.AnimationPrefix);
        Assert.Equal(8.0f, weapon.SecondaryAttack.Motion.Distance);
        var thrust = Assert.IsType<MeleeStrikeEffect>(weapon.SecondaryAttack.Effect);
        Assert.Equal(MeleeOrigin.FrontSurface, thrust.Origin);
    }

    [Fact]
    public void GreatswordDefinesSweepAndWhirlwindMoves()
    {
        Weapon weapon = WeaponCatalog.Create(WeaponKind.Greatsword2H);

        Assert.IsType<GreatswordWeapon>(weapon);
        var sweep = Assert.IsType<MeleeStrikeEffect>(weapon.PrimaryAttack!.Effect);
        Assert.Equal(MeleeOrigin.FrontSurface, sweep.Origin);
        Assert.Equal("whirlwind", weapon.SecondaryAttack!.AnimationPrefix);
        var whirlwind = Assert.IsType<MeleeStrikeEffect>(weapon.SecondaryAttack.Effect);
        Assert.Equal(MeleeOrigin.BodyCenter, whirlwind.Origin);
        Assert.Equal(0.0f, whirlwind.ForwardOffset);
        Assert.Equal(29.0f, whirlwind.Radius);
    }

    [Fact]
    public void CrossbowDefinesBoltShotAndBackstepShot()
    {
        Weapon weapon = WeaponCatalog.Create(WeaponKind.Crossbow);

        Assert.IsType<CrossbowWeapon>(weapon);
        var shot = Assert.IsType<ProjectileShotEffect>(weapon.PrimaryAttack!.Effect);
        Assert.Equal(180.0f, shot.Projectile.Speed);
        Assert.Equal("backstep_shot", weapon.SecondaryAttack!.AnimationPrefix);
        Assert.Equal(-24.0f, weapon.SecondaryAttack.Motion.Distance);
        Assert.IsType<ProjectileShotEffect>(weapon.SecondaryAttack.Effect);
    }

    [Fact]
    public void BearClawsDefinesSwipeWithDamageAndKnockback()
    {
        Weapon weapon = WeaponCatalog.Create(WeaponKind.BearClaws);

        Assert.IsType<BearClawsWeapon>(weapon);
        var swipe = Assert.IsType<MeleeStrikeEffect>(weapon.PrimaryAttack!.Effect);
        Assert.Equal(MeleeOrigin.FrontSurface, swipe.Origin);
        Assert.Equal(1, swipe.Damage);
        Assert.Equal(12.0f, swipe.Knockback);
        Assert.Null(weapon.SecondaryAttack);
    }

    [Fact]
    public void WolfBiteDefinesForwardJumpMeleeAttack()
    {
        Weapon weapon = WeaponCatalog.Create(WeaponKind.WolfBite);

        Assert.IsType<WolfBiteWeapon>(weapon);
        Assert.Equal(0.80, weapon.PrimaryAttack!.DurationSeconds);
        Assert.Equal(0.24, weapon.PrimaryAttack.Motion.WindupSeconds);
        Assert.Equal(0.14, weapon.PrimaryAttack.Motion.DriveSeconds);
        Assert.Equal(16.0f, weapon.PrimaryAttack.Motion.Distance);
        var bite = Assert.IsType<MeleeStrikeEffect>(weapon.PrimaryAttack.Effect);
        Assert.Equal(0.36, bite.TriggerTimeSeconds);
        Assert.Equal(MeleeOrigin.FrontSurface, bite.Origin);
        Assert.Equal(1, bite.Damage);
        Assert.Equal(6.0f, bite.Knockback);
        Assert.Null(weapon.SecondaryAttack);
    }

    [Fact]
    public void SpiderVenomDefinesRangedVenomSpit()
    {
        Weapon weapon = WeaponCatalog.Create(WeaponKind.SpiderVenom);

        Assert.IsType<SpiderVenomWeapon>(weapon);
        Assert.Equal(1.20, weapon.PrimaryAttack!.DurationSeconds);
        var shot = Assert.IsType<ProjectileShotEffect>(weapon.PrimaryAttack.Effect);
        Assert.Equal(0.35, shot.TriggerTimeSeconds);
        Assert.Equal(135.0f, shot.Projectile.Speed);
        Assert.Equal(2.0, shot.Projectile.LifetimeSeconds);
        Assert.Equal(1, shot.Projectile.Damage);
        Assert.Null(weapon.SecondaryAttack);
    }
}
