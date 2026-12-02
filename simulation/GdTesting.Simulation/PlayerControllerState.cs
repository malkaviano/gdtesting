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
    private enum Attack { Primary, Whirlwind, Thrust, BackstepShot }

    private Attack? _activeAttack;
    private double _attackElapsed;
    public bool IsAttacking => _activeAttack is not null;
    public int? BoltReleaseFrame => (Stance, _activeAttack) switch
    {
        (WeaponStance.Crossbow, Attack.Primary) => 1,
        (WeaponStance.Crossbow, Attack.BackstepShot) => 3,
        _ => null,
    };
    // Center offset along facing and radius of the single contact disk, in pixels.
    public (int Frame, float Offset, float Radius)? MeleeContact => (Stance, _activeAttack) switch
    {
        (WeaponStance.Longsword1H, Attack.Primary) => (1, 13, 15),
        (WeaponStance.Greatsword2H, Attack.Primary) => (2, 14, 20),
        (_, Attack.Thrust) => (2, 23, 8),
        (_, Attack.Whirlwind) => (4, 0, 29),
        _ => null,
    };
    public bool HasWeapon => Stance.HasWeapon();
    public string CurrentIdleAnimation => $"idle_{Facing.ToAnimationSuffix()}";
    public string CurrentAttackAnimation => _activeAttack switch
    {
        Attack.BackstepShot => $"backstep_shot_{Facing.ToAnimationSuffix()}",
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

        _attackElapsed = 0;
        _activeAttack = input switch
        {
            AttackInput.Primary => Attack.Primary,
            AttackInput.Secondary when Stance == WeaponStance.Greatsword2H => Attack.Whirlwind,
            AttackInput.Secondary when Stance == WeaponStance.Longsword1H => Attack.Thrust,
            AttackInput.Secondary when Stance == WeaponStance.Crossbow => Attack.BackstepShot,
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
            Vector2 velocity = _activeAttack switch
            {
                Attack.Thrust => StepAttackMotion(deltaSeconds, windup: 0.05, drive: 0.10, distance: 8),
                Attack.BackstepShot => StepAttackMotion(deltaSeconds, windup: 0.075, drive: 0.10, distance: -24),
                _ => Vector2.Zero,
            };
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

    private Vector2 StepAttackMotion(double deltaSeconds, double windup, double drive, double distance)
    {
        if (deltaSeconds <= 0)
        {
            return Vector2.Zero;
        }

        double previous = Math.Clamp(_attackElapsed - windup, 0, drive);
        _attackElapsed += deltaSeconds;
        double current = Math.Clamp(_attackElapsed - windup, 0, drive);
        float speed = (float)((current - previous) * distance / drive / deltaSeconds);
        return Facing.ToUnitVector() * speed;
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
