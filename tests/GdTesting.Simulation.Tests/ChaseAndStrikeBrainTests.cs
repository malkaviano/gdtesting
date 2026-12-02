using System.Numerics;
using GdTesting.Simulation;
using GdTesting.Simulation.AI;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Pawns;
using GdTesting.Simulation.Tests.Weapons;
using GdTesting.Simulation.Weapons;
using Xunit;

namespace GdTesting.Simulation.Tests;

public sealed class ChaseAndStrikeBrainTests
{
    [Theory]
    [InlineData(FacingDirection.Left, -23, 22, 0, 1)]
    [InlineData(FacingDirection.Down, -22, 23, -1, 0)]
    [InlineData(FacingDirection.Left, -23, 0.5f, -1, 0)]
    public void UnreachableStrikeAlignsAcrossFacingThenAdvances(
        FacingDirection facing, float x, float y, float moveX, float moveY)
    {
        var intent = ChaseAndStrikeBrain.AlignForStrike(new Vector2(x, y), facing, stepDistance: 0.5);

        Assert.Null(intent.Attack);
        Assert.Equal(facing, intent.DesiredFacing);
        Assert.Equal(new Vector2(moveX, moveY), intent.MoveDirection);
    }

    [Fact]
    public void ChasesOutsideRangeThenFacesAndStrikesInsideRange()
    {
        var bear = new PawnState(new BearClawsWeapon(), FacingDirection.Left, moveSpeed: 30.0f, maxHealth: 3);

        PawnIntent chase = ChaseAndStrikeBrain.Decide(new Vector2(100.0f, 0.0f), surfaceDistance: 25.0f, engagementRange: 10.0f);
        Assert.Null(chase.Attack);
        Assert.Equal(FacingDirection.Right, chase.DesiredFacing);
        Assert.True(bear.Step(chase, 0.1).Velocity.X > 0.0f);

        // Even with a large center-to-center distance (asymmetric collider), small surface gap triggers strike.
        PawnIntent strike = ChaseAndStrikeBrain.Decide(new Vector2(-36.0f, 0.0f), surfaceDistance: 0.08f, engagementRange: 10.0f);
        Assert.Equal(AttackInput.Primary, strike.Attack);
        Assert.Equal(FacingDirection.Left, strike.DesiredFacing);
        Assert.Equal(-Vector2.UnitX, strike.AimDirection);

        // Passing an explicit weapon engagement range switches between ranged strike and tight chase.
        PawnIntent rangedStrike = ChaseAndStrikeBrain.Decide(new Vector2(60.0f, 0.0f), surfaceDistance: 50.0f, engagementRange: 90.0f);
        Assert.Equal(AttackInput.Primary, rangedStrike.Attack);
        PawnIntent tightChase = ChaseAndStrikeBrain.Decide(new Vector2(60.0f, 0.0f), surfaceDistance: 5.0f, engagementRange: 3.0f);
        Assert.Null(tightChase.Attack);
        Assert.True(tightChase.MoveDirection.X > 0.0f);

        PawnIntent diagonal = ChaseAndStrikeBrain.Decide(new Vector2(3.0f, -4.0f), surfaceDistance: 5.0f, engagementRange: 10.0f);
        Assert.Equal(AttackInput.Primary, diagonal.Attack);
        Assert.Equal(FacingDirection.Up, diagonal.DesiredFacing);
        Assert.Equal(new Vector2(0.6f, -0.8f), diagonal.AimDirection);

        PawnStep start = bear.Step(strike, 0.2);
        Assert.Equal(Vector2.Zero, start.Velocity);
        Assert.True(start.AttackStarted);
        Assert.Null(start.TriggeredEffect);

        PawnStep contact = bear.Step(
            ChaseAndStrikeBrain.Decide(new Vector2(-36.0f, 0.0f), surfaceDistance: 0.08f, engagementRange: 10.0f),
            0.21);
        Assert.IsType<MeleeStrikeEffect>(contact.TriggeredEffect);
        Assert.Null(
            bear.Step(
                ChaseAndStrikeBrain.Decide(new Vector2(-36.0f, 0.0f), surfaceDistance: 0.08f, engagementRange: 10.0f),
                0.15).TriggeredEffect);
    }

    [Fact]
    public void RejectsNegativeDistanceOrEngagementRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ChaseAndStrikeBrain.Decide(Vector2.UnitX, surfaceDistance: -0.1f, engagementRange: 10.0f));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ChaseAndStrikeBrain.Decide(Vector2.UnitX, surfaceDistance: 1.0f, engagementRange: -1.0f));
    }
}
