using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Villagers;

public partial class HoodedClerkController : VillagerController
{
    protected override IReadOnlyList<RoutineStop> Routine { get; } =
    [
        new(new Vector2(6, 16), FacingDirection.Right, 0.3),
        new(new Vector2(36, 16), FacingDirection.Up, 1.2),
        new(new Vector2(-6, 16), FacingDirection.Down, 3.0, "read"),
    ];
}
