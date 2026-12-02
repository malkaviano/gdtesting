using System.Numerics;
using GdTesting.Simulation;
using GdTesting.Simulation.AI;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Pawns;
using GdTesting.Simulation.Weapons;
using Xunit;

namespace GdTesting.Simulation.Tests;

public sealed class ChaseAndStrikeBrainTests
{
    [Fact]
    public void ChasesOutsideRangeThenFacesAndStrikesInsideRange()
    {
        var brain = new ChaseAndStrikeBrain(engagementRange: 10.0f);
        var bear = new PawnState(new BearClawsWeapon(), FacingDirection.Left, moveSpeed: 30.0f, maxHealth: 3);

        PawnIntent chase = brain.Decide(new Vector2(100.0f, 0.0f), surfaceDistance: 25.0f);
        Assert.Null(chase.Attack);
        Assert.Equal(FacingDirection.Right, chase.DesiredFacing);
        Assert.True(bear.Step(chase, 0.1).Velocity.X > 0.0f);

        // Even with a large center-to-center distance (asymmetric collider), small surface gap triggers strike.
        PawnIntent strike = brain.Decide(new Vector2(-36.0f, 0.0f), surfaceDistance: 0.08f);
        Assert.Equal(AttackInput.Primary, strike.Attack);
        Assert.Equal(FacingDirection.Left, strike.DesiredFacing);

        PawnStep start = bear.Step(strike, 0.2);
        Assert.Equal(Vector2.Zero, start.Velocity);
        Assert.True(start.AttackStarted);
        Assert.Null(start.TriggeredEffect);

        PawnStep contact = bear.Step(brain.Decide(new Vector2(-36.0f, 0.0f), surfaceDistance: 0.08f), 0.21);
        Assert.IsType<MeleeStrikeEffect>(contact.TriggeredEffect);
        Assert.Null(bear.Step(brain.Decide(new Vector2(-36.0f, 0.0f), surfaceDistance: 0.08f), 0.15).TriggeredEffect);
    }
}
