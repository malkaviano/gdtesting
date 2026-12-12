using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Villagers;

public partial class SmithController : VillagerController
{
    [ExportGroup("Smith")]
    [Export(PropertyHint.Range, "0.1,60,0.1,or_greater,suffix:s")]
    public double AfterHammerPauseSeconds { get; set; } = 0.7;

    protected override RoutineStop? GetRoutineStop(int index) => index switch
    {
        0 => new(new Vector2(17, -7), FacingDirection.Right, SpecialLoopSeconds, "hammer"),
        1 => new(new Vector2(17, -7), FacingDirection.Right, AfterHammerPauseSeconds),
        _ => null,
    };
}
