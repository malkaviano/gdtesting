using System.Numerics;
using GdTesting.Simulation;
using Xunit;

namespace GdTesting.Simulation.Tests;

public sealed class PlayerControllerStateTests
{
    [Fact]
    public void DefaultsToGreatsword2HFacingDownIdle()
    {
        var state = new PlayerControllerState();

        Assert.Equal(WeaponStance.Greatsword2H, state.Stance);
        Assert.True(state.HasWeapon);
        Assert.Equal(FacingDirection.Down, state.Facing);
        Assert.False(state.IsAttacking);
        Assert.Equal("idle_down", state.CurrentIdleAnimation);
    }

    [Theory]
    [InlineData(1.0f, 0.0f, FacingDirection.Right, "walk_right")]
    [InlineData(-1.0f, 0.0f, FacingDirection.Left, "walk_left")]
    [InlineData(0.0f, 1.0f, FacingDirection.Down, "walk_down")]
    [InlineData(0.0f, -1.0f, FacingDirection.Up, "walk_up")]
    [InlineData(0.8f, 0.4f, FacingDirection.Right, "walk_right")]
    [InlineData(0.5f, 0.5f, FacingDirection.Down, "walk_down")]
    public void StepMovementResolvesCardinalFacingAndWalkAnimation(
        float x,
        float y,
        FacingDirection expectedFacing,
        string expectedAnimation)
    {
        var state = new PlayerControllerState();

        MovementStep step = state.StepMovement(new Vector2(x, y));

        Assert.Equal(expectedFacing, step.Facing);
        Assert.Equal(expectedAnimation, step.AnimationName);
        Assert.True(step.Velocity.Length() > 0.0f);
    }

    [Fact]
    public void StepMovementClampsDiagonalInputToMoveSpeed()
    {
        var state = new PlayerControllerState(moveSpeed: 90.0f);

        MovementStep step = state.StepMovement(new Vector2(1.0f, 1.0f));

        Assert.Equal(90.0f, step.Velocity.Length(), precision: 3);
    }

    [Fact]
    public void StepMovementReturnsIdleWithLastFacingWhenInputIsZero()
    {
        var state = new PlayerControllerState();
        state.StepMovement(new Vector2(-1.0f, 0.0f));

        MovementStep idle = state.StepMovement(Vector2.Zero);

        Assert.Equal(Vector2.Zero, idle.Velocity);
        Assert.Equal(FacingDirection.Left, idle.Facing);
        Assert.Equal("idle_left", idle.AnimationName);
    }

    [Fact]
    public void TryStartAttackFailsWhenUnarmed()
    {
        var state = new PlayerControllerState(initialStance: WeaponStance.Unarmed);

        Assert.False(state.HasWeapon);
        Assert.False(state.TryStartAttack());
        Assert.False(state.IsAttacking);
    }

    [Fact]
    public void AttackLocksMovementUntilCompleted()
    {
        var state = new PlayerControllerState(initialStance: WeaponStance.Longsword1H, initialFacing: FacingDirection.Right);

        Assert.True(state.TryStartAttack());
        Assert.False(state.TryStartAttack());

        MovementStep duringAttack = state.StepMovement(new Vector2(0.0f, 1.0f));
        Assert.Equal(Vector2.Zero, duringAttack.Velocity);
        Assert.Equal(FacingDirection.Right, duringAttack.Facing);
        Assert.Equal("attack_right", duringAttack.AnimationName);

        Assert.True(state.CompleteAttack());
        Assert.False(state.CompleteAttack());

        MovementStep afterAttack = state.StepMovement(new Vector2(0.0f, 1.0f));
        Assert.Equal(FacingDirection.Down, afterAttack.Facing);
        Assert.Equal("walk_down", afterAttack.AnimationName);
        Assert.Equal(new Vector2(0.0f, 90.0f), afterAttack.Velocity);
    }

    [Fact]
    public void UnarmedIgnoresSecondaryAttack()
    {
        var state = new PlayerControllerState(WeaponStance.Unarmed);
        Assert.False(state.TryStartAttack(AttackInput.Secondary));
        Assert.False(state.IsAttacking);
    }

    [Theory]
    [InlineData(FacingDirection.Left, -8, 0, 30)]
    [InlineData(FacingDirection.Right, 8, 0, 60)]
    [InlineData(FacingDirection.Up, 0, -8, 120)]
    [InlineData(FacingDirection.Down, 0, 8, 45)]
    public void ThrustStepsEightPixelsInLockedFacing(FacingDirection facing, int x, int y, int fps)
    {
        var state = new PlayerControllerState(WeaponStance.Longsword1H, facing);
        Assert.True(state.TryStartAttack(AttackInput.Secondary));
        Assert.False(state.TryStartAttack());
        Assert.Equal(Vector2.Zero, state.StepMovement(Vector2.One, 0.05).Velocity);
        Vector2 travel = Vector2.Zero;
        double delta = 1.0 / fps;
        for (int i = 0; i < fps / 4; i++)
        {
            var step = state.StepMovement(Vector2.One, delta);
            Assert.Equal(facing, step.Facing);
            Assert.Equal($"thrust_{facing.ToAnimationSuffix()}", step.AnimationName);
            travel += step.Velocity * (float)delta;
        }
        Assert.Equal(x, travel.X, precision: 3);
        Assert.Equal(y, travel.Y, precision: 3);
        Assert.True(state.CompleteAttack());
    }

    [Theory]
    [InlineData(FacingDirection.Up, 0, 24, 30)]
    [InlineData(FacingDirection.Down, 0, -24, 60)]
    [InlineData(FacingDirection.Left, 24, 0, 90)]
    [InlineData(FacingDirection.Right, -24, 0, 120)]
    public void BackstepMovesOppositeTheLockedAimAfterCrouching(FacingDirection facing, int x, int y, int fps)
    {
        var state = new PlayerControllerState(WeaponStance.Crossbow, facing);
        Assert.True(state.TryStartAttack(AttackInput.Secondary));
        Assert.False(state.TryStartAttack());
        Assert.Equal(Vector2.Zero, state.StepMovement(Vector2.One, 0.075).Velocity);

        Vector2 travel = Vector2.Zero;
        double delta = 1.0 / fps;
        for (int i = 0; i < fps / 4; i++)
        {
            var step = state.StepMovement(Vector2.One, delta);
            Assert.Equal(facing, step.Facing);
            travel += step.Velocity * (float)delta;
        }
        Assert.Equal(x, travel.X, precision: 3);
        Assert.Equal(y, travel.Y, precision: 3);
        state.SwitchStance(WeaponStance.Unarmed);
        Assert.Null(state.BoltReleaseFrame);
    }

    [Fact]
    public void WhirlwindLocksFacingAndMovementUntilStanceChanges()
    {
        var state = new PlayerControllerState(initialFacing: FacingDirection.Left);
        Assert.True(state.TryStartAttack(AttackInput.Secondary));
        Assert.False(state.TryStartAttack());
        Assert.Equal(new MovementStep(Vector2.Zero, FacingDirection.Left, "whirlwind_left"),
            state.StepMovement(Vector2.UnitY));

        state.SwitchStance(WeaponStance.Longsword1H);
        Assert.True(state.TryStartAttack());
        Assert.Equal("attack_left", state.CurrentAttackAnimation);
    }

    [Fact]
    public void SwitchStanceCancelsActiveAttackAndUpdatesHasWeapon()
    {
        var state = new PlayerControllerState(initialStance: WeaponStance.Crossbow);
        Assert.True(state.TryStartAttack());

        state.SwitchStance(WeaponStance.Unarmed);

        Assert.False(state.IsAttacking);
        Assert.False(state.HasWeapon);
        Assert.Equal(WeaponStance.Unarmed, state.Stance);
    }
}
