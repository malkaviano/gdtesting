using System.Linq;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Projectiles;
using GdTesting.Scenes.Weapons;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Pawns;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Pawns;

/// <summary>
/// Generic combat pawn body handling locomotion, facing, weapon execution, health, knockback, and animation.
/// </summary>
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
    public FacingDirection InitialFacing { get; set; } = FacingDirection.Down;

    [Export]
    public float MeleeOriginHeight { get; set; } = 13.0f;

    [Export]
    public WeaponProfile? InitialWeapon { get; set; }

    private AnimatedSprite2D _anim = null!;
    private Vector2 _localBodyCenter;
    private double _flashTime;
    private Pawn? _heldBy;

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
    public PawnController? Controller { get; private set; }
    public Vector2 BodyCenter => ToGlobal(_localBodyCenter);

    public override void _Ready()
    {
        _anim = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        _localBodyCenter = ResolveLocalBodyCenter();
        AddToGroup(GroupName);

        uint factionLayer = PhysicsLayers.ForFaction(Faction);
        if (factionLayer != 0)
        {
            CollisionLayer = factionLayer;
        }

        Simulation = new PawnState(
            InitialWeapon?.CreateWeapon() ?? new UnarmedWeapon(),
            InitialFacing,
            MoveSpeed,
            MaxHealth);

        if (InitialWeapon is not null)
        {
            EquipWeapon(InitialWeapon);
        }
        else
        {
            _anim.Play(Simulation.CurrentIdleAnimation);
        }

        Controller = GetChildren().OfType<PawnController>().FirstOrDefault();
        Controller?.Attach(this);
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

        if (Simulation.IsHeld && _heldBy is not null && (!IsInstanceValid(_heldBy) || !_heldBy.IsAlive))
        {
            Simulation.ClearHold();
            _heldBy = null;
        }
        else if (!Simulation.IsHeld)
        {
            _heldBy = null;
        }

        PawnIntent intent = Controller?.ReadIntent(this, delta) ?? default;
        PawnStep step = Simulation.Step(intent, delta);

        Velocity = new Vector2(step.Velocity.X, step.Velocity.Y);
        MoveAndSlide();

        if (step.TriggeredEffect is MeleeStrikeEffect melee)
        {
            ResolveMeleeStrike(melee);
        }
        else if (step.TriggeredEffect is ProjectileShotEffect shot)
        {
            SpawnProjectile(shot, step.AimDirection);
        }

        if (step.AttackStarted || _anim.Animation != step.AnimationName)
        {
            _anim.Play(step.AnimationName);
        }
    }

    /// <summary>
    /// Equips <paramref name="profile"/>, swapping simulation weapon state and SpriteFrames.
    /// </summary>
    public void EquipWeapon(WeaponProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        EquippedProfile = profile;
        Simulation.EquipWeapon(profile.CreateWeapon());

        if (profile.Frames is not null)
        {
            _anim.SpriteFrames = profile.Frames;
        }

        _anim.Play(Simulation.CurrentIdleAnimation);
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
        }

        if (hit.HoldDurationSeconds > 0.0 && Simulation.IsAlive)
        {
            Simulation.ApplyHold(hit.HoldDurationSeconds);
            _heldBy = hit.Source as Pawn;
        }

        if (hit.Knockback != Vector2.Zero && !Simulation.IsHeld)
        {
            MoveAndCollide(hit.Knockback);
        }

        if (!Simulation.IsAlive)
        {
            QueueFree();
        }
    }

    private void ResolveMeleeStrike(MeleeStrikeEffect melee)
    {
        uint targetMask = PhysicsLayers.HostileMaskFor(Faction);
        if (targetMask == 0)
        {
            return;
        }

        System.Numerics.Vector2 dir = Facing.ToUnitVector();
        Vector2 facingVec = new(dir.X, dir.Y);
        PhysicsDirectSpaceState2D space = GetWorld2D().DirectSpaceState;
        Vector2 origin = melee.Origin == MeleeOrigin.FrontSurface
            ? SurfaceTrace.FindFrontSurface(space, this, BodyCenter, Facing)
            : BodyCenter;
        Vector2 center = origin + facingVec * melee.ForwardOffset;

        using var disk = new CircleShape2D { Radius = melee.Radius };
        using var query = new PhysicsShapeQueryParameters2D
        {
            Shape = disk,
            Transform = new Transform2D(0.0f, center),
            CollisionMask = targetMask,
            Exclude = [GetRid()],
        };

        Vector2 knockback = facingVec * melee.Knockback;
        foreach (var hit in space.IntersectShape(query))
        {
            if (hit["collider"].AsGodotObject() is IDamageable target)
            {
                target.ReceiveHit(new HitInfo(melee.Damage, knockback, this, melee.HoldDurationSeconds));
            }
        }
    }

    private Vector2 ResolveLocalBodyCenter()
    {
        if (GetNodeOrNull<CollisionShape2D>("CollisionShape2D") is { } shape)
        {
            return shape.Position;
        }

        if (GetNodeOrNull<CollisionPolygon2D>("CollisionPolygon2D") is { Polygon.Length: > 0 } polygon)
        {
            Vector2 first = polygon.Transform * polygon.Polygon[0];
            Vector2 min = first;
            Vector2 max = first;
            for (int i = 1; i < polygon.Polygon.Length; i++)
            {
                Vector2 vertex = polygon.Transform * polygon.Polygon[i];
                min = new Vector2(Mathf.Min(min.X, vertex.X), Mathf.Min(min.Y, vertex.Y));
                max = new Vector2(Mathf.Max(max.X, vertex.X), Mathf.Max(max.Y, vertex.Y));
            }

            return (min + max) * 0.5f;
        }

        return Vector2.Up * MeleeOriginHeight;
    }

    private void SpawnProjectile(ProjectileShotEffect shot, System.Numerics.Vector2? aimDirection)
    {
        PackedScene? scene = EquippedProfile?.ProjectileScene;
        if (scene is null)
        {
            return;
        }

        var projectile = scene.Instantiate<Projectile>();
        uint targetMask = PhysicsLayers.HostileMaskFor(Faction);
        Vector2 cardinalMuzzle = ToGlobal(EquippedProfile!.GetMuzzleOffset(Facing));

        if (aimDirection is { } aim && aim != System.Numerics.Vector2.Zero)
        {
            float muzzleRadius = (cardinalMuzzle - BodyCenter).Length();
            projectile.Launch(aim, Facing, shot.Projectile, targetMask, this);
            AddSibling(projectile);
            projectile.GlobalPosition = BodyCenter + new Vector2(aim.X, aim.Y) * muzzleRadius;
            return;
        }

        projectile.Launch(Facing, shot.Projectile, targetMask, this);
        AddSibling(projectile);
        projectile.GlobalPosition = cardinalMuzzle;
    }
}
