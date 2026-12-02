using System.Linq;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Debug;

/// <summary>
/// Editor-only component that previews its parent <see cref="Pawn"/>'s idle orientation and frames at design time.
/// </summary>
[Tool]
public partial class PawnPreview : Node
{
    private const string PropertyNameKey = "name";
    private const string PropertyUsageKey = "usage";

    private Pawn? _pawn;
    private FacingDirection _facing = FacingDirection.Down;
    private bool _hasExplicitFacing;
    private FacingDirection _lastPawnInitialFacing = FacingDirection.Down;
    private SpriteFrames? _lastPawnWeaponFrames;

    [Export]
    public FacingDirection Facing
    {
        get => _facing;
        set
        {
            _facing = value;
            _hasExplicitFacing = true;
            if (Engine.IsEditorHint() && IsInsideTree())
            {
                ApplyIdlePose(_facing);
            }
        }
    }

    public override void _ValidateProperty(Godot.Collections.Dictionary property)
    {
        if (property[PropertyNameKey].AsStringName() == PropertyName.Facing)
        {
            var usage = (PropertyUsageFlags)property[PropertyUsageKey].AsInt64();
            property[PropertyUsageKey] = (long)((usage | PropertyUsageFlags.Editor) & ~PropertyUsageFlags.Storage);
        }
    }

    public override void _EnterTree() => _pawn = GetParentOrNull<Pawn>();

    public override void _ExitTree() => _pawn = null;

    public override void _Ready()
    {
        _pawn = GetParentOrNull<Pawn>();
        if (_pawn is not null)
        {
            _lastPawnInitialFacing = _pawn.InitialFacing;
            _lastPawnWeaponFrames = _pawn.InitialWeapon?.Frames;
            if (!_hasExplicitFacing)
            {
                _facing = _pawn.InitialFacing;
            }
        }

        if (!Engine.IsEditorHint())
        {
            SetProcess(false);
            return;
        }

        ApplyIdlePose(_facing);
    }

    public override void _Process(double delta)
    {
        if (Engine.IsEditorHint())
        {
            SyncFromPawn();
        }
    }

    public override void _Notification(int what)
    {
        if (!Engine.IsEditorHint() || !IsInsideTree() || _pawn is null)
        {
            return;
        }

        if (what == NotificationEditorPreSave)
        {
            ApplyIdlePose(_pawn.InitialFacing, syncAutoplay: true);
        }
        else if (what == NotificationEditorPostSave)
        {
            ApplyIdlePose(_facing);
        }
    }

    internal bool SyncFromPawn()
    {
        if (_pawn is null)
        {
            return false;
        }

        bool changed = false;
        if (_pawn.InitialFacing != _lastPawnInitialFacing)
        {
            _lastPawnInitialFacing = _pawn.InitialFacing;
            _facing = _pawn.InitialFacing;
            _hasExplicitFacing = false;
            if (Engine.IsEditorHint() && IsInsideTree())
            {
                NotifyPropertyListChanged();
            }

            changed = true;
        }

        SpriteFrames? weaponFrames = _pawn.InitialWeapon?.Frames;
        if (weaponFrames != _lastPawnWeaponFrames)
        {
            _lastPawnWeaponFrames = weaponFrames;
            changed = true;
        }

        if (changed)
        {
            ApplyIdlePose(_facing);
        }

        return changed;
    }

    internal bool ApplyIdlePose(FacingDirection facing, bool syncAutoplay = false)
    {
        _pawn?.GetChildren().OfType<IHurtbox>().FirstOrDefault()?.SetFacing(facing);
        AnimatedSprite2D? anim = _pawn?.GetNodeOrNull<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        if (anim is null)
        {
            return false;
        }

        if (_pawn?.InitialWeapon?.Frames is { } frames && anim.SpriteFrames != frames)
        {
            anim.SpriteFrames = frames;
        }

        string animation = AnimationNames.ForDirection(AnimationNames.Idle, facing);
        if (anim.SpriteFrames is null || !anim.SpriteFrames.HasAnimation(animation))
        {
            return false;
        }

        anim.Animation = animation;
        anim.Frame = 0;
        anim.FrameProgress = 0.0f;
        if (syncAutoplay)
        {
            anim.Autoplay = animation;
        }

        return true;
    }
}
