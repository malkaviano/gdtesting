using System.Numerics;

namespace GdTesting.Simulation;

public sealed class CrossbowBoltFlight(FacingDirection facing)
{
    public const float Speed = 180f;
    public const double Lifetime = 3.0;

    private readonly Vector2 _velocity = facing.ToUnitVector() * Speed;
    private double _age;

    public bool HasExpired => _age >= Lifetime;

    public Vector2 Advance(double deltaSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(deltaSeconds);
        double previousAge = _age;
        _age = Math.Min(_age + deltaSeconds, Lifetime);
        return _velocity * (float)(_age - previousAge);
    }
}
