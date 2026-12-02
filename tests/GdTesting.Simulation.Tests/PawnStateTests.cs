using System.Numerics;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Pawns;
using GdTesting.Simulation.Weapons;
using Xunit;

namespace GdTesting.Simulation.Tests;

public sealed class PawnStateTests
{
    [Fact]
    public void DefaultsToUnarmedAliveFacingDownIdle()
    {
        var pawn = new PawnState();

        Assert.IsType<UnarmedWeapon>(pawn.EquippedWeapon);
        Assert.False(pawn.CanAttack);
        Assert.True(pawn.IsAlive);
        Assert.Equal(FacingDirection.Down, pawn.Facing);
        Assert.False(pawn.IsAttacking);
        Assert.Equal("idle_down", pawn.CurrentIdleAnimation);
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
        var pawn = new PawnState(new LongswordWeapon(), FacingDirection.Right);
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
        var pawn = new PawnState(new LongswordWeapon(), facing);
        Assert.True(pawn.TryStartAttack(AttackInput.Secondary));
        Assert.False(pawn.TryStartAttack());

        PawnStep windup = pawn.Step(new PawnIntent(Vector2.One), 0.05);
        Assert.Equal(Vector2.Zero, windup.Velocity);
        Assert.Null(windup.TriggeredEffect);

        Vector2 travel = Vector2.Zero;
        int triggers = 0;
        double delta = 1.0 / fps;
        for (int i = 0; i < fps / 2; i++)
        {
            PawnStep step = pawn.Step(new PawnIntent(Vector2.One), delta);
            Assert.Equal(facing, step.Facing);
            travel += step.Velocity * (float)delta;
            if (step.TriggeredEffect is MeleeStrikeEffect)
            {
                triggers++;
            }

            if (!pawn.IsAttacking)
            {
                break;
            }
        }

        Assert.Equal(1, triggers);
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
        var pawn = new PawnState(new CrossbowWeapon(), facing);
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
    public void GreatswordWhirlwindLocksFacingUntilDurationOrWeaponSwap()
    {
        var pawn = new PawnState(new GreatswordWeapon(), FacingDirection.Left);
        Assert.True(pawn.TryStartAttack(AttackInput.Secondary));

        PawnStep during = pawn.Step(new PawnIntent(Vector2.UnitY), 0.05);
        Assert.Equal(new PawnStep(Vector2.Zero, FacingDirection.Left, "whirlwind_left"), during);

        pawn.EquipWeapon(new LongswordWeapon());
        Assert.False(pawn.IsAttacking);
        Assert.True(pawn.TryStartAttack());
        Assert.Equal("attack_left", pawn.CurrentAttackAnimation);
    }

    [Fact]
    public void BearClawsStrikeEmitsDamageAndKnockbackAtContactTime()
    {
        var pawn = new PawnState(new BearClawsWeapon(), FacingDirection.Left, moveSpeed: 30.0f, maxHealth: 3);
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
        var pawn = new PawnState(new GreatswordWeapon(), maxHealth: 2);
        Assert.True(pawn.TryStartAttack());
        Assert.True(pawn.TakeDamage(2));

        Assert.False(pawn.IsAlive);
        Assert.False(pawn.IsAttacking);
        Assert.Equal(Vector2.Zero, pawn.Step(new PawnIntent(Vector2.UnitX)).Velocity);
    }

    [Theory]
    [InlineData(FacingDirection.Left, -16, 0, 30)]
    [InlineData(FacingDirection.Right, 16, 0, 60)]
    [InlineData(FacingDirection.Up, 0, -16, 120)]
    [InlineData(FacingDirection.Down, 0, 16, 60)]
    public void WolfBitePouncesSixteenPixelsForwardAndTriggersAtPeak(
        FacingDirection facing,
        int expectedX,
        int expectedY,
        int fps)
    {
        var wolf = new PawnState(new WolfBiteWeapon(), facing, moveSpeed: 52.0f, maxHealth: 2);
        Assert.True(wolf.TryStartAttack());

        // Crouching windup holds position before the forward pounce.
        PawnStep crouch = wolf.Step(default, 0.24);
        Assert.Equal(Vector2.Zero, crouch.Velocity);
        Assert.Null(crouch.TriggeredEffect);

        Vector2 travel = Vector2.Zero;
        int bites = 0;
        double delta = 1.0 / fps;
        for (int i = 0; i < fps; i++)
        {
            PawnStep step = wolf.Step(default, delta);
            Assert.Equal(facing, step.Facing);
            travel += step.Velocity * (float)delta;
            if (step.TriggeredEffect is MeleeStrikeEffect)
            {
                bites++;
            }

            if (!wolf.IsAttacking)
            {
                break;
            }
        }

        Assert.Equal(1, bites);
        Assert.False(wolf.IsAttacking);
        Assert.Equal(expectedX, travel.X, precision: 3);
        Assert.Equal(expectedY, travel.Y, precision: 3);
    }

    [Fact]
    public void SpiderVenomLocksAimDirectionAndFiresOnceAtTriggerTime()
    {
        var spider = new PawnState(new SpiderVenomWeapon(), FacingDirection.Down, moveSpeed: 42.0f, maxHealth: 2);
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
        var player = new PawnState(new LongswordWeapon(), FacingDirection.Right);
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
        var player = new PawnState(new LongswordWeapon());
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
            new WerewolfClawsWeapon(),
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
        var rendEffect = Assert.IsType<MeleeStrikeEffect>(rendHit.TriggeredEffect);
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
        var pawn = new PawnState(new LongswordWeapon(), FacingDirection.Right, moveSpeed: 90.0f);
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
        var zombie = new PawnState(new ZombieBiteWeapon(), FacingDirection.Right, moveSpeed: 24.0f, maxHealth: 3);
        var player = new PawnState(new LongswordWeapon(), FacingDirection.Left, moveSpeed: 90.0f, maxHealth: 5);

        const double dt = 0.05;
        for (int tick = 0; tick < 40; tick++)
        {
            PawnStep zStep = zombie.Step(new PawnIntent(Vector2.Zero, AttackInput.Primary, FacingDirection.Right), dt);
            if (tick == 0)
            {
                var melee = Assert.IsType<MeleeStrikeEffect>(zStep.TriggeredEffect);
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
        var zombie = new PawnState(new ZombieBiteWeapon(), FacingDirection.Right);
        Assert.True(zombie.TryStartAttack());
        Assert.True(zombie.IsAttacking);

        Assert.IsType<MeleeStrikeEffect>(zombie.Step(default).TriggeredEffect);
        Assert.True(zombie.ReportMeleeContact(hitAny: false));

        Assert.False(zombie.IsAttacking);
        Assert.True(zombie.IsOnCooldown);
        Assert.Equal(1.50, zombie.AttackCooldownRemainingSeconds, precision: 3);
        Assert.False(zombie.TryStartAttack());
    }
}
