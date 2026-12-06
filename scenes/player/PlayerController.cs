using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Weapons;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Pawns;
using GdTesting.Simulation.Persistence;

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
    public WeaponProfile[] Loadout { get; set; } = [];

    [Export]
    public Godot.Collections.Dictionary<WeaponProfile, WeaponProfile> NextVariant { get; set; } = new();

    [Export]
    public int InitialSlot { get; set; } = 0;

    public int ActiveSlot { get; private set; } = -1;

    public override void Attach(Pawn pawn)
    {
        base.Attach(pawn);
        if (ActiveSlot < 0)
        {
            ActiveSlot = FindMatchingSlot(pawn.EquippedProfile);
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
        state.ActiveSlot >= 0 && state.ActiveSlot < Loadout.Length
            ? state.ActiveSlot
            : (Loadout.Length > 0 ? InitialSlot : -1);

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
                    if (IsSelectedSlot(slot) && ControlledPawn.EquippedProfile is { } current &&
                        NextVariant.TryGetValue(current, out var next))
                    {
                        ControlledPawn.EquipWeapon(next);
                    }
                    else
                    {
                        SelectSlot(slot);
                    }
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
    /// Equips the weapon profile stored at <paramref name="slotIndex"/> in <see cref="Loadout"/>.
    /// </summary>
    public bool SelectSlot(int slotIndex)
    {
        if (ControlledPawn is null || slotIndex < 0 || slotIndex >= Loadout.Length)
        {
            return false;
        }

        if (IsSelectedSlot(slotIndex))
        {
            return true;
        }

        WeaponProfile? profile = Loadout[slotIndex];
        if (profile is null || !ControlledPawn.EquipWeapon(profile))
        {
            return false;
        }

        ActiveSlot = slotIndex;
        return true;
    }

    private bool IsSelectedSlot(int index) =>
        index == ActiveSlot && SlotMatchesProfile(index, ControlledPawn?.EquippedProfile);

    private int FindMatchingSlot(WeaponProfile? profile)
    {
        for (int i = 0; i < Loadout.Length; i++)
        {
            if (SlotMatchesProfile(i, profile))
            {
                return i;
            }
        }

        return -1;
    }

    private bool SlotMatchesProfile(int index, WeaponProfile? profile)
    {
        if (index < 0 || index >= Loadout.Length)
        {
            return false;
        }

        var visited = new HashSet<WeaponProfile>();
        WeaponProfile? stance = Loadout[index];
        while (stance is not null && visited.Add(stance))
        {
            bool matches = stance is UnarmedWeaponProfile
                ? profile is null
                : stance == profile;
            if (matches)
            {
                return true;
            }
            NextVariant.TryGetValue(stance, out stance);
        }
        return false;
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
