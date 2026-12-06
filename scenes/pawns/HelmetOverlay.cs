using Godot;
using GdTesting.Simulation;
using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Pawns;

/// <summary>
/// Layered helmet overlay synchronized frame-for-frame with its parent <see cref="AnimatedSprite2D"/> and <see cref="Pawn"/>.
/// </summary>
[Tool]
public partial class HelmetOverlay : Sprite2D
{
    private const int DirectionFrames = 4;

    private AnimatedSprite2D? _anim;
    private Pawn? _pawn;
    private ArmorId _helmetId = ArmorId.None;

    public ArmorId HelmetId => _helmetId;

    public override void _EnterTree()
    {
        _anim = GetParentOrNull<AnimatedSprite2D>();
        _pawn = _anim?.GetParentOrNull<Pawn>();
        if (_anim is not null)
        {
            _anim.FrameChanged += OnSpriteStateChanged;
            _anim.AnimationChanged += OnSpriteStateChanged;
        }
    }

    public override void _ExitTree()
    {
        if (_anim is not null && IsInstanceValid(_anim))
        {
            _anim.FrameChanged -= OnSpriteStateChanged;
            _anim.AnimationChanged -= OnSpriteStateChanged;
        }

        _anim = null;
        _pawn = null;
    }

    public override void _Ready()
    {
        Hframes = DirectionFrames;
        Centered = true;
        Visible = _helmetId != ArmorId.None;
    }

    public override void _Process(double delta)
    {
        if (Engine.IsEditorHint() || !Visible || _anim is null || _pawn is null)
        {
            return;
        }

        SyncPose(_pawn.Facing, _pawn.WeaponKind);
    }

    /// <summary>
    /// Equips or clears the displayed helmet sprite strip.
    /// </summary>
    public void SetHelmet(ArmorId helmetId)
    {
        _helmetId = helmetId;
        if (helmetId == ArmorId.None)
        {
            Texture = null;
            Visible = false;
            return;
        }

        ArmorDefinition definition = ArmorCatalog.Get(helmetId);
        Texture2D texture = GD.Load<Texture2D>(definition.OverlayTexturePath)
            ?? throw new InvalidOperationException($"Missing helmet overlay texture '{definition.OverlayTexturePath}' for '{helmetId}'.");
        Texture = texture;
        Hframes = DirectionFrames;
        Centered = true;
        Visible = true;
    }

    /// <summary>
    /// Updates frame direction, local offset, and hit-flash tint to match the current character animation pose.
    /// </summary>
    public void SyncPose(FacingDirection fallbackFacing, WeaponKind weaponKind)
    {
        if (!Visible || _anim is null)
        {
            return;
        }

        HeadPose pose = PlayerHeadAnchors.Resolve(
            _anim.Animation.ToString(),
            _anim.Frame,
            weaponKind,
            fallbackFacing);
        Frame = (int)pose.Facing;
        Position = _anim.Offset + new Vector2(pose.OffsetX, pose.OffsetY);
        SelfModulate = _anim.SelfModulate;
    }

    private void OnSpriteStateChanged()
    {
        if (!Visible || _pawn is null || Engine.IsEditorHint())
        {
            return;
        }

        SyncPose(_pawn.Facing, _pawn.WeaponKind);
    }
}
