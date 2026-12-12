using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Villagers;

public partial class HoodedClerkController : VillagerController
{
    [ExportGroup("Clerk")]
    [Export(PropertyHint.Range, "0.1,60,0.1,or_greater,suffix:s")]
    public double FirstPauseSeconds { get; set; } = 0.3;

    [Export(PropertyHint.Range, "0.1,60,0.1,or_greater,suffix:s")]
    public double SecondPauseSeconds { get; set; } = 1.2;

    protected override RoutineStop? GetRoutineStop(int index) => index switch
    {
        0 => new(new Vector2(6, 16), FacingDirection.Right, FirstPauseSeconds),
        1 => new(new Vector2(36, 16), FacingDirection.Up, SecondPauseSeconds),
        2 => new(new Vector2(-6, 16), FacingDirection.Down, SpecialLoopSeconds, "read"),
        _ => null,
    };
}
