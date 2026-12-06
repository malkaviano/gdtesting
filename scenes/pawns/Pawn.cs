using System.Linq;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Weapons;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Pawns;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Pawns;

/// <summary>
/// Combat body that applies movement, announces simulation effects, receives hits, and plays animations.
/// </summary>
[Tool]
public partial class Pawn : CharacterBody2D, IDamageable
{
    public const string GroupName = "pawns";
    private const double HitFlashDuration = 0.16;

    [Export]
    public Faction Faction { get; set; } = Faction.Neutral;

    [Export]
    public float MoveSpeed { get; set; } = PawnState.DefaultMoveSpeed;

    [Export]
    public int MaxHealth { get; set; } = PawnState.DefaultMaxHealth;

    [Export]
    public WeaponProfile? InitialWeapon { get; set; }

    [Export]
    public PackedScene? MeleeImpactScene { get; set; }

    private AnimatedSprite2D _anim = null!;
    private IHurtbox? _hurtbox;
    private WeaponEffects? _weaponEffects;
    private FacingDirection _appliedFacing = PawnState.DefaultFacing;
    private double _flashTime;
    private readonly HoldLink _holdLink = new();

    public PawnState Simulation { get; private set; } = new();
    public WeaponProfile? EquippedProfile { get; private set; }
    public Weapon EquippedWeapon => Simulation.EquippedWeapon;
    public WeaponKind WeaponKind => Simulation.EquippedWeapon.Kind;
    public FacingDirection Facing => Simulation.Facing;
    public int Health => Simulation.Health.Current;
    public bool IsAlive => Simulation.IsAlive;
    public bool IsAttacking => Simulation.IsAttacking;
    public bool IsOnCooldown => Simulation.IsOnCooldown;
    public double AttackCooldownRemainingSeconds => Simulation.AttackCooldownRemainingSeconds;
    public bool IsHeld => Simulation.IsHeld;
    public bool CanAttack => Simulation.CanAttack;
    public bool CanChangeWeapon => Simulation.CanChangeWeapon;
    public PawnController? Controller { get; private set; }
    public IHurtbox Hurtbox => TryResolveHurtbox()
        ?? throw new InvalidOperationException($"Pawn '{Name}' requires a child node implementing {nameof(IHurtbox)}.");
    internal event Action<AttackEffectNotification>? EffectTriggered;
    internal Vector2 LocalBodyCenter => Hurtbox.LocalCenter;
    public Vector2 BodyCenter => Hurtbox.WorldCenter;

    public override string[] _GetConfigurationWarnings() =>
        TryResolveHurtbox() is null
            ? [$"Pawn requires a child node implementing {nameof(IHurtbox)}."]
            : [];

    public override void _Ready()
    {
        _anim = GetNodeOrNull<AnimatedSprite2D>(nameof(AnimatedSprite2D))!;
        if (Engine.IsEditorHint())
        {
            SetPhysicsProcess(false);
            return;
        }

        AddToGroup(GroupName);

        Simulation = new PawnState(
            initialWeapon: null,
            PawnState.DefaultFacing,
            MoveSpeed,
            MaxHealth);
        ApplyHurtboxFacing(PawnState.DefaultFacing);

        Controller = GetChildren().OfType<PawnController>().FirstOrDefault();
        Controller?.Attach(this);

        if (EquippedProfile is null)
        {
            if (InitialWeapon is not null)
            {
                EquipWeapon(InitialWeapon);
            }
            else
            {
                _anim.Play(Simulation.CurrentIdleAnimation);
            }
        }
    }

    public override void _ExitTree() => _holdLink.Clear();

    public override void _PhysicsProcess(double delta)
    {
        if (!Simulation.IsAlive)
        {
            return;
        }

        if (_flashTime > 0.0)
        {
            _flashTime -= delta;
            if (_flashTime <= 0.0)
            {
                _anim.SelfModulate = Colors.White;
            }
        }

        if (!Simulation.IsHeld)
        {
            _holdLink.Clear();
        }

        if (Simulation.Facing != _appliedFacing)
        {
            ApplyHurtboxFacing(Simulation.Facing);
        }

        PawnIntent intent = Controller?.ReadIntent(this, delta) ?? default;
        PawnStep step = Simulation.Step(intent, delta);
        if (step.Facing != _appliedFacing)
        {
            ApplyHurtboxFacing(step.Facing);
        }
        if (!Simulation.IsHeld)
        {
            _holdLink.Clear();
        }

        Vector2 previousPosition = GlobalPosition;
        Velocity = new Vector2(step.Velocity.X, step.Velocity.Y);
        MoveAndSlide();

        string animation = step.AnimationName;
        IReadOnlyList<TriggeredAttackEffect> triggeredEffects = step.AllTriggeredEffects;
        if (triggeredEffects.Count > 0)
        {
            Vector2 stepTravel = GlobalPosition - previousPosition;
            WeaponEffects? effects = TryResolveWeaponEffects();
            foreach (TriggeredAttackEffect triggered in triggeredEffects)
            {
                var notification = new AttackEffectNotification(
                    step.AttackId,
                    triggered.Effect,
                    step.Facing,
                    step.AimDirection,
                    stepTravel,
                    triggered.StartFraction,
                    triggered.EndFraction);

                if (effects?.ResolveEffect(this, notification) is bool hitAny
                    && Simulation.ReportMeleeContact(hitAny))
                {
                    animation = Simulation.CurrentIdleAnimation;
                }

                EffectTriggered?.Invoke(notification);
            }
        }

        if (step.AttackStarted || _anim.Animation != animation)
        {
            _anim.Play(animation);
        }
    }

    /// <summary>
    /// Equips <paramref name="profile"/> when idle (<see cref="CanChangeWeapon"/>), swapping simulation weapon state and SpriteFrames.
    /// </summary>
    public bool EquipWeapon(WeaponProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (!Simulation.CanChangeWeapon)
        {
            return false;
        }

        Weapon created = profile.CreateWeapon();
        if (!Simulation.EquipWeapon(created))
        {
            return false;
        }

        EquippedProfile = profile;
        if (profile.Frames is not null)
        {
            _anim.SpriteFrames = profile.Frames;
        }

        _anim.Play(Simulation.CurrentIdleAnimation);
        return true;
    }

    /// <summary>
    /// Attempts to start an attack on the equipped weapon and plays its animation immediately.
    /// </summary>
    public bool TryTriggerAttack(AttackInput input = AttackInput.Primary)
    {
        if (!Simulation.TryStartAttack(input))
        {
            return false;
        }

        _anim.Play(Simulation.CurrentAttackAnimation);
        return true;
    }

    /// <summary>
    /// Applies incoming combat damage, knockback, hit flash, and removal on death.
    /// </summary>
    public void ReceiveHit(HitInfo hit)
    {
        if (!Simulation.IsAlive)
        {
            return;
        }

        if (hit.Damage > 0 && Simulation.TakeDamage(hit.Damage))
        {
            _flashTime = HitFlashDuration;
            _anim.SelfModulate = new Color(1.0f, 0.5f, 0.5f);
            if (hit.MeleeImpactPosition is { } position && MeleeImpactScene is not null)
            {
                var splash = MeleeImpactScene.Instantiate<Node2D>();
                AddSibling(splash);
                splash.GlobalPosition = position;
            }
        }

        if (hit.HoldDurationSeconds > 0.0 && Simulation.IsAlive)
        {
            Simulation.ApplyHold(hit.HoldDurationSeconds);
            _holdLink.Bind(hit.Source, Simulation.ClearHold);
        }

        if (hit.Knockback != Vector2.Zero && !Simulation.IsHeld)
        {
            MoveAndCollide(hit.Knockback);
        }

        if (!Simulation.IsAlive)
        {
            _holdLink.Clear();
            QueueFree();
        }
    }

    private void ApplyHurtboxFacing(FacingDirection facing)
    {
        Hurtbox.SetFacing(facing);
        _appliedFacing = facing;
    }

    private IHurtbox? TryResolveHurtbox()
    {
        if (!Engine.IsEditorHint()
            && _hurtbox is Node cachedNode
            && IsInstanceValid(cachedNode)
            && cachedNode.GetParent() == this)
        {
            return _hurtbox;
        }

        IHurtbox? child = GetChildren().OfType<IHurtbox>().FirstOrDefault();
        if (!Engine.IsEditorHint())
        {
            _hurtbox = child;
        }

        return child;
    }

    private WeaponEffects? TryResolveWeaponEffects()
    {
        if (_weaponEffects is not null
            && IsInstanceValid(_weaponEffects)
            && _weaponEffects.GetParent() == this)
        {
            return _weaponEffects;
        }

        _weaponEffects = GetChildren().OfType<WeaponEffects>().FirstOrDefault();
        return _weaponEffects;
    }
}
