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

    [Fact]
    public void ZombieBiteDefinesTwoSecondHoldAttack()
    {
        Weapon weapon = WeaponCatalog.Create(WeaponKind.ZombieBite);

        Assert.IsType<ZombieBiteWeapon>(weapon);
        Assert.Equal(2.30, weapon.PrimaryAttack!.DurationSeconds);
        Assert.Equal(1.50, weapon.CooldownSeconds);
        var bite = Assert.IsType<MeleeStrikeEffect>(weapon.PrimaryAttack.Effect);
        Assert.Equal(0.30, bite.TriggerTimeSeconds);
        Assert.Equal(2.0f, bite.ForwardOffset);
        Assert.Equal(6.0f, bite.Radius);
        Assert.Equal(2.0, bite.HoldDurationSeconds);
        Assert.Equal(1, bite.Damage);
        Assert.Equal(0.0f, bite.Knockback);
        Assert.Equal(MeleeOrigin.FrontSurface, bite.Origin);
    }

    [Fact]
    public void ConfiguredWeaponSupportsCustomCooldownMovesAndRandomization()
    {
        var primaryA = new AttackMove(
            "attack",
            0.50,
            AttackMotion.None,
            new MeleeStrikeEffect(0.20, 3.0f, 8.0f, Damage: 2, HoldDurationSeconds: 1.5));
        var primaryB = new AttackMove(
            "rend",
            0.70,
            new AttackMotion(0.10, 0.15, 12.0f),
            new MeleeStrikeEffect(0.25, 4.0f, 10.0f, Damage: 3, Knockback: 9.0f));
        var secondary = new AttackMove(
            "spit",
            0.90,
            AttackMotion.None,
            new ProjectileShotEffect(0.30, new ProjectileSpec(150.0f, 2.5, Damage: 1)));

        var configured = new ConfiguredWeapon(
            WeaponKind.ZombieBite,
            cooldownSeconds: 1.25,
            primaryMoves: [primaryA, primaryB],
            secondaryMoves: [secondary]);

        Assert.True(configured.CanAttack);
        Assert.Equal(WeaponKind.ZombieBite, configured.Kind);
        Assert.Equal(1.25, configured.CooldownSeconds);
        Assert.Equal(primaryA, configured.ResolveAttack(AttackInput.Primary, _ => 0));
        Assert.Equal(primaryB, configured.ResolveAttack(AttackInput.Primary, _ => 1));
        Assert.Equal(secondary, configured.ResolveAttack(AttackInput.Secondary, _ => 0));

        var unarmed = new ConfiguredWeapon(WeaponKind.Unarmed, cooldownSeconds: 0.0);
        Assert.False(unarmed.CanAttack);
        Assert.Null(unarmed.ResolveAttack(AttackInput.Primary));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ConfiguredWeapon(WeaponKind.Unarmed, cooldownSeconds: -0.1));
    }

    [Fact]
    public void EveryWeaponDeclaresExpectedCooldown()
    {
        foreach (WeaponKind kind in Enum.GetValues<WeaponKind>())
        {
            Weapon weapon = WeaponCatalog.Create(kind);
            if (kind == WeaponKind.Unarmed)
            {
                Assert.Equal(0.0, weapon.CooldownSeconds);
            }
            else
            {
                Assert.True(weapon.CooldownSeconds > 0.0, $"{kind} must declare a positive cooldown.");
            }
        }

        Assert.Equal(0.15, WeaponCatalog.Create(WeaponKind.Longsword1H).CooldownSeconds);
        Assert.Equal(0.20, WeaponCatalog.Create(WeaponKind.Greatsword2H).CooldownSeconds);
        Assert.Equal(0.35, WeaponCatalog.Create(WeaponKind.Crossbow).CooldownSeconds);
        Assert.Equal(0.60, WeaponCatalog.Create(WeaponKind.BearClaws).CooldownSeconds);
        Assert.Equal(0.50, WeaponCatalog.Create(WeaponKind.WolfBite).CooldownSeconds);
        Assert.Equal(0.80, WeaponCatalog.Create(WeaponKind.SpiderVenom).CooldownSeconds);
        Assert.Equal(1.50, WeaponCatalog.Create(WeaponKind.ZombieBite).CooldownSeconds);
        Assert.Equal(0.45, WeaponCatalog.Create(WeaponKind.SkeletonAxe).CooldownSeconds);
        Assert.Equal(0.40, WeaponCatalog.Create(WeaponKind.WerewolfClaws).CooldownSeconds);
    }

    [Fact]
    public void SkeletonAxeDefinesHandAxeChop()
    {
        Weapon weapon = WeaponCatalog.Create(WeaponKind.SkeletonAxe);

        Assert.IsType<SkeletonAxeWeapon>(weapon);
        Assert.Equal(0.70, weapon.PrimaryAttack!.DurationSeconds);
        var chop = Assert.IsType<MeleeStrikeEffect>(weapon.PrimaryAttack.Effect);
        Assert.Equal(0.25, chop.TriggerTimeSeconds);
        Assert.Equal(1, chop.Damage);
        Assert.Equal(6.0f, chop.Knockback);
        Assert.Equal(MeleeOrigin.FrontSurface, chop.Origin);
    }

    [Fact]
    public void WerewolfClawsRandomizesAcrossThreeClawMoves()
    {
        Weapon weapon = WeaponCatalog.Create(WeaponKind.WerewolfClaws);

        Assert.IsType<WerewolfClawsWeapon>(weapon);
        Assert.Equal(3, WerewolfClawsWeapon.PrimaryMoves.Count);
        Assert.Equal("attack", weapon.ResolveAttack(AttackInput.Primary, _ => 0)!.AnimationPrefix);
        Assert.Equal("rend", weapon.ResolveAttack(AttackInput.Primary, _ => 1)!.AnimationPrefix);
        Assert.Equal("pounce", weapon.ResolveAttack(AttackInput.Primary, _ => 2)!.AnimationPrefix);
        Assert.Null(weapon.ResolveAttack(AttackInput.Secondary, _ => 0));
    }
}
