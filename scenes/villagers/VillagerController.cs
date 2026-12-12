using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.Pawns;

namespace GdTesting.Scenes.Villagers;

/// <summary>Walks a short route from the spawn point, resting at either end.</summary>
public partial class VillagerController : PawnController
{
    [Export]
    public Vector2 WalkOffset { get; set; }

    [Export]
    public double PauseSeconds { get; set; } = 2.0;

    private Vector2 _home;
    private bool _returning;
    private double _pauseRemaining;

    public override void Attach(Pawn pawn)
    {
        base.Attach(pawn);
        _home = pawn.GlobalPosition;
        _returning = false;
        _pauseRemaining = PauseSeconds;
        pawn.SetFacing(FacingDirection.Down);
    }

    public override PawnIntent ReadIntent(Pawn pawn, double delta)
    {
        if (_pauseRemaining > 0)
        {
            _pauseRemaining -= delta;
            return default;
        }

        Vector2 target = _returning ? _home : _home + WalkOffset;
        Vector2 remaining = target - pawn.GlobalPosition;
        Vector2 direction = remaining.Normalized();
        float step = pawn.MoveSpeed * (float)delta;

        // Turn back if the player steps into the route.
        if (remaining.Length() <= step / 2 || pawn.TestMove(pawn.GlobalTransform, direction * step))
        {
            _returning = !_returning;
            _pauseRemaining = PauseSeconds;
            return new PawnIntent(default, DesiredFacing: FacingDirection.Down);
        }

        return new PawnIntent(new(direction.X, direction.Y));
    }
}
