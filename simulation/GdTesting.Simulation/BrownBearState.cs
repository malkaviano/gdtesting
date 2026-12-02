using System.Numerics;

namespace GdTesting.Simulation;

public readonly record struct BearStep(Vector2 Velocity, int Pose, bool PawConnected);

public sealed class BrownBearState
{
    private const float Reach = 34f;
    private double _walkTime;
    private double _swipeTime;
    private bool _swiping;
    public FacingDirection Facing { get; private set; } = FacingDirection.Left;
    public int Health { get; private set; } = 3;

    public void TakeHit() => Health = Math.Max(0, Health - 1);

    public BearStep Step(Vector2 toPlayer, double delta)
    {
        if (Health == 0)
        {
            return default;
        }

        if (!_swiping)
        {
            if (toPlayer != Vector2.Zero)
            {
                Facing = MathF.Abs(toPlayer.X) > MathF.Abs(toPlayer.Y)
                    ? (toPlayer.X > 0 ? FacingDirection.Right : FacingDirection.Left)
                    : (toPlayer.Y > 0 ? FacingDirection.Down : FacingDirection.Up);
            }
            if (toPlayer.LengthSquared() > Reach * Reach)
            {
                _walkTime += delta;
                return new BearStep(Vector2.Normalize(toPlayer) * 30f, (int)(_walkTime * 7) % 4, false);
            }

            _swiping = true;
            _swipeTime = 0;
        }

        const double contact = 0.40;
        double previous = _swipeTime;
        _swipeTime += delta;
        bool hit = previous < contact && _swipeTime >= contact
            && toPlayer.LengthSquared() <= Reach * Reach
            && Vector2.Dot(toPlayer, Facing.ToUnitVector()) >= 0;
        int pose = _swipeTime < contact ? 4 : _swipeTime < 0.57 ? 5 : 0;
        _swiping = _swipeTime < 1.1;
        return new BearStep(Vector2.Zero, pose, hit);
    }
}
