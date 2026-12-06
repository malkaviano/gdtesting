using Godot;
using GdTesting.Scenes.Weapons;
using GdTesting.Simulation.Pawns;
using GdTesting.Simulation.Persistence;

namespace GdTesting.Scenes.Pawns;

/// <summary>
/// Base child node responsible for supplying movement and attack intents to its parent <see cref="Pawn"/>.
/// </summary>
public abstract partial class PawnController : Node
{
    protected Pawn? ControlledPawn { get; private set; }

    /// <summary>
    /// Binds this controller to <paramref name="pawn"/> once the pawn finishes initializing.
    /// </summary>
    public virtual void Attach(Pawn pawn) => ControlledPawn = pawn;

    /// <summary>
    /// Captures durable controller-owned state for serialization, or <see langword="null"/> when stateless.
    /// </summary>
    public virtual ControllerSnapshot? CaptureState() => null;

    /// <summary>
    /// Restores controller-specific durable state from a deserialized <see cref="ControllerSnapshot"/>.
    /// </summary>
    public virtual void RestoreState(ControllerSnapshot? state)
    {
    }

    /// <summary>
    /// Resolves a serialized weapon resource path using controller-owned tables before generic resource loading.
    /// </summary>
    public virtual WeaponProfile? ResolveWeaponProfile(string resourcePath) => null;

    /// <summary>
    /// Samples the controller's desired movement and attack intent for the current physics tick.
    /// </summary>
    public virtual PawnIntent ReadIntent(Pawn pawn, double delta) => default;
}
