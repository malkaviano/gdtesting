using Godot;
using GdTesting.Scenes.Projectiles;
using GdTesting.Scenes.Enemies;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Player;

/// <summary>
/// Godot CharacterBody2D adapter for the player controller state and sprite presentation.
/// </summary>
public partial class Player : CharacterBody2D
{
    [Export]
    public float Speed { get; set; } = PlayerControllerState.DefaultMoveSpeed;

    [Export]
    public SpriteFrames? UnarmedFrames { get; set; }

    [Export]
    public SpriteFrames? Sword1HFrames { get; set; }

    [Export]
    public SpriteFrames? XbowFrames { get; set; }

    [Export]
    public SpriteFrames? Sword2HFrames { get; set; }

    [Export]
    public PackedScene BoltScene { get; set; } = null!;

    private (float Offset, float Radius)? _pendingMelee;
    private AnimatedSprite2D _anim = null!;

    public PlayerControllerState Simulation { get; private set; } = new();
    public WeaponStance CurrentStance => Simulation.Stance;
    public FacingDirection Facing => Simulation.Facing;
    public bool IsAttacking => Simulation.IsAttacking;
    public bool HasWeapon => Simulation.HasWeapon;

    public override void _Ready()
    {
        _anim = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        Simulation = new PlayerControllerState(
            WeaponStance.Greatsword2H,
            FacingDirection.Down,
            Speed);
        _anim.FrameChanged += OnAttackFrameChanged;
        _anim.AnimationFinished += OnAnimationFinished;
        ApplyStance(WeaponStance.Greatsword2H);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo)
        {
            switch (keyEvent.Keycode)
            {
                case Key.Key1:
                    ApplyStance(WeaponStance.Unarmed);
                    break;
                case Key.Key2:
                    ApplyStance(WeaponStance.Longsword1H);
                    break;
                case Key.Key3:
                    ApplyStance(WeaponStance.Crossbow);
                    break;
                case Key.Key4:
                    ApplyStance(WeaponStance.Greatsword2H);
                    break;
                case Key.Space:
                case Key.J:
                    TryTriggerAttack();
                    break;
            }
        }
        else if (@event is InputEventMouseButton { Pressed: true } mouseEvent)
        {
            switch (mouseEvent.ButtonIndex)
            {
                case MouseButton.Left:
                    TryTriggerAttack();
                    break;
                case MouseButton.Right:
                    TryTriggerAttack(AttackInput.Secondary);
                    break;
            }
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        Vector2 inputDir = ReadMovementInput();
        MovementStep step = Simulation.StepMovement(
            new System.Numerics.Vector2(inputDir.X, inputDir.Y), delta);

        Velocity = new Vector2(step.Velocity.X, step.Velocity.Y);
        MoveAndSlide();
        if (_pendingMelee is { } contact)
        {
            ResolveMeleeContact(contact.Offset, contact.Radius);
            _pendingMelee = null;
        }

        if (!Simulation.IsAttacking && _anim.Animation != step.AnimationName)
        {
            _anim.Play(step.AnimationName);
        }
    }

    /// <summary>
    /// Switches the player's active stance and updates the sprite frames and idle animation.
    /// </summary>
    public void ApplyStance(WeaponStance stance)
    {
        _pendingMelee = null;
        Simulation.SwitchStance(stance);

        SpriteFrames? frames = ResolveFrames(stance);
        if (frames is not null)
        {
            _anim.SpriteFrames = frames;
        }

        _anim.Play(Simulation.CurrentIdleAnimation);
    }

    /// <summary>
    /// Triggers an attack animation if the player currently carries a weapon and is idle/moving.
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

    private SpriteFrames? ResolveFrames(WeaponStance stance) => stance switch
    {
        WeaponStance.Unarmed => UnarmedFrames,
        WeaponStance.Longsword1H => Sword1HFrames,
        WeaponStance.Crossbow => XbowFrames,
        WeaponStance.Greatsword2H => Sword2HFrames,
        _ => null,
    };

    private static Vector2 ReadMovementInput()
    {
        Vector2 dir = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
        if (dir != Vector2.Zero)
        {
            return dir;
        }

        // Fallback to WASD without requiring custom InputMap entries.
        float x = (Input.IsKeyPressed(Key.D) ? 1.0f : 0.0f) - (Input.IsKeyPressed(Key.A) ? 1.0f : 0.0f);
        float y = (Input.IsKeyPressed(Key.S) ? 1.0f : 0.0f) - (Input.IsKeyPressed(Key.W) ? 1.0f : 0.0f);
        var wasd = new Vector2(x, y);
        return wasd == Vector2.Zero ? Vector2.Zero : wasd.Normalized();
    }

    private void OnAttackFrameChanged()
    {
        if (_anim.Animation != Simulation.CurrentAttackAnimation)
        {
            return;
        }
        if (Simulation.MeleeContact is { } contact && _anim.Frame == contact.Frame)
        {
            _pendingMelee = (contact.Offset, contact.Radius);
        }
        if (_anim.Frame != Simulation.BoltReleaseFrame)
        {
            return;
        }

        // Bolt centers relative to the foot pivot on the four fire poses.
        Vector2 muzzle = Facing switch
        {
            FacingDirection.Down => new Vector2(-4, -4),
            FacingDirection.Left => new Vector2(-15, -12),
            FacingDirection.Right => new Vector2(14, -12),
            FacingDirection.Up => new Vector2(4, -27),
            _ => throw new ArgumentOutOfRangeException(nameof(Facing)),
        };
        var bolt = BoltScene.Instantiate<CrossbowBolt>();
        bolt.Launch(Facing);
        AddSibling(bolt);
        bolt.GlobalPosition = ToGlobal(muzzle);
    }

    private void ResolveMeleeContact(float offset, float radius)
    {
        var direction = Facing.ToUnitVector();
        Vector2 center = GlobalPosition + new Vector2(direction.X, direction.Y) * offset + Vector2.Up * 13;
        using var disk = new CircleShape2D { Radius = radius };
        using var query = new PhysicsShapeQueryParameters2D
        {
            Shape = disk,
            Transform = new Transform2D(0, center),
            CollisionMask = BrownBear.CollisionLayerMask,
        };
        foreach (var hit in GetWorld2D().DirectSpaceState.IntersectShape(query))
        {
            if (hit["collider"].AsGodotObject() is BrownBear bear)
            {
                bear.TakeHit();
            }
        }
    }

    private void OnAnimationFinished()
    {
        if (_anim.Animation == Simulation.CurrentAttackAnimation
            && Simulation.CompleteAttack())
        {
            _anim.Play(Simulation.CurrentIdleAnimation);
        }
    }
}
