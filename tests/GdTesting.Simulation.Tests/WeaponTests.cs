using System.Numerics;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Weapons;
using Xunit;

namespace GdTesting.Simulation.Tests;

public sealed class WeaponTests
{
    [Fact]
    public void UnarmedCannotAttack()
    {
        Weapon weapon = WeaponCatalog.CreateWeapon(WeaponId.None);

        Assert.IsType<UnarmedWeapon>(weapon);
        Assert.False(weapon.CanAttack);
        Assert.Null(weapon.ResolveAttack(AttackInput.Primary));
        Assert.Null(weapon.ResolveAttack(AttackInput.Secondary));
        Assert.False(WeaponCatalog.TryGet(WeaponId.None, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => WeaponCatalog.Get(WeaponId.None));
    }

    [Fact]
    public void EveryWeaponIdIsRegisteredAndValidatesCleanly()
    {
        foreach (WeaponId id in Enum.GetValues<WeaponId>())
        {
            if (id == WeaponId.None)
            {
                Assert.Equal(0.0, WeaponCatalog.CreateWeapon(id).CooldownSeconds);
                continue;
            }

            WeaponDefinition definition = WeaponCatalog.Get(id);
            Assert.Equal(id, definition.Id);
            Assert.False(string.IsNullOrWhiteSpace(definition.Name));
            Assert.False(string.IsNullOrWhiteSpace(definition.Type));
            Assert.False(string.IsNullOrWhiteSpace(definition.ScenePath));

            Weapon weapon = definition.CreateWeapon();
            if (definition.Position == WeaponPosition.OFF)
            {
                Assert.Null(definition.SpriteFramesPath);
                Assert.IsType<UnarmedWeapon>(weapon);
                Assert.False(weapon.CanAttack);
                continue;
            }

            Assert.False(string.IsNullOrWhiteSpace(definition.SpriteFramesPath));
            Assert.True(definition.CooldownSeconds > 0.0, $"{id} must declare a positive cooldown.");
            Assert.True(definition.EngagementRange > 0.0f, $"{id} must declare a positive engagement range.");
            Assert.IsType<ConfiguredWeapon>(weapon);
            Assert.True(weapon.CanAttack);
            Assert.Equal(definition.Kind, weapon.Kind);
            Assert.Equal(definition.CooldownSeconds, weapon.CooldownSeconds);
            Assert.Equal(definition.EngagementRange, weapon.EngagementRange);
        }
    }

    [Fact]
    public void ShieldAndWeaponPairsComposeMovesAndTranslateCombinedSprites()
    {
        Weapon weapon = WeaponCatalog.CreateWeapon(WeaponId.Longsword);

        Assert.Equal(WeaponKind.Longsword, weapon.Kind);
        Assert.True(weapon.CanAttack);
        var slash = Assert.IsType<MeleeStrikeEffect>(weapon.PrimaryAttack!.Effect);
        Assert.Equal(EffectOrigin.FrontSurface, slash.Origin);
        Assert.Equal("thrust", weapon.SecondaryAttack!.AnimationPrefix);
        Assert.Equal(8.0f, weapon.SecondaryAttack.Motion.Distance);
        var thrust = Assert.IsType<SweptMeleeEffect>(weapon.SecondaryAttack.Effect);
        Assert.Equal(0.05, thrust.TriggerTimeSeconds);
        Assert.Equal(0.10, thrust.ActiveDurationSeconds);
        Assert.Equal(EffectOrigin.FrontSurface, thrust.Origin);

        (WeaponId MainId, string Prefix)[] sets =
        [
            (WeaponId.Longsword, "longsword"),
            (WeaponId.Axe, "axe"),
            (WeaponId.Mace, "mace"),
        ];

        foreach ((WeaponId mainId, string prefix) in sets)
        {
            WeaponDefinition mainDef = WeaponCatalog.Get(mainId);
            Assert.Equal(WeaponPosition.MAIN, mainDef.Position);

            foreach ((WeaponId offId, string suffix) in new[]
            {
                (WeaponId.None, ""),
                (WeaponId.OakShield, "_oak_shield"),
                (WeaponId.KiteShield, "_kite_shield"),
            })
            {
                WeaponLoadout loadout = WeaponCatalog.ResolveLoadout(mainId, offId);
                Assert.Equal($"res://assets/sprites/character_1h_{prefix}{suffix}_frames.tres", loadout.SpriteFramesPath);
                Assert.Equal(mainDef.CooldownSeconds, loadout.Weapon.CooldownSeconds);
                Assert.Equal(mainDef.EngagementRange, loadout.Weapon.EngagementRange);
                Assert.Equal(mainDef.PrimaryMoves, loadout.Weapon.GetPrimaryMoves());
                Assert.Equal(mainDef.SecondaryMoves, loadout.Weapon.GetSecondaryMoves());
            }
        }
    }

    [Fact]
    public void OffHandWeaponsComposeSecondaryMovesAndFallbackUnauthoredSpritesCleanly()
    {
        WeaponLoadout swordDagger = WeaponCatalog.ResolveLoadout(WeaponId.Longsword, WeaponId.Dagger);
        Assert.Equal("res://assets/sprites/character_1h_longsword_dagger_frames.tres", swordDagger.SpriteFramesPath);
        Assert.IsType<CardinalMuzzleEmitterSpec>(swordDagger.ProjectileEmitter);
        AttackMove swipeThrow = swordDagger.Weapon.SecondaryAttack!;
        Assert.Equal(2, swipeThrow.Effects.Count);
        Assert.IsType<MeleeStrikeEffect>(swipeThrow.Effects[0]);
        Assert.IsType<ProjectileShotEffect>(swipeThrow.Effects[1]);

        WeaponLoadout swordShortsword = WeaponCatalog.ResolveLoadout(WeaponId.Longsword, WeaponId.Shortsword);
        Assert.Equal("res://assets/sprites/character_1h_longsword_shortsword_frames.tres", swordShortsword.SpriteFramesPath);
        var pairedCut = Assert.IsType<MeleeStrikeEffect>(swordShortsword.Weapon.SecondaryAttack!.Effects.Single());
        Assert.Equal(7.0f, pairedCut.ForwardOffset);
        Assert.Equal(11.0f, pairedCut.Radius);
        Assert.Equal(2, pairedCut.Damage);

        // Unauthored visual pairs still compose gameplay moves and fall back to the main weapon's sprite.
        WeaponLoadout axeDagger = WeaponCatalog.ResolveLoadout(WeaponId.Axe, WeaponId.Dagger);
        Assert.Equal(WeaponCatalog.Get(WeaponId.Axe).SpriteFramesPath, axeDagger.SpriteFramesPath);
        Assert.Equal(AnimationNames.Attack, axeDagger.Weapon.PrimaryAttack!.AnimationPrefix);
        Assert.Equal(AnimationNames.SwipeThrow, axeDagger.Weapon.SecondaryAttack!.AnimationPrefix);
        Assert.IsType<CardinalMuzzleEmitterSpec>(axeDagger.ProjectileEmitter);

        // Standalone off-hand without a main weapon stays non-attacking with null weapon sprite path.
        WeaponLoadout soloShield = WeaponCatalog.ResolveLoadout(WeaponId.None, WeaponId.OakShield);
        Assert.IsType<UnarmedWeapon>(soloShield.Weapon);
        Assert.False(soloShield.Weapon.CanAttack);
        Assert.Null(soloShield.SpriteFramesPath);

        WeaponLoadout soloDagger = WeaponCatalog.ResolveLoadout(WeaponId.None, WeaponId.Dagger);
        Assert.IsType<UnarmedWeapon>(soloDagger.Weapon);
        Assert.False(soloDagger.Weapon.CanAttack);
        Assert.Null(soloDagger.SpriteFramesPath);

        Assert.Throws<InvalidOperationException>(() => WeaponCatalog.ResolveLoadout(WeaponId.Greatsword, WeaponId.OakShield));
        Assert.Throws<InvalidOperationException>(() => WeaponCatalog.ResolveLoadout(WeaponId.OakShield, WeaponId.None));
        Assert.Throws<InvalidOperationException>(() => WeaponCatalog.ResolveLoadout(WeaponId.Longsword, WeaponId.Axe));
    }

    [Fact]
    public void MaceAndWarhammerDeclareExpectedKnockbackAndShockwave()
    {
        WeaponDefinition mace = WeaponCatalog.Get(WeaponId.Mace);
        var macePrimary = Assert.IsType<MeleeStrikeEffect>(mace.PrimaryMoves.Single().Effects.Single());
        Assert.Equal(6.0f, macePrimary.Knockback);
        var maceSlam = Assert.IsType<MeleeStrikeEffect>(mace.SecondaryMoves.Single().Effects.Single());
        Assert.Equal(2, maceSlam.Damage);
        Assert.Equal(12.0f, maceSlam.Knockback);

        WeaponDefinition warhammer = WeaponCatalog.Get(WeaponId.Warhammer);
        var hammerPrimary = Assert.IsType<MeleeStrikeEffect>(warhammer.PrimaryMoves.Single().Effects.Single());
        Assert.Equal(8.0f, hammerPrimary.Knockback);
        AttackMove groundSlam = warhammer.SecondaryMoves.Single();
        Assert.Equal(2, groundSlam.Effects.Count);
        var slamDirect = Assert.IsType<MeleeStrikeEffect>(groundSlam.Effects[0]);
        var slamWave = Assert.IsType<ShockwaveEffect>(groundSlam.Effects[1]);
        Assert.Equal(2, slamDirect.Damage);
        Assert.Equal(12.0f, slamDirect.Knockback);
        Assert.Equal(24.0f, slamWave.Radius);
        Assert.Equal(1, slamWave.Damage);
        Assert.Equal(10.0f, slamWave.Knockback);
    }

    [Fact]
    public void GreatswordDefinesSweepAndWhirlwindMoves()
    {
        Weapon weapon = WeaponCatalog.CreateWeapon(WeaponId.Greatsword);

        Assert.Equal(WeaponKind.Greatsword, weapon.Kind);
        var sweep = Assert.IsType<MeleeStrikeEffect>(weapon.PrimaryAttack!.Effect);
        Assert.Equal(EffectOrigin.FrontSurface, sweep.Origin);
        Assert.Equal("whirlwind", weapon.SecondaryAttack!.AnimationPrefix);
        var whirlwind = Assert.IsType<MeleeStrikeEffect>(weapon.SecondaryAttack.Effect);
        Assert.Equal(EffectOrigin.BodyCenter, whirlwind.Origin);
        Assert.Equal(0.0f, whirlwind.ForwardOffset);
        Assert.Equal(29.0f, whirlwind.Radius);
    }

    [Fact]
    public void CrossbowDefinesBoltShotAndBackstepShot()
    {
        WeaponDefinition definition = WeaponCatalog.Get(WeaponId.Crossbow);
        Assert.IsType<CardinalMuzzleEmitterSpec>(definition.ProjectileEmitter);

        Weapon weapon = definition.CreateWeapon();
        Assert.Equal(WeaponKind.Crossbow, weapon.Kind);
        var shot = Assert.IsType<ProjectileShotEffect>(weapon.PrimaryAttack!.Effect);
        Assert.Equal(180.0f, shot.Projectile.Speed);
        Assert.Equal("backstep_shot", weapon.SecondaryAttack!.AnimationPrefix);
        Assert.Equal(-24.0f, weapon.SecondaryAttack.Motion.Distance);
        Assert.IsType<ProjectileShotEffect>(weapon.SecondaryAttack.Effect);
    }

    [Fact]
    public void BearClawsDefinesSwipeWithDamageAndKnockback()
    {
        Weapon weapon = WeaponCatalog.CreateWeapon(WeaponId.BearClaws);

        Assert.Equal(WeaponKind.BearClaws, weapon.Kind);
        var swipe = Assert.IsType<MeleeStrikeEffect>(weapon.PrimaryAttack!.Effect);
        Assert.Equal(EffectOrigin.FrontSurface, swipe.Origin);
        Assert.Equal(1, swipe.Damage);
        Assert.Equal(12.0f, swipe.Knockback);
        Assert.Null(weapon.SecondaryAttack);
    }

    [Fact]
    public void WolfBiteDefinesForwardJumpMeleeAttack()
    {
        Weapon weapon = WeaponCatalog.CreateWeapon(WeaponId.WolfBite);

        Assert.Equal(WeaponKind.WolfBite, weapon.Kind);
        Assert.Equal(0.80, weapon.PrimaryAttack!.DurationSeconds);
        Assert.Equal(0.24, weapon.PrimaryAttack.Motion.WindupSeconds);
        Assert.Equal(0.14, weapon.PrimaryAttack.Motion.DriveSeconds);
        Assert.Equal(10.0f, weapon.PrimaryAttack.Motion.Distance);
        var bite = Assert.IsType<SweptMeleeEffect>(weapon.PrimaryAttack.Effect);
        Assert.Equal(0.24, bite.TriggerTimeSeconds);
        Assert.Equal(0.14, bite.ActiveDurationSeconds);
        Assert.Equal(EffectOrigin.FrontSurface, bite.Origin);
        Assert.Equal(1, bite.Damage);
        Assert.Equal(6.0f, bite.Knockback);
        Assert.Null(weapon.SecondaryAttack);
    }

    [Fact]
    public void SpiderVenomDefinesRangedVenomSpit()
    {
        WeaponDefinition definition = WeaponCatalog.Get(WeaponId.SpiderVenom);
        var radial = Assert.IsType<RadialProjectileEmitterSpec>(definition.ProjectileEmitter);
        Assert.Equal(11.0f, radial.SpawnDistance);

        Weapon weapon = definition.CreateWeapon();
        Assert.Equal(WeaponKind.SpiderVenom, weapon.Kind);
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
        Weapon weapon = WeaponCatalog.CreateWeapon(WeaponId.ZombieBite);

        Assert.Equal(WeaponKind.ZombieBite, weapon.Kind);
        Assert.Equal(2.00, weapon.PrimaryAttack!.DurationSeconds);
        Assert.Equal(1.50, weapon.CooldownSeconds);
        var bite = Assert.IsType<GrabMeleeEffect>(weapon.PrimaryAttack.Effect);
        Assert.Equal(0.0, bite.TriggerTimeSeconds);
        Assert.Equal(0.0f, bite.ForwardOffset);
        Assert.Equal(4.0f, bite.Radius);
        Assert.Equal(2.0, bite.HoldDurationSeconds);
        Assert.True(bite.AbortOnMiss);
        Assert.Equal(1, bite.Damage);
        Assert.Equal(0.0f, bite.Knockback);
        Assert.Equal(EffectOrigin.FrontSurface, bite.Origin);
    }

    [Fact]
    public void ConfiguredWeaponSupportsCustomCooldownMovesAndRandomization()
    {
        var primaryA = new AttackMove(
            AnimationNames.Attack,
            0.50,
            AttackMotion.None,
            new GrabMeleeEffect(0.20, 3.0f, 8.0f, HoldDurationSeconds: 1.5, AbortOnMiss: true, Damage: 2));
        var primaryB = new AttackMove(
            AnimationNames.Rend,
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
            secondaryMoves: [secondary],
            engagementRange: 16.0f);

        Assert.True(configured.CanAttack);
        Assert.Equal(WeaponKind.ZombieBite, configured.Kind);
        Assert.Equal(1.25, configured.CooldownSeconds);
        Assert.Equal(16.0f, configured.EngagementRange);
        Assert.Equal(primaryA, configured.ResolveAttack(AttackInput.Primary, _ => 0));
        Assert.Equal(primaryB, configured.ResolveAttack(AttackInput.Primary, _ => 1));
        Assert.Equal(secondary, configured.ResolveAttack(AttackInput.Secondary, _ => 0));

        var unarmed = new ConfiguredWeapon(WeaponKind.Unarmed, cooldownSeconds: 0.0);
        Assert.False(unarmed.CanAttack);
        Assert.Equal(0.0f, unarmed.EngagementRange);
        Assert.Null(unarmed.ResolveAttack(AttackInput.Primary));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ConfiguredWeapon(WeaponKind.Unarmed, cooldownSeconds: -0.1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ConfiguredWeapon(WeaponKind.Unarmed, cooldownSeconds: 0.0, engagementRange: -1.0f));
    }

    [Fact]
    public void EveryWeaponDeclaresExpectedCooldownAndEngagementRange()
    {
        Assert.Equal(0.15, WeaponCatalog.Get(WeaponId.Longsword).CooldownSeconds);
        Assert.Equal(14.0f, WeaponCatalog.Get(WeaponId.Longsword).EngagementRange);
        Assert.Equal(0.18, WeaponCatalog.Get(WeaponId.Axe).CooldownSeconds);
        Assert.Equal(14.0f, WeaponCatalog.Get(WeaponId.Axe).EngagementRange);
        Assert.Equal(0.15, WeaponCatalog.Get(WeaponId.Mace).CooldownSeconds);
        Assert.Equal(14.0f, WeaponCatalog.Get(WeaponId.Mace).EngagementRange);
        Assert.Equal(0.20, WeaponCatalog.Get(WeaponId.Greatsword).CooldownSeconds);
        Assert.Equal(20.0f, WeaponCatalog.Get(WeaponId.Greatsword).EngagementRange);
        Assert.Equal(0.25, WeaponCatalog.Get(WeaponId.Warhammer).CooldownSeconds);
        Assert.Equal(18.0f, WeaponCatalog.Get(WeaponId.Warhammer).EngagementRange);
        Assert.Equal(0.35, WeaponCatalog.Get(WeaponId.Crossbow).CooldownSeconds);
        Assert.Equal(110.0f, WeaponCatalog.Get(WeaponId.Crossbow).EngagementRange);
        Assert.Equal(0.60, WeaponCatalog.Get(WeaponId.BearClaws).CooldownSeconds);
        Assert.Equal(5.0f, WeaponCatalog.Get(WeaponId.BearClaws).EngagementRange);
        Assert.Equal(0.50, WeaponCatalog.Get(WeaponId.WolfBite).CooldownSeconds);
        Assert.Equal(10.0f, WeaponCatalog.Get(WeaponId.WolfBite).EngagementRange);
        Assert.Equal(0.80, WeaponCatalog.Get(WeaponId.SpiderVenom).CooldownSeconds);
        Assert.Equal(90.0f, WeaponCatalog.Get(WeaponId.SpiderVenom).EngagementRange);
        Assert.Equal(1.50, WeaponCatalog.Get(WeaponId.ZombieBite).CooldownSeconds);
        Assert.Equal(1.0f, WeaponCatalog.Get(WeaponId.ZombieBite).EngagementRange);
        Assert.Equal(0.45, WeaponCatalog.Get(WeaponId.SkeletonAxe).CooldownSeconds);
        Assert.Equal(4.0f, WeaponCatalog.Get(WeaponId.SkeletonAxe).EngagementRange);
        Assert.Equal(0.40, WeaponCatalog.Get(WeaponId.WerewolfClaws).CooldownSeconds);
        Assert.Equal(12.0f, WeaponCatalog.Get(WeaponId.WerewolfClaws).EngagementRange);
        Assert.Equal(2.30, WeaponCatalog.Get(WeaponId.MageStaff).CooldownSeconds);
        Assert.Equal(96.0f, WeaponCatalog.Get(WeaponId.MageStaff).EngagementRange);
    }

    [Fact]
    public void SkeletonAxeDefinesHandAxeChop()
    {
        Weapon weapon = WeaponCatalog.CreateWeapon(WeaponId.SkeletonAxe);

        Assert.Equal(WeaponKind.SkeletonAxe, weapon.Kind);
        Assert.Equal(0.70, weapon.PrimaryAttack!.DurationSeconds);
        var chop = Assert.IsType<MeleeStrikeEffect>(weapon.PrimaryAttack.Effect);
        Assert.Equal(0.25, chop.TriggerTimeSeconds);
        Assert.Equal(1, chop.Damage);
        Assert.Equal(6.0f, chop.Knockback);
        Assert.Equal(EffectOrigin.FrontSurface, chop.Origin);
    }

    [Fact]
    public void WerewolfClawsRandomizesAcrossThreeClawMoves()
    {
        Weapon weapon = WeaponCatalog.CreateWeapon(WeaponId.WerewolfClaws);

        Assert.Equal(WeaponKind.WerewolfClaws, weapon.Kind);
        IReadOnlyList<AttackMove> moves = weapon.GetPrimaryMoves();
        Assert.Equal(3, moves.Count);
        Assert.Equal("attack", weapon.ResolveAttack(AttackInput.Primary, _ => 0)!.AnimationPrefix);
        Assert.Equal("rend", weapon.ResolveAttack(AttackInput.Primary, _ => 1)!.AnimationPrefix);
        Assert.Equal("pounce", weapon.ResolveAttack(AttackInput.Primary, _ => 2)!.AnimationPrefix);
        foreach (AttackMove move in moves)
        {
            var strike = Assert.IsType<SweptMeleeEffect>(move.Effect);
            Assert.Equal(move.Motion.WindupSeconds, strike.TriggerTimeSeconds);
            Assert.Equal(move.Motion.DriveSeconds, strike.ActiveDurationSeconds);
        }
        Assert.Null(weapon.ResolveAttack(AttackInput.Secondary, _ => 0));
    }

    [Fact]
    public void AttackMotionSampleDisplacementMatchesWindupDriveAndCompletion()
    {
        Assert.Equal(0.0f, AttackMotion.None.SampleDisplacement(0.50));

        var pounce = new AttackMotion(WindupSeconds: 0.24, DriveSeconds: 0.14, Distance: 16.0f);
        Assert.Equal(0.0f, pounce.SampleDisplacement(0.00));
        Assert.Equal(0.0f, pounce.SampleDisplacement(0.24));
        Assert.Equal(16.0f * (0.12f / 0.14f), pounce.SampleDisplacement(0.36), precision: 3);
        Assert.Equal(16.0f, pounce.SampleDisplacement(0.38), precision: 3);
        Assert.Equal(16.0f, pounce.SampleDisplacement(0.80), precision: 3);

        var backstep = new AttackMotion(WindupSeconds: 0.075, DriveSeconds: 0.10, Distance: -24.0f);
        Assert.Equal(-12.0f, backstep.SampleDisplacement(0.125), precision: 3);
        Assert.Equal(-24.0f, backstep.SampleDisplacement(0.25), precision: 3);
    }

    [Fact]
    public void WeaponDefinitionValidatesInvariantsFailFast()
    {
        AttackMove validMelee = new(AnimationNames.Attack, 0.4, AttackMotion.None, new MeleeStrikeEffect(0.1, 4.0f, 12.0f));
        AttackMove validShot = new(AnimationNames.Attack, 0.4, AttackMotion.None, new ProjectileShotEffect(0.1, new ProjectileSpec(150.0f, 2.0)));
        AttackMove validCast = new(AnimationNames.Cast, 0.4, AttackMotion.None, new CastReleaseEffect(0.1));

        Assert.Throws<ArgumentException>(() => new WeaponDefinition(
            WeaponId.None, "Invalid", "Sword", WeaponKind.Longsword, WeaponPosition.MAIN, 0.1, 10.0f, [validMelee], null, "frames"));
        Assert.Throws<ArgumentException>(() => new WeaponDefinition(
            WeaponId.Longsword, "Invalid", "Sword", WeaponKind.Unarmed, WeaponPosition.MAIN, 0.1, 10.0f, [validMelee], null, "frames"));
        Assert.Throws<ArgumentException>(() => new WeaponDefinition(
            WeaponId.Longsword, "NoFrames", "Sword", WeaponKind.Longsword, WeaponPosition.MAIN, 0.1, 10.0f, [validMelee], null, null));
        Assert.Throws<InvalidOperationException>(() => new WeaponDefinition(
            WeaponId.Longsword, "Empty", "Sword", WeaponKind.Longsword, WeaponPosition.MAIN, 0.1, 10.0f, [], [], "frames"));
        Assert.Throws<InvalidOperationException>(() => new WeaponDefinition(
            WeaponId.Crossbow, "NoEmitter", "Crossbow", WeaponKind.Crossbow, WeaponPosition.BOTH, 0.1, 10.0f, [validShot], null, "frames"));
        Assert.Throws<InvalidOperationException>(() => new WeaponDefinition(
            WeaponId.MageStaff, "NoTips", "Staff", WeaponKind.MageStaff, WeaponPosition.MAIN, 0.1, 10.0f, [validCast], null, "frames"));

        AttackMove lateTrigger = new(AnimationNames.Attack, 0.4, AttackMotion.None, new MeleeStrikeEffect(0.4, 4.0f, 12.0f));
        Assert.Throws<InvalidOperationException>(() => new WeaponDefinition(
            WeaponId.Longsword, "LateTrigger", "Sword", WeaponKind.Longsword, WeaponPosition.MAIN, 0.1, 10.0f, [lateTrigger], null, "frames"));

        AttackMove overflowingSweep = new(AnimationNames.Attack, 0.4, AttackMotion.None, new SweptMeleeEffect(0.3, 4.0f, 12.0f, ActiveDurationSeconds: 0.2));
        Assert.Throws<InvalidOperationException>(() => new WeaponDefinition(
            WeaponId.Longsword, "OverflowSweep", "Sword", WeaponKind.Longsword, WeaponPosition.MAIN, 0.1, 10.0f, [overflowingSweep], null, "frames"));

        Assert.Throws<ArgumentOutOfRangeException>(() => new RadialProjectileEmitterSpec("res://proj.tscn", -1.0f));
    }

    [Fact]
    public void RadialEmitterResolvesNormalizedLaunchOffsetAndDirection()
    {
        var emitter = new RadialProjectileEmitterSpec("res://proj.tscn", spawnDistance: 12.0f);
        (Vector2 offset, Vector2 direction) = emitter.ResolveLaunch(FacingDirection.Right, new Vector2(3.0f, 4.0f));

        Assert.Equal(0.6f, direction.X, precision: 4);
        Assert.Equal(0.8f, direction.Y, precision: 4);
        Assert.Equal(7.2f, offset.X, precision: 4);
        Assert.Equal(9.6f, offset.Y, precision: 4);
    }
}
