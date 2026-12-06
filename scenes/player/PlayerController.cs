using Godot;
using GdTesting.Scenes.Equipment;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Pawns;
using GdTesting.Simulation.Persistence;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Player;

/// <summary>
/// Human input and weapon-loadout controller driving the player <see cref="Pawn"/>.
/// </summary>
public partial class PlayerController : PawnController
{
    private static readonly StringName MoveLeft = "ui_left";
    private static readonly StringName MoveRight = "ui_right";
    private static readonly StringName MoveUp = "ui_up";
    private static readonly StringName MoveDown = "ui_down";

    [Export]
    public Godot.Collections.Array<WeaponId> Loadout { get; set; } = [];

    [Export]
    public Godot.Collections.Array<WeaponId> OffHandLoadout { get; set; } = [];

    [Export]
    public Godot.Collections.Array<WeaponId> ShieldCycle { get; set; } = [];

    [Export]
    public Godot.Collections.Array<ArmorId> HelmetCycle { get; set; } = [];

    [Export]
    public Godot.Collections.Array<ArmorId> CuirassCycle { get; set; } = [];

    [Export]
    public Godot.Collections.Array<ArmorId> GreavesCycle { get; set; } = [];

    [Export]
    public Godot.Collections.Array<ArmorId> BootsCycle { get; set; } = [];

    [Export]
    public int InitialSlot { get; set; } = 0;

    public int ActiveSlot { get; private set; } = -1;
    private HumanEquipment? _equipment;

    public override void Attach(Pawn pawn)
    {
        _equipment = pawn.Equipment as HumanEquipment
            ?? throw new InvalidOperationException($"{nameof(PlayerController)} requires {nameof(HumanEquipment)} on pawn '{pawn.Name}'.");
        base.Attach(pawn);
        if (ActiveSlot < 0)
        {
            ActiveSlot = FindMatchingSlot(_equipment.MainWeaponId, _equipment.OffHandWeaponId);
        }
    }

    public override ControllerSnapshot? CaptureState() => new PlayerControllerSnapshot(ActiveSlot);

    public override void RestoreState(ControllerSnapshot? state)
    {
        if (state is PlayerControllerSnapshot playerState)
        {
            ActiveSlot = RestoredSlot(playerState);
        }
    }

    private int RestoredSlot(PlayerControllerSnapshot state) =>
        state.ActiveSlot >= 0 && state.ActiveSlot < Loadout.Count
            ? state.ActiveSlot
            : (Loadout.Count > 0 ? InitialSlot : -1);

    public override void _UnhandledInput(InputEvent @event)
    {
        if (ControlledPawn is null || !ControlledPawn.IsAlive)
        {
            return;
        }

        if (@event is InputEventKey { Pressed: true, Echo: false } keyEvent)
        {
            switch (keyEvent.Keycode)
            {
                case >= Key.Key1 and <= Key.Key9:
                    int slot = (int)keyEvent.Keycode - (int)Key.Key1;
                    if (IsSelectedSlot(slot) && CanCycleShield(slot))
                    {
                        CycleOffHandShield();
                    }
                    else
                    {
                        SelectSlot(slot);
                    }
                    break;
                case Key.H:
                    CycleArmorSlot(ArmorPosition.HELMET, HelmetCycle);
                    break;
                case Key.C:
                    CycleArmorSlot(ArmorPosition.CUIRASS, CuirassCycle);
                    break;
                case Key.P:
                    CycleArmorSlot(ArmorPosition.GREAVES, GreavesCycle);
                    break;
                case Key.B:
                    CycleArmorSlot(ArmorPosition.BOOTS, BootsCycle);
                    break;
                case Key.Space:
                case Key.J:
                    ControlledPawn.TryTriggerAttack(AttackInput.Primary);
                    break;
            }
        }
        else if (@event is InputEventMouseButton { Pressed: true } mouseEvent)
        {
            switch (mouseEvent.ButtonIndex)
            {
                case MouseButton.Left:
                    ControlledPawn.TryTriggerAttack(AttackInput.Primary);
                    break;
                case MouseButton.Right:
                    ControlledPawn.TryTriggerAttack(AttackInput.Secondary);
                    break;
            }
        }
    }

    public override PawnIntent ReadIntent(Pawn pawn, double delta)
    {
        Vector2 dir = ReadMovementInput();
        return new PawnIntent(new System.Numerics.Vector2(dir.X, dir.Y));
    }

    /// <summary>
    /// Equips the main and optional off-hand weapons configured at <paramref name="slotIndex"/>.
    /// </summary>
    public bool SelectSlot(int slotIndex)
    {
        if (ControlledPawn is null || _equipment is null || slotIndex < 0 || slotIndex >= Loadout.Count)
        {
            return false;
        }

        if (IsSelectedSlot(slotIndex))
        {
            return true;
        }

        WeaponId mainId = Loadout[slotIndex];
        WeaponId offId = OffHandForSlot(slotIndex);
        if (!_equipment.EquipLoadout(mainId, offId))
        {
            return false;
        }

        ActiveSlot = slotIndex;
        return true;
    }

    private void CycleOffHandShield()
    {
        if (ControlledPawn is null || _equipment is null || ShieldCycle.Count == 0)
        {
            return;
        }

        int currentIndex = ShieldCycle.IndexOf(_equipment.OffHandWeaponId);
        int nextIndex = currentIndex < 0 ? 0 : (currentIndex + 1) % ShieldCycle.Count;
        WeaponId nextOff = ShieldCycle[nextIndex];
        if (nextOff == WeaponId.None)
        {
            _equipment.Unequip(WeaponPosition.OFF);
        }
        else
        {
            _equipment.Equip(nextOff);
        }
    }

    private void CycleArmorSlot(ArmorPosition position, Godot.Collections.Array<ArmorId> cycle)
    {
        if (ControlledPawn is null || _equipment is null || cycle.Count == 0)
        {
            return;
        }

        ArmorId current = _equipment.ActiveArmor.Get(position);
        int currentIndex = cycle.IndexOf(current);
        int nextIndex = currentIndex < 0 ? 0 : (currentIndex + 1) % cycle.Count;
        ArmorId nextArmor = cycle[nextIndex];
        if (nextArmor == ArmorId.None)
        {
            _equipment.UnequipArmor(position);
        }
        else
        {
            _equipment.EquipArmor(nextArmor);
        }
    }

    private WeaponId OffHandForSlot(int index) =>
        index >= 0 && index < OffHandLoadout.Count ? OffHandLoadout[index] : WeaponId.None;

    private bool CanCycleShield(int index) =>
        index >= 0
        && index < Loadout.Count
        && OffHandForSlot(index) == WeaponId.None
        && ShieldCycle.Count > 1
        && Loadout[index] != WeaponId.None
        && WeaponCatalog.Get(Loadout[index]).Position == WeaponPosition.MAIN;

    private bool IsSelectedSlot(int index) =>
        index == ActiveSlot
        && SlotMatchesLoadout(
            index,
            _equipment?.MainWeaponId ?? WeaponId.None,
            _equipment?.OffHandWeaponId ?? WeaponId.None);

    private int FindMatchingSlot(WeaponId mainId, WeaponId offId)
    {
        for (int i = 0; i < Loadout.Count; i++)
        {
            if (SlotMatchesLoadout(i, mainId, offId))
            {
                return i;
            }
        }

        return -1;
    }

    private bool SlotMatchesLoadout(int index, WeaponId mainId, WeaponId offId)
    {
        if (index < 0 || index >= Loadout.Count)
        {
            return false;
        }

        if (mainId != Loadout[index])
        {
            return false;
        }

        WeaponId slotOff = OffHandForSlot(index);
        if (offId == slotOff)
        {
            return true;
        }

        return CanCycleShield(index) && ShieldCycle.Contains(offId);
    }

    private static Vector2 ReadMovementInput()
    {
        Vector2 dir = Input.GetVector(MoveLeft, MoveRight, MoveUp, MoveDown);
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
}
