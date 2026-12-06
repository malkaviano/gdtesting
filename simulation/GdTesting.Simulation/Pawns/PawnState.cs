using System.Numerics;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Persistence;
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
/// Single triggered effect emitted during a <see cref="PawnStep"/> with clipped active sweep fractions.
/// </summary>
public readonly record struct TriggeredAttackEffect(
    AttackEffect Effect,
    float StartFraction = 1.0f,
    float EndFraction = 1.0f);

/// <summary>
/// Deterministic result of stepping a <see cref="PawnState"/> forward by one simulation frame.
/// </summary>
public readonly record struct PawnStep(
    Vector2 Velocity,
    FacingDirection Facing,
    string AnimationName,
    AttackEffect? TriggeredEffect = null,
    bool AttackStarted = false,
    Vector2? AimDirection = null,
    int AttackId = 0,
    float EffectStartFraction = 1.0f,
    float EffectEndFraction = 1.0f,
    IReadOnlyList<TriggeredAttackEffect>? TriggeredEffects = null)
{
    public IReadOnlyList<TriggeredAttackEffect> AllTriggeredEffects =>
        TriggeredEffects ?? (TriggeredEffect is { } single
            ? [new TriggeredAttackEffect(single, EffectStartFraction, EffectEndFraction)]
            : []);
}

/// <summary>
/// Pure simulation state machine for any combat pawn (movement, facing, health, hold status, weapon, and attack clock).
/// </summary>
public sealed class PawnState
{
    public const float DefaultMoveSpeed = 90.0f;
    public const int DefaultMaxHealth = 5;
    public const FacingDirection DefaultFacing = FacingDirection.Right;

    private readonly Func<int, int> _randomIndex;
    private int _attackSequence;
    private int _activeAttackId;
    private AttackMove? _nextPrimaryAttack;
    private AttackMove? _activeAttack;
    private double _attackElapsed;
    private readonly HashSet<int> _triggeredEffectIndices = [];
    private bool _activeAttackHitAny;
    private Vector2? _activeAttackAim;
    private double _attackCooldownRemaining;
    private double _holdRemaining;

    public float MoveSpeed { get; }
    public FacingDirection Facing { get; private set; }
    public HealthState Health { get; }
    public bool IsAlive => Health.IsAlive;
    public Weapon EquippedWeapon { get; private set; }
    public bool IsAttacking => _activeAttack is not null;
    public bool IsOnCooldown => _attackCooldownRemaining > 0.0;
    public double AttackCooldownRemainingSeconds => _attackCooldownRemaining;
    public bool IsHeld => _holdRemaining > 0.0;
    public double HoldRemainingSeconds => _holdRemaining;
    public bool CanAttack => EquippedWeapon.CanAttack;
    public bool CanChangeWeapon => IsAlive && !IsAttacking && !IsOnCooldown;
    public string CurrentIdleAnimation => AnimationNames.ForDirection(AnimationNames.Idle, Facing);
    public string CurrentAttackAnimation => _activeAttack?.GetAnimationName(Facing) ?? CurrentIdleAnimation;

    /// <summary>
    /// Initializes a new pawn state with optional starting weapon, facing, speed, health, and RNG selector.
    /// </summary>
    public PawnState(
        Weapon? initialWeapon = null,
        FacingDirection initialFacing = DefaultFacing,
        float moveSpeed = DefaultMoveSpeed,
        int maxHealth = DefaultMaxHealth,
        Func<int, int>? randomIndex = null)
        : this(
            initialWeapon ?? new UnarmedWeapon(),
            initialFacing,
            moveSpeed,
            new HealthState(maxHealth),
            attackCooldownRemaining: 0.0,
            randomIndex ?? DefaultRandomIndex)
    {
    }

    private PawnState(
        Weapon equippedWeapon,
        FacingDirection facing,
        float moveSpeed,
        HealthState health,
        double attackCooldownRemaining,
        Func<int, int> randomIndex)
    {
        ArgumentNullException.ThrowIfNull(equippedWeapon);
        ArgumentNullException.ThrowIfNull(health);
        ArgumentNullException.ThrowIfNull(randomIndex);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(moveSpeed);
        if (!Enum.IsDefined(facing))
        {
            throw new ArgumentOutOfRangeException(nameof(facing), facing, "Invalid facing direction.");
        }

        if (!double.IsFinite(attackCooldownRemaining) || attackCooldownRemaining < 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(attackCooldownRemaining), attackCooldownRemaining, "Cooldown must be finite and non-negative.");
        }

        EquippedWeapon = equippedWeapon;
        Facing = facing;
        MoveSpeed = moveSpeed;
        Health = health;
        _attackCooldownRemaining = health.IsAlive ? attackCooldownRemaining : 0.0;
        _randomIndex = randomIndex;
    }

    private static int DefaultRandomIndex(int count) => ValueGenerator.NextInt(0, count);

    /// <summary>
    /// Captures durable combat state, folding any active attack recovery into the preserved cooldown without mutating state.
    /// </summary>
    public PawnSnapshot ToSnapshot(Guid id, string equippedWeaponPath = "", ControllerSnapshot? controller = null)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Pawn ID cannot be empty.", nameof(id));
        }

        ArgumentNullException.ThrowIfNull(equippedWeaponPath);
        double cooldown = IsAttacking
            ? Math.Max(_attackCooldownRemaining, EquippedWeapon.CooldownSeconds)
            : _attackCooldownRemaining;
        return new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            id,
            Health.ToSnapshot(),
            Facing,
            cooldown,
            equippedWeaponPath,
            controller);
    }

    /// <summary>
    /// Reconstructs a fresh idle <see cref="PawnState"/> atomically from <paramref name="snapshot"/> and <paramref name="equippedWeapon"/>.
    /// </summary>
    public static PawnState FromSnapshot(
        PawnSnapshot snapshot,
        Weapon? equippedWeapon = null,
        float moveSpeed = DefaultMoveSpeed,
        Func<int, int>? randomIndex = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        HealthState health = HealthState.FromSnapshot(snapshot.Health);
        return new PawnState(
            equippedWeapon ?? new UnarmedWeapon(),
            snapshot.Facing,
            moveSpeed,
            health,
            snapshot.AttackCooldownRemainingSeconds,
            randomIndex ?? DefaultRandomIndex);
    }

    /// <summary>
    /// Equips <paramref name="weapon"/> when alive and idle (neither attacking nor on cooldown), without resetting cooldown.
    /// </summary>
    public bool EquipWeapon(Weapon weapon)
    {
        ArgumentNullException.ThrowIfNull(weapon);
        if (!CanChangeWeapon)
        {
            return false;
        }

        EquippedWeapon = weapon;
        _nextPrimaryAttack = null;
        return true;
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
    /// Roots the pawn in place for at least <paramref name="durationSeconds"/> while alive.
    /// </summary>
    public void ApplyHold(double durationSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(durationSeconds);
        if (!IsAlive || durationSeconds == 0.0)
        {
            return;
        }

        _holdRemaining = Math.Max(_holdRemaining, durationSeconds);
    }

    /// <summary>
    /// Releases any active hold status immediately.
    /// </summary>
    public void ClearHold() => _holdRemaining = 0.0;

    /// <summary>
    /// Applies damage to the pawn's health and clears active attacks, cooldowns, and holds on death.
    /// </summary>
    public bool TakeDamage(int amount)
    {
        bool applied = Health.ApplyDamage(amount);
        if (!IsAlive)
        {
            ClearActiveAttack();
            _attackCooldownRemaining = 0.0;
            ClearHold();
        }

        return applied;
    }

    /// <summary>
    /// Selects the next primary move once so targeting and execution use the same attack.
    /// </summary>
    public AttackMove? PreviewPrimaryAttack() =>
        _nextPrimaryAttack ??= EquippedWeapon.ResolveAttack(AttackInput.Primary, _randomIndex);

    /// <summary>
    /// Starts the attack bound to <paramref name="input"/> if alive, off cooldown, and supported by the weapon.
    /// </summary>
    public bool TryStartAttack(AttackInput input = AttackInput.Primary)
    {
        if (!IsAlive || IsAttacking || IsOnCooldown)
        {
            return false;
        }

        AttackMove? move = input == AttackInput.Primary
            ? PreviewPrimaryAttack()
            : EquippedWeapon.ResolveAttack(input, _randomIndex);
        if (move is null)
        {
            return false;
        }

        _nextPrimaryAttack = null;
        _activeAttackId = ++_attackSequence;
        _activeAttack = move;
        _attackElapsed = 0.0;
        _triggeredEffectIndices.Clear();
        _activeAttackHitAny = false;
        _activeAttackAim = null;
        return true;
    }

    /// <summary>
    /// Advances locomotion, hold timer, attack clock, and effect triggers for a single tick.
    /// </summary>
    public PawnStep Step(PawnIntent intent, double deltaSeconds = 1.0 / 60.0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(deltaSeconds);

        if (!IsAlive)
        {
            return new PawnStep(Vector2.Zero, Facing, CurrentIdleAnimation);
        }

        bool heldThisStep = _holdRemaining > 0.0;
        if (heldThisStep)
        {
            _holdRemaining = Math.Max(0.0, _holdRemaining - deltaSeconds);
        }

        if (!IsAttacking && _attackCooldownRemaining > 0.0)
        {
            _attackCooldownRemaining = Math.Max(0.0, _attackCooldownRemaining - deltaSeconds);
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
            int attackId = _activeAttackId;
            double previousElapsed = _attackElapsed;
            Vector2 velocity = heldThisStep
                ? Vector2.Zero
                : attack.Motion.SampleVelocity(Facing, previousElapsed, deltaSeconds);
            _attackElapsed += deltaSeconds;

            List<TriggeredAttackEffect>? activeEffects = null;
            for (int i = 0; i < attack.Effects.Count; i++)
            {
                AttackEffect effect = attack.Effects[i];
                if (effect is IContinuousMeleeEffect continuous)
                {
                    bool isActive = deltaSeconds > 0.0
                        ? (_attackElapsed > continuous.TriggerTimeSeconds && previousElapsed < continuous.ActiveEndSeconds)
                        : (previousElapsed == 0.0 && continuous.TriggerTimeSeconds == 0.0);

                    if (isActive)
                    {
                        float startFraction = 1.0f;
                        float endFraction = 1.0f;
                        if (deltaSeconds > 0.0)
                        {
                            double stepStart = Math.Max(previousElapsed, continuous.TriggerTimeSeconds);
                            double stepEnd = Math.Min(_attackElapsed, continuous.ActiveEndSeconds);
                            startFraction = (float)Math.Clamp((stepStart - previousElapsed) / deltaSeconds, 0.0, 1.0);
                            endFraction = (float)Math.Clamp((stepEnd - previousElapsed) / deltaSeconds, 0.0, 1.0);
                        }

                        (activeEffects ??= []).Add(new TriggeredAttackEffect(effect, startFraction, endFraction));
                    }
                }
                else if (_attackElapsed >= effect.TriggerTimeSeconds && _triggeredEffectIndices.Add(i))
                {
                    (activeEffects ??= []).Add(new TriggeredAttackEffect(effect));
                }
            }

            AttackEffect? primaryTriggered = activeEffects is { Count: > 0 } ? activeEffects[0].Effect : null;
            float effectStartFraction = activeEffects is { Count: > 0 } ? activeEffects[0].StartFraction : 1.0f;
            float effectEndFraction = activeEffects is { Count: > 0 } ? activeEffects[0].EndFraction : 1.0f;
            Vector2? triggeredAim = primaryTriggered is not null ? _activeAttackAim : null;
            int emittedAttackId = primaryTriggered is not null ? attackId : 0;
            IReadOnlyList<TriggeredAttackEffect>? triggeredEffects = activeEffects;

            if (_attackElapsed >= attack.DurationSeconds)
            {
                FacingDirection finishedFacing = Facing;
                ClearActiveAttack();
                _attackCooldownRemaining = Math.Max(0.0, EquippedWeapon.CooldownSeconds);
                return new PawnStep(
                    velocity,
                    finishedFacing,
                    CurrentIdleAnimation,
                    primaryTriggered,
                    attackStarted,
                    triggeredAim,
                    emittedAttackId,
                    effectStartFraction,
                    effectEndFraction,
                    triggeredEffects);
            }

            return new PawnStep(
                velocity,
                Facing,
                attack.GetAnimationName(Facing),
                primaryTriggered,
                attackStarted,
                triggeredAim,
                emittedAttackId,
                effectStartFraction,
                effectEndFraction,
                triggeredEffects);
        }

        if (heldThisStep)
        {
            return new PawnStep(Vector2.Zero, Facing, CurrentIdleAnimation);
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
                AnimationNames.ForDirection(AnimationNames.Walk, Facing));
        }

        return new PawnStep(Vector2.Zero, Facing, CurrentIdleAnimation);
    }

    /// <summary>
    /// Returns true when an abort-on-miss grab ends the active attack and starts recovery.
    /// </summary>
    public bool ReportMeleeContact(bool hitAny)
    {
        if (hitAny)
        {
            _activeAttackHitAny = true;
            return false;
        }

        if (_activeAttack is null)
        {
            return false;
        }

        AttackEffect? abortingGrab = null;
        foreach (AttackEffect effect in _activeAttack.Effects)
        {
            if (effect is IGrabMeleeEffect { AbortOnMiss: true })
            {
                abortingGrab = effect;
                break;
            }
        }

        if (abortingGrab is null)
        {
            return false;
        }

        if (abortingGrab is IContinuousMeleeEffect continuous
            && (_activeAttackHitAny || _attackElapsed < continuous.ActiveEndSeconds))
        {
            return false;
        }

        AbortActiveAttack();
        return true;
    }

    /// <summary>
    /// Cancels any active attack immediately, optionally applying the weapon's recovery cooldown.
    /// </summary>
    public void AbortActiveAttack(bool applyCooldown = true)
    {
        if (!IsAttacking)
        {
            return;
        }

        ClearActiveAttack();
        if (applyCooldown)
        {
            _attackCooldownRemaining = Math.Max(_attackCooldownRemaining, EquippedWeapon.CooldownSeconds);
        }
    }

    private void ClearActiveAttack()
    {
        _activeAttackId = 0;
        _activeAttack = null;
        _attackElapsed = 0.0;
        _triggeredEffectIndices.Clear();
        _activeAttackHitAny = false;
        _activeAttackAim = null;
    }
}
