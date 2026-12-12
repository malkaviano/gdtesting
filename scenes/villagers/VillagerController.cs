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

    /// <summary>Seconds of ordinary walking and resting between routines. Zero disables routines.</summary>
    [Export(PropertyHint.Range, "0,60,0.1,or_greater,suffix:s")]
    public double RoutineIntervalSeconds { get; set; }

    protected readonly record struct RoutineStop(
        Vector2 Offset, FacingDirection Facing, double Seconds, string? Animation = null);

    protected virtual IReadOnlyList<RoutineStop> Routine => [];

    private Vector2 _home;
    private bool _returning;
    private double _pauseRemaining;
    private double _ordinaryTime;
    private int _stopIndex = -1;

    public bool InRoutine => _stopIndex >= 0;
    public override string? IdleAnimationOverride =>
        InRoutine && _pauseRemaining > 0 ? Routine[_stopIndex].Animation : null;

    public override void Attach(Pawn pawn)
    {
        base.Attach(pawn);
        _home = pawn.GlobalPosition;
        _returning = false;
        _pauseRemaining = PauseSeconds;
        _ordinaryTime = 0;
        _stopIndex = -1;
        pawn.SetFacing(FacingDirection.Down);
    }

    public override PawnIntent ReadIntent(Pawn pawn, double delta)
    {
        if (!InRoutine && RoutineIntervalSeconds > 0 && Routine.Count > 0)
        {
            _ordinaryTime += delta;
            if (_ordinaryTime >= RoutineIntervalSeconds)
            {
                _stopIndex = 0;
                _pauseRemaining = 0;
            }
        }

        if (_pauseRemaining > 0)
        {
            _pauseRemaining -= delta;
            if (InRoutine && _pauseRemaining <= 0)
            {
                _stopIndex++;
                if (_stopIndex == Routine.Count)
                {
                    return ResumeWalk();
                }
            }

            return default;
        }

        Vector2 destination = _returning ? _home : _home + WalkOffset;
        if (InRoutine)
        {
            destination = _home + Routine[_stopIndex].Offset;
        }

        Vector2 remaining = destination - pawn.GlobalPosition;
        Vector2 direction = remaining.Normalized();
        float step = pawn.MoveSpeed * (float)delta;

        bool arrived = remaining.Length() <= step / 2;
        if (!arrived && !pawn.TestMove(pawn.GlobalTransform, direction * step))
        {
            return new PawnIntent(new(direction.X, direction.Y));
        }

        if (InRoutine)
        {
            // Never perform a task away from its destination if the path is blocked.
            if (!arrived)
            {
                return ResumeWalk();
            }

            RoutineStop stop = Routine[_stopIndex];
            _pauseRemaining = stop.Seconds;
            return new PawnIntent(default, DesiredFacing: stop.Facing);
        }

        _returning = !_returning;
        _pauseRemaining = PauseSeconds;
        return new PawnIntent(default, DesiredFacing: FacingDirection.Down);
    }

    private PawnIntent ResumeWalk()
    {
        _stopIndex = -1;
        _ordinaryTime = 0;
        _returning = true;
        _pauseRemaining = 0;
        return new PawnIntent(default, DesiredFacing: FacingDirection.Down);
    }
}
