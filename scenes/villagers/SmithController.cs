using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Villagers;

public partial class SmithController : VillagerController
{
    protected override IReadOnlyList<RoutineStop> Routine { get; } =
    [
        new(new Vector2(17, -7), FacingDirection.Right, 3.0, "hammer"),
        new(new Vector2(17, -7), FacingDirection.Right, 0.7),
    ];
}
