using System.Numerics;

namespace GdTesting.Simulation;

public enum AttackInput
{
    Primary,
    Secondary,
}

/// <summary>
/// Deterministic result of a single movement step.
/// </summary>
public readonly record struct MovementStep(
    Vector2 Velocity,
    FacingDirection Facing,
    string AnimationName);

/// <summary>
/// Pure simulation state machine for player movement, facing, weapon stances, and attacks.
/// </summary>
public sealed class PlayerControllerState
{
    public const float DefaultMoveSpeed = 90.0f;

    public float MoveSpeed { get; }
    public FacingDirection Facing { get; private set; }
    public WeaponStance Stance { get; private set; }
    private enum Attack { Primary, Whirlwind, Thrust }

    private Attack? _activeAttack;
    private double _thrustElapsed;
    public bool IsAttacking => _activeAttack is not null;
    public bool HasWeapon => Stance.HasWeapon();
    public string CurrentIdleAnimation => $"idle_{Facing.ToAnimationSuffix()}";
    public string CurrentAttackAnimation => _activeAttack switch
    {
        Attack.Thrust => $"thrust_{Facing.ToAnimationSuffix()}",
        Attack.Whirlwind => $"whirlwind_{Facing.ToAnimationSuffix()}",
        _ => $"attack_{Facing.ToAnimationSuffix()}",
    };

    /// <summary>
    /// Initializes a new player simulation state.
    /// </summary>
    public PlayerControllerState(
        WeaponStance initialStance = WeaponStance.Greatsword2H,
        FacingDirection initialFacing = FacingDirection.Down,
        float moveSpeed = DefaultMoveSpeed)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(moveSpeed);

        Stance = initialStance;
        Facing = initialFacing;
        MoveSpeed = moveSpeed;
    }

    /// <summary>
    /// Switches the active weapon stance and cancels any ongoing attack.
    /// </summary>
    public void SwitchStance(WeaponStance nextStance)
    {
        Stance = nextStance;
        _activeAttack = null;
    }

    /// <summary>
    /// Starts an attack when armed and not already attacking.
    /// </summary>
    public bool TryStartAttack(AttackInput input = AttackInput.Primary)
    {
        if (!HasWeapon || IsAttacking)
        {
            return false;
        }

        _thrustElapsed = 0;
        _activeAttack = input switch
        {
            AttackInput.Primary => Attack.Primary,
            AttackInput.Secondary when Stance == WeaponStance.Greatsword2H => Attack.Whirlwind,
            AttackInput.Secondary when Stance == WeaponStance.Longsword1H => Attack.Thrust,
            _ => null,
        };
        return IsAttacking;
    }

    /// <summary>
    /// Completes the current attack animation if one is active.
    /// </summary>
    public bool CompleteAttack()
    {
        if (!IsAttacking)
        {
            return false;
        }

        _activeAttack = null;
        return true;
    }

    /// <summary>
    /// Resolves velocity, facing direction, and target animation for a movement input vector.
    /// </summary>
    public MovementStep StepMovement(Vector2 rawInput, double deltaSeconds = 1.0 / 60.0)
    {
        if (IsAttacking)
        {
            Vector2 velocity = _activeAttack == Attack.Thrust ? StepThrust(deltaSeconds) : Vector2.Zero;
            return new MovementStep(velocity, Facing, CurrentAttackAnimation);
        }

        Vector2 direction = rawInput.LengthSquared() > 1.0f
            ? Vector2.Normalize(rawInput)
            : rawInput;

        if (direction != Vector2.Zero)
        {
            Facing = ResolveFacing(direction);
            return new MovementStep(
                direction * MoveSpeed,
                Facing,
                $"walk_{Facing.ToAnimationSuffix()}");
        }

        return new MovementStep(Vector2.Zero, Facing, CurrentIdleAnimation);
    }

    private Vector2 StepThrust(double deltaSeconds)
    {
        if (deltaSeconds <= 0)
        {
            return Vector2.Zero;
        }

        // At 20 fps the first pose chambers the blade, then the next 0.10 s drives the step.
        const double windup = 0.05;
        const double drive = 0.10;
        const double distance = 8.0;
        double previous = Math.Clamp(_thrustElapsed - windup, 0, drive);
        _thrustElapsed += deltaSeconds;
        double current = Math.Clamp(_thrustElapsed - windup, 0, drive);
        float speed = (float)((current - previous) * distance / drive / deltaSeconds);
        return Facing switch
        {
            FacingDirection.Left => -Vector2.UnitX * speed,
            FacingDirection.Right => Vector2.UnitX * speed,
            FacingDirection.Up => -Vector2.UnitY * speed,
            FacingDirection.Down => Vector2.UnitY * speed,
            _ => throw new ArgumentOutOfRangeException(nameof(Facing)),
        };
    }

    private static FacingDirection ResolveFacing(Vector2 direction)
    {
        if (MathF.Abs(direction.X) > MathF.Abs(direction.Y))
        {
            return direction.X > 0.0f ? FacingDirection.Right : FacingDirection.Left;
        }

        return direction.Y > 0.0f ? FacingDirection.Down : FacingDirection.Up;
    }
}
