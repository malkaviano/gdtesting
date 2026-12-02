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
        Assert.IsType<MeleeStrikeEffect>(weapon.PrimaryAttack!.Effect);
        Assert.Equal("thrust", weapon.SecondaryAttack!.AnimationPrefix);
        Assert.Equal(8.0f, weapon.SecondaryAttack.Motion.Distance);
        Assert.IsType<MeleeStrikeEffect>(weapon.SecondaryAttack.Effect);
    }

    [Fact]
    public void GreatswordDefinesSweepAndWhirlwindMoves()
    {
        Weapon weapon = WeaponCatalog.Create(WeaponKind.Greatsword2H);

        Assert.IsType<GreatswordWeapon>(weapon);
        Assert.IsType<MeleeStrikeEffect>(weapon.PrimaryAttack!.Effect);
        Assert.Equal("whirlwind", weapon.SecondaryAttack!.AnimationPrefix);
        var whirlwind = Assert.IsType<MeleeStrikeEffect>(weapon.SecondaryAttack.Effect);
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
        Assert.Equal(1, swipe.Damage);
        Assert.Equal(12.0f, swipe.Knockback);
        Assert.Null(weapon.SecondaryAttack);
    }
}
