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
}
