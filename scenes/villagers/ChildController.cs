using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Villagers;

public partial class ChildController : VillagerController
{
    protected override RoutineStop? GetRoutineStop(int index) => index switch
    {
        0 or 2 => new(new Vector2(16, -11), FacingDirection.Down, SpecialLoopSeconds, "hop"),
        1 => new(new Vector2(40, -11), FacingDirection.Down, SpecialLoopSeconds, "hop"),
        _ => null,
    };
}
