using Godot;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Optional root-motion displacement curve authored on an <see cref="AttackMoveProfile"/>.
/// </summary>
[Tool]
[GlobalClass]
public partial class AttackMotionProfile : Resource
{
    [Export(PropertyHint.Range, "0,5,0.005,or_greater,suffix:s")]
    public double WindupSeconds { get; set; }

    [Export(PropertyHint.Range, "0,5,0.005,or_greater,suffix:s")]
    public double DriveSeconds { get; set; }

    [Export(PropertyHint.Range, "-128,128,0.5,or_greater,or_less,suffix:px")]
    public float Distance { get; set; }

    /// <summary>
    /// Converts this curve into an immutable simulation <see cref="AttackMotion"/>.
    /// </summary>
    public AttackMotion ToAttackMotion() =>
        DriveSeconds > 0.0 && Distance != 0.0f
            ? new AttackMotion(WindupSeconds, DriveSeconds, Distance)
            : AttackMotion.None;
}
