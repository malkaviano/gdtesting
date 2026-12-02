using System.Numerics;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Simulation.Pawns;

/// <summary>
/// Controller-agnostic movement and attack intent fed into <see cref="PawnState"/> each tick.
/// </summary>
public readonly record struct PawnIntent(
    Vector2 MoveDirection,
    AttackInput? Attack = null,
    FacingDirection? DesiredFacing = null,
    Vector2? AimDirection = null);

/// <summary>
/// Deterministic result of stepping a <see cref="PawnState"/> forward by one simulation frame.
/// </summary>
public readonly record struct PawnStep(
    Vector2 Velocity,
    FacingDirection Facing,
    string AnimationName,
    AttackEffect? TriggeredEffect = null,
    bool AttackStarted = false,
    Vector2? AimDirection = null);

/// <summary>
/// Pure simulation state machine for any combat pawn (movement, facing, health, weapon, and attack clock).
/// </summary>
public sealed class PawnState
{
    public const float DefaultMoveSpeed = 90.0f;
    public const int DefaultMaxHealth = 5;

    private AttackMove? _activeAttack;
    private double _attackElapsed;
    private bool _effectTriggered;
    private Vector2? _activeAttackAim;

    public float MoveSpeed { get; }
    public FacingDirection Facing { get; private set; }
    public HealthState Health { get; }
    public bool IsAlive => Health.IsAlive;
    public Weapon EquippedWeapon { get; private set; }
    public bool IsAttacking => _activeAttack is not null;
    public bool CanAttack => EquippedWeapon.CanAttack;
    public string CurrentIdleAnimation => $"idle_{Facing.ToAnimationSuffix()}";
    public string CurrentAttackAnimation => _activeAttack?.GetAnimationName(Facing) ?? CurrentIdleAnimation;

    /// <summary>
    /// Initializes a new pawn state with optional starting weapon, facing, speed, and health.
    /// </summary>
    public PawnState(
        Weapon? initialWeapon = null,
        FacingDirection initialFacing = FacingDirection.Down,
        float moveSpeed = DefaultMoveSpeed,
        int maxHealth = DefaultMaxHealth)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(moveSpeed);

        EquippedWeapon = initialWeapon ?? new UnarmedWeapon();
        Facing = initialFacing;
        MoveSpeed = moveSpeed;
        Health = new HealthState(maxHealth);
    }

    /// <summary>
    /// Equips <paramref name="weapon"/> and cancels any ongoing attack.
    /// </summary>
    public void EquipWeapon(Weapon weapon)
    {
        ArgumentNullException.ThrowIfNull(weapon);
        EquippedWeapon = weapon;
        ClearActiveAttack();
    }

    /// <summary>
    /// Updates facing when alive and not locked into an attack.
    /// </summary>
    public void SetFacing(FacingDirection facing)
    {
        if (IsAlive && !IsAttacking)
        {
            Facing = facing;
        }
    }

    /// <summary>
    /// Applies damage to the pawn's health and cancels any active attack on death.
    /// </summary>
    public bool TakeDamage(int amount)
    {
        bool applied = Health.ApplyDamage(amount);
        if (!IsAlive)
        {
            ClearActiveAttack();
        }

        return applied;
    }

    /// <summary>
    /// Starts the attack bound to <paramref name="input"/> if alive, idle/moving, and supported by the weapon.
    /// </summary>
    public bool TryStartAttack(AttackInput input = AttackInput.Primary)
    {
        if (!IsAlive || IsAttacking)
        {
            return false;
        }

        AttackMove? move = EquippedWeapon.ResolveAttack(input);
        if (move is null)
        {
            return false;
        }

        _activeAttack = move;
        _attackElapsed = 0.0;
        _effectTriggered = false;
        _activeAttackAim = null;
        return true;
    }

    /// <summary>
    /// Advances locomotion, attack clock, and effect triggers for a single tick.
    /// </summary>
    public PawnStep Step(PawnIntent intent, double deltaSeconds = 1.0 / 60.0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(deltaSeconds);

        if (!IsAlive)
        {
            return new PawnStep(Vector2.Zero, Facing, CurrentIdleAnimation);
        }

        bool attackStarted = false;
        if (!IsAttacking)
        {
            if (intent.DesiredFacing is { } desiredFacing)
            {
                Facing = desiredFacing;
            }
            else if (intent.MoveDirection != Vector2.Zero)
            {
                Facing = FacingDirectionExtensions.FromVector(intent.MoveDirection);
            }

            if (intent.Attack is { } attackInput && TryStartAttack(attackInput))
            {
                attackStarted = true;
                _activeAttackAim = intent.AimDirection is { } aim && aim != Vector2.Zero
                    ? Vector2.Normalize(aim)
                    : null;
            }
        }

        if (_activeAttack is { } attack)
        {
            double previousElapsed = _attackElapsed;
            Vector2 velocity = attack.Motion.SampleVelocity(Facing, previousElapsed, deltaSeconds);
            _attackElapsed += deltaSeconds;

            AttackEffect? triggered = null;
            Vector2? triggeredAim = null;
            if (!_effectTriggered && attack.Effect is { } effect && _attackElapsed >= effect.TriggerTimeSeconds)
            {
                _effectTriggered = true;
                triggered = effect;
                triggeredAim = _activeAttackAim;
            }

            if (_attackElapsed >= attack.DurationSeconds)
            {
                FacingDirection finishedFacing = Facing;
                ClearActiveAttack();
                return new PawnStep(velocity, finishedFacing, CurrentIdleAnimation, triggered, attackStarted, triggeredAim);
            }

            return new PawnStep(velocity, Facing, attack.GetAnimationName(Facing), triggered, attackStarted, triggeredAim);
        }

        Vector2 direction = intent.MoveDirection.LengthSquared() > 1.0f
            ? Vector2.Normalize(intent.MoveDirection)
            : intent.MoveDirection;

        if (direction != Vector2.Zero)
        {
            if (intent.DesiredFacing is null)
            {
                Facing = FacingDirectionExtensions.FromVector(direction);
            }

            return new PawnStep(
                direction * MoveSpeed,
                Facing,
                $"walk_{Facing.ToAnimationSuffix()}");
        }

        return new PawnStep(Vector2.Zero, Facing, CurrentIdleAnimation);
    }

    private void ClearActiveAttack()
    {
        _activeAttack = null;
        _attackElapsed = 0.0;
        _effectTriggered = false;
        _activeAttackAim = null;
    }
}
