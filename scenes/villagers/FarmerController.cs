using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Villagers;

public partial class FarmerController : VillagerController
{
    protected override RoutineStop? GetRoutineStop(int index) => index switch
    {
        0 => new(new Vector2(-22, 9), FacingDirection.Left, SpecialLoopSeconds, "scatter_grain"),
        1 => new(new Vector2(-10, 9), FacingDirection.Left, SpecialLoopSeconds, "scatter_grain"),
        _ => null,
    };
}
