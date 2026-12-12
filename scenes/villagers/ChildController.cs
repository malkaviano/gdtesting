using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Villagers;

public partial class ChildController : VillagerController
{
    protected override IReadOnlyList<RoutineStop> Routine { get; } =
    [
        new(new Vector2(16, -11), FacingDirection.Down, 1.0, "hop"),
        new(new Vector2(40, -11), FacingDirection.Down, 1.0, "hop"),
        new(new Vector2(16, -11), FacingDirection.Down, 1.0, "hop"),
    ];
}
