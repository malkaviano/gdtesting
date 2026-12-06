using Godot;
using GdTesting.Scenes.Weapons;

namespace GdTesting.Scenes.Equipment;

[Tool]
[GlobalClass]
public partial class WeaponSlot : EquipmentSlot
{
    private Json? _initialWeapon;
    private Json? _resolvedFor;
    private WeaponDefinition? _resolvedDefinition;
    private WeaponProfile? _resolvedProfile;
    private string? _resolveError;

    [Export] public WeaponPosition Position { get; set; }

    [Export]
    public Json? InitialWeapon
    {
        get => _initialWeapon;
        set
        {
            _initialWeapon = value;
            _resolvedFor = null;
            _resolvedDefinition = null;
            _resolvedProfile = null;
            _resolveError = null;
            if (Engine.IsEditorHint() && IsInsideTree())
            {
                UpdateConfigurationWarnings();
                GetParentOrNull<EquipmentManager>()?.UpdateConfigurationWarnings();
            }
        }
    }

    public EquippedWeapon? Item { get; private set; }
    public bool IsEmpty => Item is null;

    public (WeaponDefinition Definition, WeaponProfile Profile)? ResolveInitialWeapon()
    {
        if (_initialWeapon is null)
        {
            return null;
        }

        if (!ReferenceEquals(_resolvedFor, _initialWeapon))
        {
            _resolvedFor = _initialWeapon;
            try
            {
                WeaponProfile profile = WeaponDefinition.LoadProfile(_initialWeapon);
                WeaponDefinition definition = WeaponDefinition.For(profile);
                _resolvedProfile = profile;
                _resolvedDefinition = definition;
                _resolveError = null;
            }
            catch (InvalidOperationException ex)
            {
                _resolvedProfile = null;
                _resolvedDefinition = null;
                _resolveError = ex.Message;
            }
        }

        if (_resolveError is not null)
        {
            throw new InvalidOperationException(_resolveError);
        }

        return _resolvedProfile is null || _resolvedDefinition is null
            ? null
            : (_resolvedDefinition, _resolvedProfile);
    }

    public void SetItem(EquippedWeapon item)
    {
        ArgumentNullException.ThrowIfNull(item);
        Item = item;
    }

    public void Clear() => Item = null;
}
