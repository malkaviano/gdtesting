using Godot;
using GdTesting.Simulation;
using GdTesting.Simulation.Pawns;

namespace GdTesting.Scenes.Combat;

[Tool]
public partial class SimpleHurtbox : Node, IHurtbox
{
    [Export]
    public Node2D? Collider { get; set; }

    public FacingDirection ActiveFacing { get; private set; } = PawnState.DefaultFacing;
    public override void _Ready() => SetFacing(ActiveFacing);

    private Vector2? CenterOverride => HurtboxCenter.FindOn(GetParent())?.Position;
    private HurtboxGeometry Geometry => new(Collider, centerOverride: CenterOverride);

    public bool HasGeometry(FacingDirection facing) => Geometry.IsValid;

    public override string[] _GetConfigurationWarnings() =>
        Geometry.IsValid ? [] : ["Assign a collision shape or polygon to Collider."];

    public void SetFacing(FacingDirection facing)
    {
        if (!Engine.IsEditorHint() && !Geometry.IsValid)
        {
            throw new InvalidOperationException($"SimpleHurtbox on '{GetParent()?.Name}' requires a valid Collider.");
        }

        ActiveFacing = facing;
        Geometry.SetDisabled(false);
    }

    public Vector2 GetLocalCenter(FacingDirection facing) => Geometry.LocalCenter;
    public Rect2 GetLocalBounds(FacingDirection facing) => Geometry.GetLocalBounds();
    public Vector2 ToGlobal(Vector2 localPoint) => GetParentOrNull<Node2D>()?.ToGlobal(localPoint) ?? localPoint;

    public bool TryMeasureLocalSupportExtent(FacingDirection facing, Vector2 localOrigin, Vector2 unitDir, out float extent) =>
        Geometry.TryMeasureSupport(localOrigin, unitDir, useGlobalTransform: false, out extent);

    public bool TryMeasureWorldSupportExtent(Vector2 worldOrigin, Vector2 unitDir, out float extent) =>
        Geometry.TryMeasureSupport(worldOrigin, unitDir, useGlobalTransform: true, out extent);
}
