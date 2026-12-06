namespace GdTesting.Scenes.Combat;

/// <summary>
/// Combat target contract for receiving and releasing temporary movement holds coordinated by <see cref="World.GameMaster"/>.
/// </summary>
public interface IHoldable
{
    bool IsHeld { get; }
    void ApplyHold(double durationSeconds);
    void ClearHold();
}
