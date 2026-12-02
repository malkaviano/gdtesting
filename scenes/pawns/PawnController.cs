using Godot;
using GdTesting.Simulation.Pawns;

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
    /// Samples the controller's desired movement and attack intent for the current physics tick.
    /// </summary>
    public virtual PawnIntent ReadIntent(Pawn pawn, double delta) => default;
}
