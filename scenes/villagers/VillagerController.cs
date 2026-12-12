using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.Pawns;

namespace GdTesting.Scenes.Villagers;

/// <summary>Walks a short route from the spawn point, resting at either end.</summary>
public partial class VillagerController : PawnController
{
    [ExportGroup("Idle and Movement")]
    [Export]
    public Vector2 WalkOffset { get; set; }

    /// <summary>Time spent idle at each end of the ordinary walk.</summary>
    [Export(PropertyHint.Range, "0,60,0.1,or_greater,suffix:s")]
    public double PauseSeconds { get; set; } = 2.0;

    /// <summary>Seconds of ordinary walking and resting between routines. Zero disables routines.</summary>
    [Export(PropertyHint.Range, "0,60,0.1,or_greater,suffix:s")]
    public double RoutineIntervalSeconds { get; set; }

    /// <summary>Time the special animation loops at each activity stop, excluding travel.</summary>
    [ExportGroup("Special Loop")]
    [Export(PropertyHint.Range, "0.1,60,0.1,or_greater,suffix:s")]
    public double SpecialLoopSeconds { get; set; } = 1.0;

    protected readonly record struct RoutineStop(
        Vector2 Offset, FacingDirection Facing, double Seconds, string? Animation = null);

    /// <summary>Read the current Inspector values when starting each stop. Null ends the route.</summary>
    protected virtual RoutineStop? GetRoutineStop(int index) => null;

    private Vector2 _home;
    private bool _returning;
    private double _pauseRemaining;
    private double _ordinaryTime;
    private int _stopIndex;
    private RoutineStop? _stop;

    public bool InRoutine => _stop.HasValue;
    public override string? IdleAnimationOverride =>
        _pauseRemaining > 0 ? _stop?.Animation : null;

    public override void Attach(Pawn pawn)
    {
        base.Attach(pawn);
        _home = pawn.GlobalPosition;
        _returning = false;
        _pauseRemaining = PauseSeconds;
        _ordinaryTime = 0;
        _stop = null;
        pawn.SetFacing(FacingDirection.Down);
    }

    public override PawnIntent ReadIntent(Pawn pawn, double delta)
    {
        if (!InRoutine && RoutineIntervalSeconds > 0)
        {
            _ordinaryTime += delta;
            if (_ordinaryTime >= RoutineIntervalSeconds)
            {
                _ordinaryTime = 0;
                _stopIndex = 0;
                _stop = GetRoutineStop(_stopIndex);
                if (InRoutine)
                {
                    _pauseRemaining = 0;
                }
            }
        }

        if (_pauseRemaining > 0)
        {
            _pauseRemaining -= delta;
            if (InRoutine && _pauseRemaining <= 0)
            {
                _stop = GetRoutineStop(++_stopIndex);
                if (!InRoutine)
                {
                    return ResumeWalk();
                }
            }

            return default;
        }

        Vector2 destination = _home + (_stop?.Offset ?? (_returning ? Vector2.Zero : WalkOffset));

        Vector2 remaining = destination - pawn.GlobalPosition;
        Vector2 direction = remaining.Normalized();
        float step = pawn.MoveSpeed * (float)delta;

        bool arrived = remaining.Length() <= step / 2;
        if (!arrived && !pawn.TestMove(pawn.GlobalTransform, direction * step))
        {
            return new PawnIntent(new(direction.X, direction.Y));
        }

        if (_stop is { } stop)
        {
            // Never perform a task away from its destination if the path is blocked.
            if (!arrived)
            {
                return ResumeWalk();
            }

            _pauseRemaining = Math.Max(0.1, stop.Seconds);
            return new PawnIntent(default, DesiredFacing: stop.Facing);
        }

        _returning = !_returning;
        _pauseRemaining = PauseSeconds;
        return new PawnIntent(default, DesiredFacing: FacingDirection.Down);
    }

    private PawnIntent ResumeWalk()
    {
        _stop = null;
        _ordinaryTime = 0;
        _returning = true;
        _pauseRemaining = 0;
        return new PawnIntent(default, DesiredFacing: FacingDirection.Down);
    }
}
