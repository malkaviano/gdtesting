using Godot;
using GdTesting.Simulation;
using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Pawns;

/// <summary>
/// Shader-driven cuirass, sleeve, greaves/pants, and boots layer synchronized frame-for-frame with its parent <see cref="AnimatedSprite2D"/> and <see cref="Pawn"/>.
/// </summary>
[Tool]
public partial class BodyArmorOverlay : Node
{
    private const string ArmorShaderPath = "res://assets/shaders/player_armor.gdshader";

    private static readonly StringName ParamCuirassEnabled = "cuirass_enabled";
    private static readonly StringName ParamCuirassTexture = "cuirass_texture";
    private static readonly StringName ParamSleeveLutEnabled = "sleeve_lut_enabled";
    private static readonly StringName ParamSleeveLut = "sleeve_lut";
    private static readonly StringName ParamPantsEnabled = "pants_enabled";
    private static readonly StringName ParamPantsLut = "pants_lut";
    private static readonly StringName ParamBootsEnabled = "boots_enabled";
    private static readonly StringName ParamBootsLut = "boots_lut";
    private static readonly StringName ParamFrameRegion = "frame_region";
    private static readonly StringName ParamTorsoFacing = "torso_facing";
    private static readonly StringName ParamTorsoOffset = "torso_offset";

    private AnimatedSprite2D? _anim;
    private Pawn? _pawn;
    private ShaderMaterial? _material;
    private ArmorId _cuirassId = ArmorId.None;
    private ArmorId _greavesId = ArmorId.None;
    private ArmorId _bootsId = ArmorId.None;

    public ArmorId CuirassId => _cuirassId;
    public ArmorId GreavesId => _greavesId;
    public ArmorId BootsId => _bootsId;
    public bool HasBodyArmor => _cuirassId != ArmorId.None || _greavesId != ArmorId.None || _bootsId != ArmorId.None;
    public ShaderMaterial? ActiveMaterial => HasBodyArmor ? _material : null;

    public override void _EnterTree()
    {
        _anim = GetParentOrNull<AnimatedSprite2D>();
        _pawn = _anim?.GetParentOrNull<Pawn>();
        if (_anim is not null)
        {
            _anim.FrameChanged += OnSpriteStateChanged;
            _anim.AnimationChanged += OnSpriteStateChanged;
            if (HasBodyArmor && _material is not null)
            {
                _anim.Material = _material;
            }
        }
    }

    public override void _ExitTree()
    {
        if (_anim is not null && IsInstanceValid(_anim))
        {
            _anim.FrameChanged -= OnSpriteStateChanged;
            _anim.AnimationChanged -= OnSpriteStateChanged;
            if (ReferenceEquals(_anim.Material, _material))
            {
                _anim.Material = null;
            }
        }

        _anim = null;
        _pawn = null;
    }

    public override void _Ready()
    {
        if (!HasBodyArmor && _anim is not null && ReferenceEquals(_anim.Material, _material))
        {
            _anim.Material = null;
        }
    }

    public override void _Process(double delta)
    {
        if (Engine.IsEditorHint() || !HasBodyArmor || _anim is null || _pawn is null)
        {
            return;
        }

        SyncPose(_pawn.Facing, _pawn.WeaponKind);
    }

    /// <summary>
    /// Applies or clears the cuirass, greaves/pants, and boots shader overlays.
    /// </summary>
    public void SetBodyArmor(ArmorId cuirassId, ArmorId greavesId, ArmorId bootsId = ArmorId.None)
    {
        ArmorDefinition? cuirassDef = ResolveSlotDefinition(cuirassId, ArmorPosition.CUIRASS);
        ArmorDefinition? greavesDef = ResolveSlotDefinition(greavesId, ArmorPosition.GREAVES);
        ArmorDefinition? bootsDef = ResolveSlotDefinition(bootsId, ArmorPosition.BOOTS);

        _cuirassId = cuirassId;
        _greavesId = greavesId;
        _bootsId = bootsId;

        if (!HasBodyArmor)
        {
            if (_material is not null)
            {
                _material.SetShaderParameter(ParamCuirassEnabled, false);
                _material.SetShaderParameter(ParamSleeveLutEnabled, false);
                _material.SetShaderParameter(ParamPantsEnabled, false);
                _material.SetShaderParameter(ParamBootsEnabled, false);
            }

            if (_anim is not null && ReferenceEquals(_anim.Material, _material))
            {
                _anim.Material = null;
            }

            return;
        }

        ShaderMaterial material = EnsureMaterial();
        if (cuirassDef is not null)
        {
            Texture2D cuirassTex = LoadRequiredTexture(cuirassDef.OverlayTexturePath, cuirassId);
            material.SetShaderParameter(ParamCuirassEnabled, true);
            material.SetShaderParameter(ParamCuirassTexture, cuirassTex);

            if (cuirassDef.PaletteTexturePath is { } sleevePath)
            {
                Texture2D sleeveTex = LoadRequiredTexture(sleevePath, cuirassId);
                material.SetShaderParameter(ParamSleeveLutEnabled, true);
                material.SetShaderParameter(ParamSleeveLut, sleeveTex);
            }
            else
            {
                material.SetShaderParameter(ParamSleeveLutEnabled, false);
            }
        }
        else
        {
            material.SetShaderParameter(ParamCuirassEnabled, false);
            material.SetShaderParameter(ParamSleeveLutEnabled, false);
        }

        if (greavesDef is not null)
        {
            Texture2D pantsTex = LoadRequiredTexture(greavesDef.OverlayTexturePath, greavesId);
            material.SetShaderParameter(ParamPantsEnabled, true);
            material.SetShaderParameter(ParamPantsLut, pantsTex);
        }
        else
        {
            material.SetShaderParameter(ParamPantsEnabled, false);
        }

        if (bootsDef is not null)
        {
            Texture2D bootsTex = LoadRequiredTexture(bootsDef.OverlayTexturePath, bootsId);
            material.SetShaderParameter(ParamBootsEnabled, true);
            material.SetShaderParameter(ParamBootsLut, bootsTex);
        }
        else
        {
            material.SetShaderParameter(ParamBootsEnabled, false);
        }

        if (_anim is not null && !ReferenceEquals(_anim.Material, material))
        {
            _anim.Material = material;
        }

        UpdateFrameRegionUniform(material);
    }

    /// <summary>
    /// Updates torso direction, local frame displacement, and spritesheet region uniforms for the active animation frame.
    /// </summary>
    public void SyncPose(FacingDirection fallbackFacing, WeaponKind weaponKind)
    {
        if (!HasBodyArmor || _material is null || _anim is null)
        {
            return;
        }

        HeadPose pose = PlayerHeadAnchors.Resolve(
            _anim.Animation.ToString(),
            _anim.Frame,
            weaponKind,
            fallbackFacing);
        _material.SetShaderParameter(ParamTorsoFacing, (int)pose.Facing);
        _material.SetShaderParameter(ParamTorsoOffset, new Vector2(pose.OffsetX, pose.OffsetY));
        UpdateFrameRegionUniform(_material);
    }

    private void OnSpriteStateChanged()
    {
        if (!HasBodyArmor || _pawn is null || Engine.IsEditorHint())
        {
            return;
        }

        SyncPose(_pawn.Facing, _pawn.WeaponKind);
    }

    private ShaderMaterial EnsureMaterial()
    {
        if (_material is not null)
        {
            return _material;
        }

        Shader shader = GD.Load<Shader>(ArmorShaderPath)
            ?? throw new InvalidOperationException($"Missing player armor shader at '{ArmorShaderPath}'.");
        _material = new ShaderMaterial { Shader = shader };
        return _material;
    }

    private void UpdateFrameRegionUniform(ShaderMaterial material)
    {
        if (_anim?.SpriteFrames is not { } frames)
        {
            return;
        }

        StringName animName = _anim.Animation;
        if (!frames.HasAnimation(animName))
        {
            return;
        }

        int count = frames.GetFrameCount(animName);
        if (count <= 0)
        {
            return;
        }

        int frameIndex = Mathf.Clamp(_anim.Frame, 0, count - 1);
        Texture2D? frameTex = frames.GetFrameTexture(animName, frameIndex);
        Rect2 region = frameTex switch
        {
            AtlasTexture atlas => atlas.Region,
            not null => new Rect2(Vector2.Zero, frameTex.GetSize()),
            _ => new Rect2(0, 0, 32, 32),
        };
        material.SetShaderParameter(ParamFrameRegion, region);
    }

    private static ArmorDefinition? ResolveSlotDefinition(ArmorId armorId, ArmorPosition expectedPosition)
    {
        if (armorId == ArmorId.None)
        {
            return null;
        }

        ArmorDefinition definition = ArmorCatalog.Get(armorId);
        if (definition.Position != expectedPosition)
        {
            throw new InvalidOperationException(
                $"Armor '{definition.Name}' ({definition.Position}) is not compatible with {expectedPosition} overlay.");
        }

        return definition;
    }

    private static Texture2D LoadRequiredTexture(string path, ArmorId armorId) =>
        GD.Load<Texture2D>(path)
            ?? throw new InvalidOperationException($"Missing armor texture '{path}' for '{armorId}'.");
}
