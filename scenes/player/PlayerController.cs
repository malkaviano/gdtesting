using System.Linq;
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
    public int InitialSlot { get; set; } = 3;

    public int ActiveSlot { get; private set; } = -1;

    public override void Attach(Pawn pawn)
    {
        base.Attach(pawn);
        if (pawn.EquippedProfile is null && Loadout.Length > 0)
        {
            SelectSlot(InitialSlot);
        }
    }

    public override ControllerSnapshot? CaptureState() => new PlayerControllerSnapshot(ActiveSlot);

    public override void RestoreState(ControllerSnapshot? state)
    {
        if (state is PlayerControllerSnapshot playerState)
        {
            ActiveSlot = playerState.ActiveSlot >= 0 && playerState.ActiveSlot < Loadout.Length
                ? playerState.ActiveSlot
                : (Loadout.Length > 0 ? InitialSlot : -1);
        }
    }

    public override WeaponProfile? ResolveWeaponProfile(string resourcePath)
    {
        if (!string.IsNullOrEmpty(resourcePath))
        {
            foreach (WeaponProfile? candidate in Loadout.Concat(NextVariant.Keys).Concat(NextVariant.Values))
            {
                if (candidate is not null && candidate.ResourcePath == resourcePath)
                {
                    return candidate;
                }
            }

            if (ResourceLoader.Exists(resourcePath)
                && ResourceLoader.Load<WeaponProfile>(resourcePath) is { } loaded)
            {
                return loaded;
            }
        }

        return ActiveSlot >= 0 && ActiveSlot < Loadout.Length ? Loadout[ActiveSlot] : null;
    }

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
                    if (slot == ActiveSlot && ControlledPawn.EquippedProfile is { } current &&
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

        if (slotIndex == ActiveSlot)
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
