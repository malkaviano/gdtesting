using System.Numerics;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Pawns;
using GdTesting.Simulation.Weapons;
using Xunit;

namespace GdTesting.Simulation.Tests;

public sealed class PawnStateTests
{
    [Fact]
    public void StaffReleasesOnceWithTheAimCapturedAtCastStart()
    {
        var pawn = new PawnState(WeaponCatalog.CreateWeapon(WeaponId.MageStaff));
        var aim = new Vector2(3, 4);
        var windup = pawn.Step(new PawnIntent(Vector2.Zero, AttackInput.Primary, FacingDirection.Down, aim), 0.30);
        Assert.Equal("cast_down", windup.AnimationName);
        Assert.Empty(windup.AllTriggeredEffects);
        var release = pawn.Step(default, 0.02);
        Assert.IsType<CastReleaseEffect>(Assert.Single(release.AllTriggeredEffects).Effect);
        Assert.Equal(Vector2.Normalize(aim), release.AimDirection);
        var recovery = pawn.Step(default, 0.38);
        Assert.Empty(recovery.AllTriggeredEffects);
        Assert.Equal("idle_down", recovery.AnimationName);
        Assert.True(pawn.IsOnCooldown);
    }

    [Fact]
    public void DefaultsToUnarmedAliveFacingRightIdle()
    {
        var pawn = new PawnState();

        Assert.IsType<UnarmedWeapon>(pawn.EquippedWeapon);
        Assert.False(pawn.CanAttack);
        Assert.True(pawn.IsAlive);
        Assert.Equal(FacingDirection.Right, pawn.Facing);
        Assert.False(pawn.IsAttacking);
        Assert.Equal("idle_right", pawn.CurrentIdleAnimation);
    }

    [Fact]
    public void StepClampsDiagonalMovementAndRetainsFacingWhenIdle()
    {
        var pawn = new PawnState(moveSpeed: 90.0f);

        PawnStep diagonal = pawn.Step(new PawnIntent(new Vector2(1.0f, 1.0f)));
        Assert.Equal(90.0f, diagonal.Velocity.Length(), precision: 3);
        Assert.Equal(FacingDirection.Down, diagonal.Facing);
        Assert.Equal("walk_down", diagonal.AnimationName);

        pawn.Step(new PawnIntent(new Vector2(-1.0f, 0.0f)));
        PawnStep idle = pawn.Step(new PawnIntent(Vector2.Zero));

        Assert.Equal(Vector2.Zero, idle.Velocity);
        Assert.Equal(FacingDirection.Left, idle.Facing);
        Assert.Equal("idle_left", idle.AnimationName);
    }

    [Fact]
    public void UnarmedIgnoresPrimaryAndSecondaryAttacks()
    {
        var pawn = new PawnState(new UnarmedWeapon());

        Assert.False(pawn.TryStartAttack(AttackInput.Primary));
        Assert.False(pawn.TryStartAttack(AttackInput.Secondary));
        Assert.False(pawn.IsAttacking);
    }

    [Fact]
    public void MeleeAttackLocksMovementTriggersEffectOnceAndCompletesOnClock()
    {
        var pawn = new PawnState(WeaponCatalog.CreateWeapon(WeaponId.Longsword), FacingDirection.Right);
        Assert.True(pawn.TryStartAttack());
        Assert.False(pawn.TryStartAttack());

        int triggers = 0;
        PawnStep last = default;
        for (int i = 0; i < 30; i++)
        {
            last = pawn.Step(new PawnIntent(Vector2.UnitY), 1.0 / 60.0);
            if (last.TriggeredEffect is not null)
            {
                triggers++;
                Assert.IsType<MeleeStrikeEffect>(last.TriggeredEffect);
                Assert.False(pawn.ReportMeleeContact(hitAny: false));
            }

            if (!pawn.IsAttacking)
            {
                break;
            }

            Assert.Equal(Vector2.Zero, last.Velocity);
            Assert.Equal(FacingDirection.Right, last.Facing);
            Assert.Equal("attack_right", last.AnimationName);
        }

        Assert.Equal(1, triggers);
        Assert.False(pawn.IsAttacking);
        Assert.Equal("idle_right", last.AnimationName);

        PawnStep afterAttack = pawn.Step(new PawnIntent(Vector2.UnitY));
        Assert.Equal(FacingDirection.Down, afterAttack.Facing);
        Assert.Equal("walk_down", afterAttack.AnimationName);
    }

    [Theory]
    [InlineData(FacingDirection.Left, -8, 0, 30)]
    [InlineData(FacingDirection.Right, 8, 0, 60)]
    [InlineData(FacingDirection.Up, 0, -8, 120)]
    [InlineData(FacingDirection.Down, 0, 8, 45)]
    public void LongswordThrustMovesEightPixelsAndTriggersOnce(FacingDirection facing, int x, int y, int fps)
    {
        var pawn = new PawnState(WeaponCatalog.CreateWeapon(WeaponId.Longsword), facing);
        Assert.True(pawn.TryStartAttack(AttackInput.Secondary));
        Assert.False(pawn.TryStartAttack());

        PawnStep windup = pawn.Step(new PawnIntent(Vector2.One), 0.05);
        Assert.Equal(Vector2.Zero, windup.Velocity);
        Assert.Null(windup.TriggeredEffect);

        Vector2 travel = Vector2.Zero;
        int activeSteps = 0;
        int attackId = 0;
        double delta = 1.0 / fps;
        for (int i = 0; i < fps / 2; i++)
        {
            PawnStep step = pawn.Step(new PawnIntent(Vector2.One), delta);
            Assert.Equal(facing, step.Facing);
            travel += step.Velocity * (float)delta;
            if (step.TriggeredEffect is SweptMeleeEffect)
            {
                activeSteps++;
                Assert.True(step.AttackId > 0);
                if (attackId == 0)
                {
                    attackId = step.AttackId;
                }
                else
                {
                    Assert.Equal(attackId, step.AttackId);
                }

                Assert.InRange(step.EffectStartFraction, 0.0f, 1.0f);
                Assert.InRange(step.EffectEndFraction, step.EffectStartFraction, 1.0f);
            }
            else
            {
                Assert.Equal(0, step.AttackId);
            }

            if (!pawn.IsAttacking)
            {
                break;
            }
        }

        Assert.True(activeSteps >= 1);
        Assert.False(pawn.IsAttacking);
        Assert.Equal(x, travel.X, precision: 3);
        Assert.Equal(y, travel.Y, precision: 3);
    }

    [Theory]
    [InlineData(FacingDirection.Up, 0, 24, 30)]
    [InlineData(FacingDirection.Down, 0, -24, 60)]
    [InlineData(FacingDirection.Left, 24, 0, 90)]
    [InlineData(FacingDirection.Right, -24, 0, 120)]
    public void CrossbowBackstepMovesOppositeAimAndFiresAfterLanding(FacingDirection facing, int x, int y, int fps)
    {
        var pawn = new PawnState(WeaponCatalog.CreateWeapon(WeaponId.Crossbow), facing);
        Assert.True(pawn.TryStartAttack(AttackInput.Secondary));

        PawnStep crouch = pawn.Step(new PawnIntent(Vector2.One), 0.075);
        Assert.Equal(Vector2.Zero, crouch.Velocity);
        Assert.Null(crouch.TriggeredEffect);

        Vector2 travel = Vector2.Zero;
        Vector2 travelAtShot = Vector2.Zero;
        int shots = 0;
        double delta = 1.0 / fps;
        for (int i = 0; i < fps; i++)
        {
            PawnStep step = pawn.Step(new PawnIntent(Vector2.One), delta);
            Assert.Equal(facing, step.Facing);
            travel += step.Velocity * (float)delta;
            if (step.TriggeredEffect is ProjectileShotEffect)
            {
                shots++;
                travelAtShot = travel;
            }

            if (!pawn.IsAttacking)
            {
                break;
            }
        }

        Assert.Equal(1, shots);
        Assert.False(pawn.IsAttacking);
        Assert.Equal(x, travel.X, precision: 3);
        Assert.Equal(y, travel.Y, precision: 3);
        Assert.Equal(x, travelAtShot.X, precision: 3);
        Assert.Equal(y, travelAtShot.Y, precision: 3);
    }

    [Fact]
    public void GreatswordWhirlwindLocksFacingAndWeaponSwapUntilRecoveryEnds()
    {
        var pawn = new PawnState(WeaponCatalog.CreateWeapon(WeaponId.Greatsword), FacingDirection.Left);
        Assert.True(pawn.TryStartAttack(AttackInput.Secondary));

        PawnStep during = pawn.Step(new PawnIntent(Vector2.UnitY), 0.05);
        Assert.Equal(new PawnStep(Vector2.Zero, FacingDirection.Left, "whirlwind_left"), during);
        Assert.False(pawn.CanChangeWeapon);
        Assert.False(pawn.EquipWeapon(WeaponCatalog.CreateWeapon(WeaponId.Longsword)));
        Assert.Equal(WeaponKind.Greatsword, pawn.EquippedWeapon.Kind);
        Assert.True(pawn.IsAttacking);

        // Whirlwind finishes after 11/24 s (~0.458 s) and enters 0.20 s recovery cooldown.
        pawn.Step(default, 0.42);
        Assert.False(pawn.IsAttacking);
        Assert.True(pawn.IsOnCooldown);
        Assert.False(pawn.CanChangeWeapon);
        Assert.False(pawn.EquipWeapon(WeaponCatalog.CreateWeapon(WeaponId.Longsword)));
        Assert.Equal(0.20, pawn.AttackCooldownRemainingSeconds, precision: 3);

        // Weapon swap unlocks once recovery completes.
        pawn.Step(default, 0.21);
        Assert.False(pawn.IsOnCooldown);
        Assert.True(pawn.CanChangeWeapon);
        Assert.True(pawn.EquipWeapon(WeaponCatalog.CreateWeapon(WeaponId.Longsword)));
        Assert.True(pawn.TryStartAttack());
        Assert.Equal("attack_left", pawn.CurrentAttackAnimation);
    }

    [Fact]
    public void LongCooldownBlocksUnequipAndWeaponSwapWithoutResettingCooldown()
    {
        var slowWeapon = new ConfiguredWeapon(
            WeaponKind.Greatsword,
            cooldownSeconds: 2.0,
            primaryMoves:
            [
                new AttackMove(
                    AnimationNames.Attack,
                    DurationSeconds: 0.20,
                    AttackMotion.None,
                    new MeleeStrikeEffect(0.05, 4.0f, 8.0f)),
            ]);
        var pawn = new PawnState(slowWeapon, FacingDirection.Right);
        Assert.True(pawn.TryStartAttack());

        pawn.Step(default, 0.25);
        Assert.False(pawn.IsAttacking);
        Assert.True(pawn.IsOnCooldown);
        Assert.Equal(2.0, pawn.AttackCooldownRemainingSeconds, precision: 3);

        Assert.False(pawn.CanChangeWeapon);
        Assert.False(pawn.EquipWeapon(new UnarmedWeapon()));
        Assert.Same(slowWeapon, pawn.EquippedWeapon);
        Assert.Equal(2.0, pawn.AttackCooldownRemainingSeconds, precision: 3);

        pawn.Step(default, 1.0);
        Assert.Equal(1.0, pawn.AttackCooldownRemainingSeconds, precision: 3);
        Assert.False(pawn.EquipWeapon(WeaponCatalog.CreateWeapon(WeaponId.Longsword)));
        Assert.Same(slowWeapon, pawn.EquippedWeapon);
        Assert.Equal(1.0, pawn.AttackCooldownRemainingSeconds, precision: 3);

        pawn.Step(default, 1.0);
        Assert.False(pawn.IsOnCooldown);
        Assert.True(pawn.CanChangeWeapon);
        Assert.True(pawn.EquipWeapon(WeaponCatalog.CreateWeapon(WeaponId.Longsword)));
        Assert.True(pawn.TryStartAttack());
    }

    [Fact]
    public void BearClawsStrikeEmitsDamageAndKnockbackAtContactTime()
    {
        var pawn = new PawnState(WeaponCatalog.CreateWeapon(WeaponId.BearClaws), FacingDirection.Left, moveSpeed: 30.0f, maxHealth: 3);
        Assert.True(pawn.TryStartAttack());

        Assert.Null(pawn.Step(default, 0.30).TriggeredEffect);
        PawnStep contact = pawn.Step(default, 0.11);
        var melee = Assert.IsType<MeleeStrikeEffect>(contact.TriggeredEffect);
        Assert.Equal(1, melee.Damage);
        Assert.Equal(12.0f, melee.Knockback);

        Assert.Null(pawn.Step(default, 0.20).TriggeredEffect);
        Assert.True(pawn.IsAttacking);
        PawnStep finish = pawn.Step(default, 0.50);
        Assert.False(pawn.IsAttacking);
        Assert.Equal("idle_left", finish.AnimationName);
    }

    [Fact]
    public void FatalDamageStopsMovementAndCancelsActiveAttack()
    {
        var pawn = new PawnState(WeaponCatalog.CreateWeapon(WeaponId.Greatsword), maxHealth: 2);
        Assert.True(pawn.TryStartAttack());
        Assert.True(pawn.TakeDamage(2));

        Assert.False(pawn.IsAlive);
        Assert.False(pawn.IsAttacking);
        Assert.Equal(Vector2.Zero, pawn.Step(new PawnIntent(Vector2.UnitX)).Velocity);
    }

    [Theory]
    [InlineData(FacingDirection.Left, -10, 0, 30)]
    [InlineData(FacingDirection.Right, 10, 0, 60)]
    [InlineData(FacingDirection.Up, 0, -10, 120)]
    [InlineData(FacingDirection.Down, 0, 10, 60)]
    public void WolfBitePouncesTenPixelsForwardAndTriggersAtPeak(
        FacingDirection facing,
        int expectedX,
        int expectedY,
        int fps)
    {
        var wolf = new PawnState(WeaponCatalog.CreateWeapon(WeaponId.WolfBite), facing, moveSpeed: 52.0f, maxHealth: 2);
        Assert.True(wolf.TryStartAttack());

        // Crouching windup holds position before the forward pounce.
        PawnStep crouch = wolf.Step(default, 0.24);
        Assert.Equal(Vector2.Zero, crouch.Velocity);
        Assert.Null(crouch.TriggeredEffect);

        Vector2 travel = Vector2.Zero;
        int activeSteps = 0;
        int attackId = 0;
        double delta = 1.0 / fps;
        for (int i = 0; i < fps; i++)
        {
            PawnStep step = wolf.Step(default, delta);
            Assert.Equal(facing, step.Facing);
            travel += step.Velocity * (float)delta;
            if (step.TriggeredEffect is SweptMeleeEffect)
            {
                activeSteps++;
                Assert.True(step.AttackId > 0);
                if (attackId == 0)
                {
                    attackId = step.AttackId;
                }
                else
                {
                    Assert.Equal(attackId, step.AttackId);
                }
            }

            if (!wolf.IsAttacking)
            {
                break;
            }
        }

        Assert.True(activeSteps >= 2);
        Assert.False(wolf.IsAttacking);
        Assert.Equal(expectedX, travel.X, precision: 3);
        Assert.Equal(expectedY, travel.Y, precision: 3);
    }

    [Fact]
    public void SpiderVenomLocksAimDirectionAndFiresOnceAtTriggerTime()
    {
        var spider = new PawnState(WeaponCatalog.CreateWeapon(WeaponId.SpiderVenom), FacingDirection.Down, moveSpeed: 42.0f, maxHealth: 2);
        var aim = Vector2.Normalize(new Vector2(60.0f, -50.0f));

        PawnStep start = spider.Step(new PawnIntent(Vector2.Zero, AttackInput.Primary, FacingDirection.Right, aim), 0.10);
        Assert.True(start.AttackStarted);
        Assert.Null(start.TriggeredEffect);
        Assert.Null(start.AimDirection);

        Assert.Null(spider.Step(default, 0.20).TriggeredEffect);

        PawnStep fire = spider.Step(default, 0.06);
        var shot = Assert.IsType<ProjectileShotEffect>(fire.TriggeredEffect);
        Assert.Equal(135.0f, shot.Projectile.Speed);
        Assert.Equal(aim, fire.AimDirection);

        Assert.Null(spider.Step(default, 0.40).TriggeredEffect);
        Assert.True(spider.IsAttacking);

        PawnStep finish = spider.Step(default, 0.50);
        Assert.False(spider.IsAttacking);
        Assert.Equal("idle_right", finish.AnimationName);
    }

    [Fact]
    public void ApplyHoldRootsMovementForTwoSecondsWhileAllowingAttacks()
    {
        var player = new PawnState(WeaponCatalog.CreateWeapon(WeaponId.Longsword), FacingDirection.Right);
        player.ApplyHold(2.0);
        Assert.True(player.IsHeld);

        // Movement is zeroed while held, even with move input or thrust motion, until hold expires.
        PawnStep idleHeld = player.Step(new PawnIntent(Vector2.UnitY), 0.50);
        Assert.Equal(Vector2.Zero, idleHeld.Velocity);
        Assert.Equal(FacingDirection.Down, idleHeld.Facing);
        Assert.True(player.IsHeld);

        Assert.True(player.TryStartAttack(AttackInput.Secondary));
        PawnStep thrustHeld = player.Step(new PawnIntent(Vector2.UnitY), 0.10);
        Assert.Equal(Vector2.Zero, thrustHeld.Velocity);

        player.Step(default, 1.50);
        Assert.False(player.IsHeld);

        PawnStep freeWalk = player.Step(new PawnIntent(Vector2.UnitX), 0.10);
        Assert.True(freeWalk.Velocity.X > 0.0f);
    }

    [Fact]
    public void ClearHoldReleasesImmediately()
    {
        var player = new PawnState(WeaponCatalog.CreateWeapon(WeaponId.Longsword));
        player.ApplyHold(2.0);
        Assert.True(player.IsHeld);

        player.ClearHold();
        Assert.False(player.IsHeld);
        Assert.True(player.Step(new PawnIntent(Vector2.UnitX)).Velocity.X > 0.0f);
    }

    [Fact]
    public void WerewolfClawsUsesInjectedRandomSelectorForEachAttack()
    {
        int nextIndex = 0;
        var werewolf = new PawnState(
            WeaponCatalog.CreateWeapon(WeaponId.WerewolfClaws),
            FacingDirection.Right,
            moveSpeed: 68.0f,
            maxHealth: 4,
            randomIndex: _ => nextIndex++);

        Assert.Equal("attack", werewolf.PreviewPrimaryAttack()!.AnimationPrefix);
        Assert.Equal("attack", werewolf.PreviewPrimaryAttack()!.AnimationPrefix);
        Assert.True(werewolf.TryStartAttack());
        Assert.Equal("attack_right", werewolf.CurrentAttackAnimation);
        werewolf.Step(default, 0.70);
        Assert.False(werewolf.IsAttacking);
        Assert.True(werewolf.IsOnCooldown);
        Assert.False(werewolf.TryStartAttack());

        werewolf.Step(default, 0.40);
        Assert.False(werewolf.IsOnCooldown);

        Assert.True(werewolf.TryStartAttack());
        Assert.Equal("rend_right", werewolf.CurrentAttackAnimation);
        PawnStep rendHit = werewolf.Step(default, 0.40);
        var rendEffect = Assert.IsType<SweptMeleeEffect>(rendHit.TriggeredEffect);
        Assert.Equal(2, rendEffect.Damage);
        werewolf.Step(default, 0.50);
        Assert.True(werewolf.IsOnCooldown);
        werewolf.Step(default, 0.40);
        Assert.False(werewolf.IsOnCooldown);

        Assert.True(werewolf.TryStartAttack());
        Assert.Equal("pounce_right", werewolf.CurrentAttackAnimation);
    }

    [Fact]
    public void WeaponCooldownBlocksImmediateReattackWhileAllowingMovement()
    {
        var pawn = new PawnState(WeaponCatalog.CreateWeapon(WeaponId.Longsword), FacingDirection.Right, moveSpeed: 90.0f);
        Assert.True(pawn.TryStartAttack());

        pawn.Step(default, 0.40);
        Assert.False(pawn.IsAttacking);
        Assert.True(pawn.IsOnCooldown);
        Assert.Equal(0.15, pawn.AttackCooldownRemainingSeconds, precision: 4);
        Assert.False(pawn.TryStartAttack());

        PawnStep cooledWalk = pawn.Step(new PawnIntent(Vector2.UnitX, AttackInput.Primary), 0.05);
        Assert.False(cooledWalk.AttackStarted);
        Assert.Equal(90.0f, cooledWalk.Velocity.X, precision: 3);
        Assert.True(pawn.IsOnCooldown);

        pawn.Step(default, 0.10);
        Assert.False(pawn.IsOnCooldown);

        Assert.True(pawn.TryStartAttack());
        Assert.True(pawn.IsAttacking);
    }

    [Fact]
    public void ZombieBiteReleasesPlayerAfterTwoSecondsAndEntersCooldown()
    {
        var zombie = new PawnState(WeaponCatalog.CreateWeapon(WeaponId.ZombieBite), FacingDirection.Right, moveSpeed: 24.0f, maxHealth: 3);
        var player = new PawnState(WeaponCatalog.CreateWeapon(WeaponId.Longsword), FacingDirection.Left, moveSpeed: 90.0f, maxHealth: 5);

        const double dt = 0.05;
        for (int tick = 0; tick < 40; tick++)
        {
            PawnStep zStep = zombie.Step(new PawnIntent(Vector2.Zero, AttackInput.Primary, FacingDirection.Right), dt);
            if (tick == 0)
            {
                var melee = Assert.IsType<GrabMeleeEffect>(zStep.TriggeredEffect);
                Assert.False(zombie.ReportMeleeContact(hitAny: true));
                player.TakeDamage(melee.Damage);
                player.ApplyHold(melee.HoldDurationSeconds);
            }

            PawnStep pStep = player.Step(new PawnIntent(Vector2.UnitX), dt);
            if (tick <= 38)
            {
                Assert.True(player.IsHeld);
                Assert.Equal(Vector2.Zero, pStep.Velocity);
            }
            else
            {
                Assert.Equal(Vector2.Zero, pStep.Velocity);
            }
        }

        // Immediate 2.00 s grab completes cleanly: hold clears and 1.50 s cooldown starts.
        Assert.False(player.IsHeld);
        Assert.False(zombie.IsAttacking);
        Assert.True(zombie.IsOnCooldown);
        Assert.Equal(1.50, zombie.AttackCooldownRemainingSeconds, precision: 3);

        // Player can walk away freely while Zombie is unable to start another bite during cooldown.
        for (int tick = 0; tick < 20; tick++)
        {
            PawnStep zCooldown = zombie.Step(new PawnIntent(Vector2.Zero, AttackInput.Primary, FacingDirection.Right), dt);
            Assert.False(zCooldown.AttackStarted);
            PawnStep pEscape = player.Step(new PawnIntent(-Vector2.UnitX), dt);
            Assert.True(pEscape.Velocity.X < 0.0f);
        }

        Assert.True(zombie.IsOnCooldown);

        // Once the 1.50 s cooldown finishes, Zombie can bite again.
        zombie.Step(default, 0.50);
        Assert.False(zombie.IsOnCooldown);
        Assert.True(zombie.TryStartAttack());
    }

    [Fact]
    public void MissedGrabEndsAttackAndAppliesCooldown()
    {
        var zombie = new PawnState(WeaponCatalog.CreateWeapon(WeaponId.ZombieBite), FacingDirection.Right);
        Assert.True(zombie.TryStartAttack());
        Assert.True(zombie.IsAttacking);

        Assert.IsType<GrabMeleeEffect>(zombie.Step(default).TriggeredEffect);
        Assert.True(zombie.ReportMeleeContact(hitAny: false));

        Assert.False(zombie.IsAttacking);
        Assert.True(zombie.IsOnCooldown);
        Assert.Equal(1.50, zombie.AttackCooldownRemainingSeconds, precision: 3);
        Assert.False(zombie.TryStartAttack());
    }

    [Fact]
    public void GrabWithAbortOnMissFalseDoesNotAbortAttackWhenMissing()
    {
        var stunSwing = new ConfiguredWeapon(
            WeaponKind.BearClaws,
            cooldownSeconds: 0.50,
            primaryMoves:
            [
                new AttackMove(
                    AnimationNames.Attack,
                    DurationSeconds: 0.50,
                    AttackMotion.None,
                    new GrabMeleeEffect(0.10, 4.0f, 8.0f, HoldDurationSeconds: 0.60, AbortOnMiss: false)),
            ]);
        var pawn = new PawnState(stunSwing, FacingDirection.Right);
        Assert.True(pawn.TryStartAttack());

        PawnStep trigger = pawn.Step(default, 0.15);
        Assert.IsType<GrabMeleeEffect>(trigger.TriggeredEffect);
        Assert.False(pawn.ReportMeleeContact(hitAny: false));
        Assert.True(pawn.IsAttacking);
        Assert.False(pawn.IsOnCooldown);
    }

    [Fact]
    public void SweptAndGrabEffectsRejectNonPositiveDurations()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SweptMeleeEffect(0.1, 4.0f, 8.0f, ActiveDurationSeconds: 0.0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new GrabMeleeEffect(0.0, 2.0f, 5.0f, HoldDurationSeconds: 0.0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SweptGrabMeleeEffect(0.0, 2.0f, 5.0f, ActiveDurationSeconds: 0.0, HoldDurationSeconds: 1.0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SweptGrabMeleeEffect(0.0, 2.0f, 5.0f, ActiveDurationSeconds: 0.2, HoldDurationSeconds: 0.0));
    }

    [Fact]
    public void ContinuousMeleeClipsStepFractionsAndIncrementsAttackIdPerAttack()
    {
        var weapon = new ConfiguredWeapon(
            WeaponKind.WolfBite,
            cooldownSeconds: 0.10,
            primaryMoves:
            [
                new AttackMove(
                    AnimationNames.Attack,
                    DurationSeconds: 0.30,
                    new AttackMotion(WindupSeconds: 0.05, DriveSeconds: 0.15, Distance: 15.0f),
                    new SweptMeleeEffect(0.05, 4.0f, 8.0f, ActiveDurationSeconds: 0.15)),
            ]);
        var pawn = new PawnState(weapon, FacingDirection.Right);

        // Straddle window start (0.00 -> 0.10 touches [0.05, 0.10] => start 0.5, end 1.0).
        PawnStep enter = pawn.Step(new PawnIntent(Vector2.Zero, AttackInput.Primary), 0.10);
        int firstId = enter.AttackId;
        Assert.True(firstId > 0);
        Assert.Equal(0.5f, enter.EffectStartFraction, precision: 3);
        Assert.Equal(1.0f, enter.EffectEndFraction, precision: 3);

        // Straddle window end (0.10 -> 0.25 touches [0.10, 0.20] => start 0.0, end 0.6667).
        PawnStep exit = pawn.Step(default, 0.15);
        Assert.Equal(firstId, exit.AttackId);
        Assert.Equal(0.0f, exit.EffectStartFraction, precision: 3);
        Assert.Equal(2.0f / 3.0f, exit.EffectEndFraction, precision: 3);

        // Post-active recovery emits no effect.
        PawnStep recovery = pawn.Step(default, 0.05);
        Assert.Null(recovery.TriggeredEffect);
        Assert.Equal(0, recovery.AttackId);
        Assert.False(pawn.IsAttacking);

        // Clear cooldown and start a second attack via TryStartAttack -> strictly higher AttackId.
        pawn.Step(default, 0.10);
        Assert.True(pawn.TryStartAttack());
        PawnStep second = pawn.Step(default, 0.10);
        Assert.True(second.AttackId > firstId);
    }

    [Fact]
    public void ContinuousGrabWaitsForActiveWindowBeforeAbortingOnMiss()
    {
        var grabber = new ConfiguredWeapon(
            WeaponKind.ZombieBite,
            cooldownSeconds: 0.50,
            primaryMoves:
            [
                new AttackMove(
                    AnimationNames.Attack,
                    DurationSeconds: 0.40,
                    new AttackMotion(0.0, 0.20, 12.0f),
                    new SweptGrabMeleeEffect(0.0, 2.0f, 6.0f, ActiveDurationSeconds: 0.20, HoldDurationSeconds: 1.0, AbortOnMiss: true)),
            ]);
        var pawn = new PawnState(grabber, FacingDirection.Right);
        Assert.True(pawn.TryStartAttack());

        // Mid-window miss keeps the lunge alive.
        PawnStep first = pawn.Step(default, 0.10);
        Assert.NotNull(first.TriggeredEffect);
        Assert.False(pawn.ReportMeleeContact(hitAny: false));
        Assert.True(pawn.IsAttacking);

        // Reaching ActiveEndSeconds (0.20) with no hit across the window aborts into cooldown.
        PawnStep windowEnd = pawn.Step(default, 0.10);
        Assert.NotNull(windowEnd.TriggeredEffect);
        Assert.True(pawn.ReportMeleeContact(hitAny: false));
        Assert.False(pawn.IsAttacking);
        Assert.True(pawn.IsOnCooldown);
    }

    [Fact]
    public void MultiEffectMoveTriggersMeleeThenProjectileSequentially()
    {
        var swipe = new MeleeStrikeEffect(0.075, 5.0f, 15.0f, Damage: 1, Knockback: 6.0f);
        var throwDagger = new ProjectileShotEffect(0.225, new ProjectileSpec(210.0f, 1.4, Damage: 1, Knockback: 4.0f));
        var move = new AttackMove(
            AnimationNames.SwipeThrow,
            DurationSeconds: 0.50,
            new AttackMotion(0.075, 0.075, 4.0f),
            [swipe, throwDagger]);
        var weapon = new ConfiguredWeapon(WeaponKind.Longsword, 0.15, secondaryMoves: [move]);
        var pawn = new PawnState(weapon, FacingDirection.Right);

        Assert.True(pawn.TryStartAttack(AttackInput.Secondary));
        PawnStep first = pawn.Step(default, 0.10);
        Assert.Equal(swipe, Assert.Single(first.AllTriggeredEffects).Effect);
        int attackId = first.AttackId;
        Assert.True(attackId > 0);

        PawnStep mid = pawn.Step(default, 0.10);
        Assert.Empty(mid.AllTriggeredEffects);

        PawnStep second = pawn.Step(default, 0.05);
        Assert.Equal(throwDagger, Assert.Single(second.AllTriggeredEffects).Effect);
        Assert.Equal(attackId, second.AttackId);

        PawnStep rest = pawn.Step(default, 0.25);
        Assert.Empty(rest.AllTriggeredEffects);
        Assert.False(pawn.IsAttacking);

        // Coarse tick spanning both triggers emits both effects cleanly once each.
        pawn.Step(default, 0.20);
        Assert.True(pawn.TryStartAttack(AttackInput.Secondary));
        PawnStep coarse = pawn.Step(default, 0.50);
        Assert.Equal(2, coarse.AllTriggeredEffects.Count);
        Assert.Equal(swipe, coarse.AllTriggeredEffects[0].Effect);
        Assert.Equal(throwDagger, coarse.AllTriggeredEffects[1].Effect);

        var copy = new AttackMove(
            AnimationNames.SwipeThrow,
            DurationSeconds: 0.50,
            new AttackMotion(0.075, 0.075, 4.0f),
            [swipe, throwDagger]);
        Assert.Equal(move, copy);
        Assert.Equal(move.GetHashCode(), copy.GetHashCode());
    }

    [Fact]
    public void ShockwaveEffectValidatesBoundsAndTriggersAfterMeleeStrike()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ShockwaveEffect(0.25, 8.0f, radius: 0.0f));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ShockwaveEffect(0.25, 8.0f, radius: 24.0f, damage: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ShockwaveEffect(0.25, 8.0f, radius: 24.0f, knockback: -0.5f));

        var direct = new MeleeStrikeEffect(0.20, 8.0f, 12.0f, Damage: 2, Knockback: 12.0f);
        var shockwave = new ShockwaveEffect(0.25, 8.0f, 24.0f, damage: 1, knockback: 10.0f);
        var move = new AttackMove(
            AnimationNames.GroundSlam,
            DurationSeconds: 0.60,
            new AttackMotion(0.125, 0.075, 5.0f),
            [direct, shockwave]);
        var weapon = new ConfiguredWeapon(WeaponKind.Greatsword, 0.25, secondaryMoves: [move]);
        var pawn = new PawnState(weapon, FacingDirection.Right);

        Assert.True(pawn.TryStartAttack(AttackInput.Secondary));
        PawnStep directStep = pawn.Step(default, 0.20);
        Assert.Equal(direct, Assert.Single(directStep.AllTriggeredEffects).Effect);

        PawnStep waveStep = pawn.Step(default, 0.05);
        Assert.Equal(shockwave, Assert.Single(waveStep.AllTriggeredEffects).Effect);
        Assert.Equal(directStep.AttackId, waveStep.AttackId);
    }
}
