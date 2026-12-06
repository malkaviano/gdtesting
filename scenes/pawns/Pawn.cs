using System.Linq;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Equipment;
using GdTesting.Scenes.Weapons;
using GdTesting.Scenes.World;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Pawns;
using GdTesting.Simulation.Persistence;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Pawns;

/// <summary>
/// Combat body that applies movement, announces simulation effects, receives hits, and plays animations.
/// </summary>
[Tool]
public partial class Pawn : CharacterBody2D, IDamageable, IIdentifiable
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
    public SpriteFrames? UnarmedFrames { get; set; }

    [Export]
    public PackedScene? MeleeImpactScene { get; set; }

    /// <summary>
    /// Read-only Inspector display of this pawn's UUID; never stored in scene files.
    /// </summary>
    [Export]
    public string EntityId
    {
        get => Id.ToString();
        set { }
    }

    private AnimatedSprite2D _anim = null!;
    private IHurtbox? _hurtbox;
    private WeaponEffects? _weaponEffects;
    private EquipmentManager? _equipment;
    private FacingDirection _appliedFacing = PawnState.DefaultFacing;
    private double _flashTime;
    private readonly HoldLink _holdLink = new();

    public Guid Id { get; private set; } = ValueGenerator.NewUuid();
    public PawnState Simulation { get; private set; } = new();
    public EquipmentManager Equipment => Engine.IsEditorHint()
        ? (TryResolveEquipment() ?? throw new InvalidOperationException($"Pawn '{Name}' requires a child node of type {nameof(EquipmentManager)}."))
        : BindEquipment();
    public WeaponDefinition? InitialWeaponDefinition => TryResolveEquipment()?.TryResolveInitialWeapon();
    public WeaponDefinition? EquippedDefinition => TryResolveEquipment()?.EquippedDefinition;
    public WeaponId EquippedWeaponId => EquippedDefinition?.Id ?? WeaponId.None;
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

    public override void _ValidateProperty(Godot.Collections.Dictionary property)
    {
        if (property["name"].AsStringName() == PropertyName.EntityId)
        {
            var usage = (PropertyUsageFlags)property["usage"].AsInt64();
            property["usage"] = (long)((usage | PropertyUsageFlags.Editor | PropertyUsageFlags.ReadOnly) & ~PropertyUsageFlags.Storage);
        }
    }

    public override string[] _GetConfigurationWarnings()
    {
        var warnings = new List<string>();
        if (TryResolveHurtbox() is null)
        {
            warnings.Add($"Pawn requires a child node implementing {nameof(IHurtbox)}.");
        }

        int equipmentCount = CountChildrenOfType<EquipmentManager>();
        if (equipmentCount == 0)
        {
            warnings.Add($"Pawn requires a child node of type {nameof(EquipmentManager)}.");
        }
        else if (equipmentCount > 1)
        {
            warnings.Add($"Pawn cannot have more than one {nameof(EquipmentManager)} child.");
        }

        return [.. warnings];
    }

    public override void _Ready()
    {
        _anim = GetNodeOrNull<AnimatedSprite2D>(nameof(AnimatedSprite2D))!;
        if (Engine.IsEditorHint())
        {
            SetPhysicsProcess(false);
            return;
        }

        AddToGroup(GroupName);
        BindEquipment();

        Controller = GetChildren().OfType<PawnController>().FirstOrDefault();
        if (Faction == Faction.Player
            && SceneTransitionStore.Find(this)?.ConsumePendingPawnSnapshot() is { } pending)
        {
            ApplySnapshot(pending);
            Controller?.Attach(this);
            return;
        }

        Simulation = new PawnState(
            initialWeapon: null,
            PawnState.DefaultFacing,
            MoveSpeed,
            MaxHealth);
        ApplyHurtboxFacing(PawnState.DefaultFacing);

        if (!Equipment.EquipInitialWeapon())
        {
            RefreshWeaponAnimation(null);
        }

        Controller?.Attach(this);
    }

    private EquipmentManager? TryResolveEquipment()
    {
        if (_equipment is not null
            && IsInstanceValid(_equipment)
            && _equipment.GetParent() == this)
        {
            return _equipment;
        }

        EquipmentManager? match = null;
        int childCount = GetChildCount();
        for (int i = 0; i < childCount; i++)
        {
            if (GetChild(i) is EquipmentManager equipment)
            {
                if (match is not null)
                {
                    return null;
                }

                match = equipment;
            }
        }

        _equipment = match;
        return match;
    }

    private int CountChildrenOfType<T>() where T : class
    {
        int count = 0;
        int childCount = GetChildCount();
        for (int i = 0; i < childCount; i++)
        {
            if (GetChild(i) is T)
            {
                count++;
            }
        }

        return count;
    }

    private EquipmentManager BindEquipment()
    {
        EquipmentManager? previous = _equipment;
        EquipmentManager equipment = TryResolveEquipment()
            ?? throw new InvalidOperationException($"Pawn '{Name}' requires a child node of type {nameof(EquipmentManager)}.");

        if (previous is not null && !ReferenceEquals(previous, equipment) && IsInstanceValid(previous))
        {
            UnbindEquipment(previous);
        }

        equipment.CanChangeWeapon = () => Simulation.CanChangeWeapon;
        equipment.WeaponChanged -= OnEquipmentWeaponChanged;
        equipment.WeaponChanged += OnEquipmentWeaponChanged;
        return equipment;
    }

    private void UnbindEquipment(EquipmentManager? equipment)
    {
        if (equipment is null || !IsInstanceValid(equipment))
        {
            return;
        }

        equipment.CanChangeWeapon = null;
        equipment.WeaponChanged -= OnEquipmentWeaponChanged;
    }

    private void OnEquipmentWeaponChanged(WeaponDefinition? definition, Weapon weapon)
    {
        Simulation.EquipWeapon(weapon);
        RefreshWeaponAnimation(definition);
    }

    public override void _ExitTree()
    {
        _holdLink.Clear();
        UnbindEquipment(_equipment);
    }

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
    /// Equips <paramref name="weaponId"/> when idle (<see cref="CanChangeWeapon"/>), swapping simulation weapon state and SpriteFrames.
    /// </summary>
    public bool EquipWeapon(WeaponId weaponId) => Equipment.Equip(weaponId);

    /// <summary>
    /// Equips <paramref name="definition"/> when idle (<see cref="CanChangeWeapon"/>), swapping simulation weapon state and SpriteFrames.
    /// </summary>
    public bool EquipWeapon(WeaponDefinition definition) => Equipment.Equip(definition);

    public bool UnequipWeapon() => Equipment.Unequip();

    private void RefreshWeaponAnimation(WeaponDefinition? definition)
    {
        if (_anim is null)
        {
            return;
        }

        SpriteFrames? frames = definition is not null
            ? GD.Load<SpriteFrames>(definition.SpriteFramesPath)
                ?? throw new InvalidOperationException($"Missing SpriteFrames '{definition.SpriteFramesPath}' for weapon '{definition.Id}'.")
            : UnarmedFrames;
        if (frames is not null)
        {
            _anim.SpriteFrames = frames;
        }

        _anim.Play(Simulation.CurrentIdleAnimation);
    }

    /// <summary>
    /// Captures durable entity state from this pawn and delegates optional state capture to its <see cref="Controller"/>.
    /// </summary>
    public PawnSnapshot CaptureSnapshot() =>
        Simulation.ToSnapshot(
            Id,
            Equipment.CaptureSnapshot(),
            Controller?.CaptureState());

    /// <summary>
    /// Atomically inflates this pawn and its attached <see cref="Controller"/> from <paramref name="snapshot"/>.
    /// </summary>
    public void ApplySnapshot(PawnSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (!IsInsideTree())
        {
            throw new InvalidOperationException("Pawn must be inside the scene tree before applying a snapshot.");
        }

        if (snapshot.Id == Guid.Empty)
        {
            throw new ArgumentException("Pawn snapshot ID cannot be empty.", nameof(snapshot));
        }

        PawnSnapshotSerializer.Validate(snapshot);
        EquipmentManager equipment = BindEquipment();

        Weapon weapon = equipment.RestoreSnapshot(snapshot.Equipment);
        PawnState nextSimulation = PawnState.FromSnapshot(snapshot, weapon, MoveSpeed);

        Simulation = nextSimulation;
        Id = snapshot.Id;
        Controller?.RestoreState(snapshot.Controller);

        _holdLink.Clear();
        _flashTime = 0.0;
        _anim.SelfModulate = Colors.White;

        RefreshWeaponAnimation(equipment.EquippedDefinition);
        ApplyHurtboxFacing(Simulation.Facing);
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
