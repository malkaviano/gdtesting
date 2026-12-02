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
[Tool]
public partial class Pawn : CharacterBody2D, IDamageable
{
    public const string GroupName = "pawns";
    private const double HitFlashDuration = 0.16;
    private const double StrikeFlashDuration = 0.25;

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

    [ExportGroup("Debug Gizmos")]
    [Export]
    public bool ShowCombatGizmos { get; set; } = true;

    [Export]
    public bool ShowAllDirectionsInEditor { get; set; } = true;

    [Export]
    public bool ShowGizmosInGame { get; set; }

    private AnimatedSprite2D _anim = null!;
    private Vector2 _localBodyCenter;
    private double _flashTime;
    private double _activeStrikeFlashTime;
    private Vector2 _lastStrikeWorldCenter;
    private float _lastStrikeRadius;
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
        _anim = GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D")!;
        _localBodyCenter = ResolveLocalBodyCenter();
        if (Engine.IsEditorHint())
        {
            SetPhysicsProcess(false);
            SetProcess(true);
            QueueRedraw();
            return;
        }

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

    public override void _Process(double delta)
    {
        if (Engine.IsEditorHint())
        {
            _localBodyCenter = ResolveLocalBodyCenter();
            QueueRedraw();
            return;
        }

        if (_activeStrikeFlashTime > 0.0)
        {
            _activeStrikeFlashTime = Math.Max(0.0, _activeStrikeFlashTime - delta);
            QueueRedraw();
        }
        else if (ShouldDrawCombatGizmos())
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        if (!ShouldDrawCombatGizmos())
        {
            return;
        }

        WeaponProfile? profile = Engine.IsEditorHint() ? InitialWeapon : EquippedProfile ?? InitialWeapon;
        if (Engine.IsEditorHint())
        {
            Color centerColor = new(0.8f, 0.8f, 0.8f, 0.7f);
            DrawLine(_localBodyCenter + Vector2.Left * 2.0f, _localBodyCenter + Vector2.Right * 2.0f, centerColor, 1.0f);
            DrawLine(_localBodyCenter + Vector2.Up * 2.0f, _localBodyCenter + Vector2.Down * 2.0f, centerColor, 1.0f);

            if (ShowAllDirectionsInEditor)
            {
                foreach (FacingDirection dir in Enum.GetValues<FacingDirection>())
                {
                    if (dir != InitialFacing)
                    {
                        DrawDirectionGizmos(dir, profile, emphasis: 0.50f, drawBodyCenterMoves: false);
                    }
                }
            }

            DrawDirectionGizmos(InitialFacing, profile, emphasis: 1.0f, drawBodyCenterMoves: true);
            return;
        }

        DrawDirectionGizmos(Facing, profile, emphasis: 1.0f, drawBodyCenterMoves: true);

        if (_activeStrikeFlashTime > 0.0)
        {
            float alpha = (float)(_activeStrikeFlashTime / StrikeFlashDuration);
            Vector2 localStrikeCenter = ToLocal(_lastStrikeWorldCenter);
            DrawCircle(localStrikeCenter, _lastStrikeRadius, new Color(1.0f, 0.92f, 0.25f, 0.28f * alpha));
            DrawArc(localStrikeCenter, _lastStrikeRadius, 0.0f, Mathf.Tau, 32, new Color(1.0f, 0.95f, 0.35f, 0.95f * alpha), 1.5f);
        }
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
            bool hitAny = ResolveMeleeStrike(melee);
            if (!hitAny && melee.HoldDurationSeconds > 0.0 && Simulation.IsAttacking)
            {
                Simulation.AbortActiveAttack(applyCooldown: true);
                _anim.Play(Simulation.CurrentIdleAnimation);
                return;
            }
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

    internal bool CanReachWithPrimaryAttack(Pawn target, FacingDirection facing, double delta)
    {
        var move = Simulation.PreviewPrimaryAttack();
        if (move?.Effect is not MeleeStrikeEffect melee)
        {
            return true;
        }

        Vector2 center = MeleeStrikeCenter(melee, facing);
        double impactTick = Math.Max(1, Math.Ceiling(melee.TriggerTimeSeconds / delta));
        float advance = move.Motion.SampleDisplacement(impactTick * delta);
        if (advance != 0.0f && !IsHeld)
        {
            var direction = facing.ToUnitVector();
            var motion = new Vector2(direction.X, direction.Y) * advance;
            center += MoveAndCollide(motion, testOnly: true)?.GetTravel() ?? motion;
        }

        return QueryMeleeHits(center, melee.Radius).Any(hit => hit["collider"].AsGodotObject() == target);
    }

    private Vector2 MeleeStrikeCenter(MeleeStrikeEffect melee, FacingDirection facing)
    {
        var direction = facing.ToUnitVector();
        Vector2 origin = melee.Origin == MeleeOrigin.FrontSurface
            ? SurfaceTrace.FindFrontSurface(GetWorld2D().DirectSpaceState, this, BodyCenter, facing)
            : BodyCenter;
        return origin + new Vector2(direction.X, direction.Y) * melee.ForwardOffset;
    }

    private Godot.Collections.Array<Godot.Collections.Dictionary> QueryMeleeHits(Vector2 center, float radius)
    {
        using var disk = new CircleShape2D { Radius = radius };
        using var query = new PhysicsShapeQueryParameters2D
        {
            Shape = disk,
            Transform = new Transform2D(0.0f, center),
            CollisionMask = PhysicsLayers.HostileMaskFor(Faction),
            Exclude = [GetRid()],
        };

        return GetWorld2D().DirectSpaceState.IntersectShape(query);
    }

    private bool ResolveMeleeStrike(MeleeStrikeEffect melee)
    {
        Vector2 center = MeleeStrikeCenter(melee, Facing);
        if (ShowGizmosInGame || (GetTree()?.DebugCollisionsHint ?? false))
        {
            _lastStrikeWorldCenter = center;
            _lastStrikeRadius = melee.Radius;
            _activeStrikeFlashTime = StrikeFlashDuration;
            QueueRedraw();
        }

        bool hitAny = false;
        var direction = Facing.ToUnitVector();
        Vector2 knockback = new Vector2(direction.X, direction.Y) * melee.Knockback;
        foreach (var hit in QueryMeleeHits(center, melee.Radius))
        {
            if (hit["collider"].AsGodotObject() is IDamageable target)
            {
                target.ReceiveHit(new HitInfo(melee.Damage, knockback, this, melee.HoldDurationSeconds));
                hitAny = true;
            }
        }

        return hitAny;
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

    private bool ShouldDrawCombatGizmos() => Engine.IsEditorHint()
        ? ShowCombatGizmos
        : ShowGizmosInGame || (GetTree()?.DebugCollisionsHint ?? false);

    private void DrawDirectionGizmos(FacingDirection facing, WeaponProfile? profile, float emphasis, bool drawBodyCenterMoves)
    {
        Vector2 frontSurface = SurfaceTrace.EstimateLocalFrontSurface(this, _localBodyCenter, facing);
        System.Numerics.Vector2 facingUnit = facing.ToUnitVector();
        Vector2 facingVec = new(facingUnit.X, facingUnit.Y);

        if (profile is null)
        {
            return;
        }

        float engagementRange = Engine.IsEditorHint() ? profile.EngagementRange : EquippedWeapon.EngagementRange;
        DrawEngagementGizmo(frontSurface, facingVec, engagementRange, emphasis);

        DrawMoveSetGizmos(
            profile.PrimaryMoves,
            frontSurface,
            facingVec,
            new Color(1.0f, 0.35f, 0.2f, 0.9f * emphasis),
            new Color(1.0f, 0.35f, 0.2f, 0.16f * emphasis),
            emphasis,
            drawBodyCenterMoves);
        DrawMoveSetGizmos(
            profile.SecondaryMoves,
            frontSurface,
            facingVec,
            new Color(0.25f, 0.85f, 1.0f, 0.85f * emphasis),
            new Color(0.25f, 0.85f, 1.0f, 0.12f * emphasis),
            emphasis,
            drawBodyCenterMoves);

        if (profile.ProjectileEmitter is not null)
        {
            Vector2 muzzle = profile.GetMuzzleOffset(facing);
            Color muzzleColor = new(0.35f, 0.95f, 0.45f, 0.95f * emphasis);
            DrawCircle(muzzle, 2.0f, muzzleColor);
            DrawLine(muzzle + Vector2.Left * 4.0f, muzzle + Vector2.Right * 4.0f, muzzleColor, 1.0f);
            DrawLine(muzzle + Vector2.Up * 4.0f, muzzle + Vector2.Down * 4.0f, muzzleColor, 1.0f);
        }
    }

    private void DrawEngagementGizmo(Vector2 frontSurface, Vector2 facingVec, float range, float emphasis)
    {
        if (range <= 0.0f)
        {
            return;
        }

        Color engagementColor = new(1.0f, 0.85f, 0.2f, 0.85f * emphasis);
        Vector2 tip = frontSurface + facingVec * range;
        Vector2 perp = new(-facingVec.Y, facingVec.X);
        DrawLine(frontSurface, tip, engagementColor, 1.0f);
        DrawLine(tip - perp * 3.0f, tip + perp * 3.0f, engagementColor, 1.0f);
    }

    private void DrawMoveSetGizmos(
        AttackMoveProfile[] moves,
        Vector2 frontSurface,
        Vector2 facingVec,
        Color outlineColor,
        Color fillColor,
        float emphasis,
        bool drawBodyCenterMoves)
    {
        bool drewOriginMarker = false;
        foreach (AttackMoveProfile move in moves)
        {
            if (move is null)
            {
                continue;
            }

            AttackMotion simMotion = move.Motion?.ToAttackMotion() ?? AttackMotion.None;
            bool hasMotion = simMotion.DriveSeconds > 0.0 && simMotion.Distance != 0.0f;

            if (move.Effect is not MeleeStrikeProfile melee)
            {
                if (hasMotion)
                {
                    Vector2 motionEnd = _localBodyCenter + facingVec * simMotion.Distance;
                    DrawLine(_localBodyCenter, motionEnd, new Color(0.95f, 0.45f, 0.95f, 0.85f * emphasis), 1.0f);
                    DrawCircle(motionEnd, 1.5f, new Color(0.95f, 0.45f, 0.95f, 0.9f * emphasis));
                }

                continue;
            }

            if (melee.Origin == MeleeOrigin.BodyCenter && !drawBodyCenterMoves)
            {
                continue;
            }

            Vector2 baseOrigin = melee.Origin == MeleeOrigin.FrontSurface ? frontSurface : _localBodyCenter;
            if (melee.Origin == MeleeOrigin.FrontSurface && !drewOriginMarker)
            {
                DrawCircle(frontSurface, 2.0f, new Color(1.0f, 1.0f, 1.0f, 0.95f * emphasis));
                drewOriginMarker = true;
            }

            float impactShift = simMotion.SampleDisplacement(melee.TriggerTimeSeconds);
            Vector2 impactOrigin = baseOrigin + facingVec * impactShift;
            if (hasMotion)
            {
                DrawLine(baseOrigin, impactOrigin, new Color(0.95f, 0.45f, 0.95f, 0.85f * emphasis), 1.0f);
                DrawCircle(impactOrigin, 1.5f, new Color(0.95f, 0.45f, 0.95f, 0.95f * emphasis));
                if (Mathf.Abs(simMotion.Distance - impactShift) > 0.25f)
                {
                    Vector2 fullEnd = baseOrigin + facingVec * simMotion.Distance;
                    DrawLine(impactOrigin, fullEnd, new Color(0.95f, 0.45f, 0.95f, 0.40f * emphasis), 1.0f);
                }
            }

            Vector2 hitCenter = impactOrigin + facingVec * melee.ForwardOffset;
            DrawCircle(hitCenter, melee.Radius, fillColor);
            DrawArc(hitCenter, melee.Radius, 0.0f, Mathf.Tau, 32, outlineColor, 1.0f);
        }
    }
}
