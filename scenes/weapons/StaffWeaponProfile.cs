using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Weapons;

[Tool]
[GlobalClass]
public partial class StaffWeaponProfile : ArmedWeaponProfile
{
    /// <summary>Crystal position in pawn-local pixels on the release pose for each facing.</summary>
    [Export]
    public Godot.Collections.Dictionary<FacingDirection, Vector2> TipOffsets { get; set; } = new();

    public Vector2 TipPosition(Node2D wielder, FacingDirection facing) => wielder.ToGlobal(TipOffsets[facing]);

    protected override void ValidateProfile(IReadOnlyList<AttackMoveProfile> primaryMoves, IReadOnlyList<AttackMoveProfile> secondaryMoves)
    {
        foreach (FacingDirection facing in Enum.GetValues<FacingDirection>())
        {
            if (!TipOffsets.ContainsKey(facing))
            {
                throw new InvalidOperationException($"Missing staff tip offset for {facing}.");
            }
        }
    }
}
