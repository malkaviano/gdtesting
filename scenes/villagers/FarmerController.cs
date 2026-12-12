using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Villagers;

public partial class FarmerController : VillagerController
{
    protected override IReadOnlyList<RoutineStop> Routine { get; } =
    [
        new(new Vector2(-22, 9), FacingDirection.Left, 2.0, "scatter_grain"),
        new(new Vector2(-10, 9), FacingDirection.Left, 2.0, "scatter_grain"),
    ];
}
