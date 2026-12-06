using System.Linq;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Equipment;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Pawns;
using GdTesting.Simulation.Weapons;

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
    private FacingDirection _facing = PawnState.DefaultFacing;
    private WeaponId _lastInitialMainId = WeaponId.None;
    private WeaponId _lastInitialOffId = WeaponId.None;
    private ArmorLoadout _lastInitialArmor = ArmorLoadout.Empty;
    private SpriteFrames? _lastUnarmedFrames;
    private bool _hasSyncedInitialWeapon;

    [Export]
    public FacingDirection Facing
    {
        get => _facing;
        set
        {
            _facing = value;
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
        WeaponLoadout initial = ResolveInitialLoadout();
        _lastInitialMainId = initial.MainId;
        _lastInitialOffId = initial.OffId;
        _lastInitialArmor = ResolveInitialArmor();
        _lastUnarmedFrames = _pawn?.UnarmedFrames;
        _hasSyncedInitialWeapon = true;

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

        if (what == NotificationEditorPreSave && ApplyIdlePose(PawnState.DefaultFacing))
        {
            var anim = _pawn.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
            anim.Autoplay = anim.Animation;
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

        WeaponLoadout initial = ResolveInitialLoadout();
        ArmorLoadout initialArmor = ResolveInitialArmor();
        SpriteFrames? unarmedFrames = _pawn.UnarmedFrames;
        if (_hasSyncedInitialWeapon
            && initial.MainId == _lastInitialMainId
            && initial.OffId == _lastInitialOffId
            && initialArmor == _lastInitialArmor
            && unarmedFrames == _lastUnarmedFrames)
        {
            return false;
        }

        _hasSyncedInitialWeapon = true;
        _lastInitialMainId = initial.MainId;
        _lastInitialOffId = initial.OffId;
        _lastInitialArmor = initialArmor;
        _lastUnarmedFrames = unarmedFrames;
        ApplyIdlePose(_facing);
        return true;
    }

    internal bool ApplyIdlePose(FacingDirection facing)
    {
        _pawn?.GetChildren().OfType<IHurtbox>().FirstOrDefault()?.SetFacing(facing);
        AnimatedSprite2D? anim = _pawn?.GetNodeOrNull<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        if (anim is null)
        {
            return false;
        }

        if (ResolveEditorWeaponFrames() is { } frames && anim.SpriteFrames != frames)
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
        ArmorLoadout initialArmor = ResolveInitialArmor();
        WeaponKind weaponKind = ResolveInitialLoadout().Weapon.Kind;
        if (anim.GetNodeOrNull<HelmetOverlay>(nameof(HelmetOverlay)) is { } helmetOverlay)
        {
            helmetOverlay.SetHelmet(initialArmor.Helmet);
            helmetOverlay.SyncPose(facing, weaponKind);
        }

        if (anim.GetNodeOrNull<BodyArmorOverlay>(nameof(BodyArmorOverlay)) is { } bodyArmorOverlay)
        {
            bodyArmorOverlay.SetBodyArmor(initialArmor.Cuirass, initialArmor.Greaves, initialArmor.Boots);
            bodyArmorOverlay.SyncPose(facing, weaponKind);
        }
        return true;
    }

    private WeaponLoadout ResolveInitialLoadout() =>
        _pawn?.GetChildren().OfType<EquipmentManager>().FirstOrDefault()?.TryResolveInitialLoadout()
        ?? WeaponLoadout.Empty;

    private ArmorLoadout ResolveInitialArmor() =>
        _pawn?.GetChildren().OfType<EquipmentManager>().FirstOrDefault()?.TryResolveInitialArmor()
        ?? ArmorLoadout.Empty;

    private SpriteFrames? ResolveEditorWeaponFrames() =>
        ResolveInitialLoadout().SpriteFramesPath is { } path
            ? GD.Load<SpriteFrames>(path)
            : _pawn?.UnarmedFrames;
}
