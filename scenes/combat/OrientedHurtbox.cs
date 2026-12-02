using Godot;
using GdTesting.Simulation;
using GdTesting.Simulation.Pawns;

namespace GdTesting.Scenes.Combat;

[Tool]
public partial class OrientedHurtbox : Node, IHurtbox
{
    [Export]
    public Node2D? HorizontalCollider { get; set; }

    [Export]
    public Node2D? VerticalCollider { get; set; }

    public FacingDirection ActiveFacing { get; private set; } = PawnState.DefaultFacing;
    public override void _Ready() => SetFacing(ActiveFacing);

    private Vector2? CenterOverride => HurtboxCenter.FindOn(GetParent())?.Position;

    private static bool IsHorizontal(FacingDirection facing) =>
        facing is FacingDirection.Left or FacingDirection.Right;

    private HurtboxGeometry GeometryFor(FacingDirection facing)
    {
        if (!IsHorizontal(facing))
        {
            return new(VerticalCollider, centerOverride: CenterOverride);
        }

        bool reflect = HorizontalCollider is MirroredHurtboxPolygon polygon
            && polygon.Mirrored != (facing == FacingDirection.Right);
        return new(HorizontalCollider, reflect, CenterOverride);
    }

    public bool HasGeometry(FacingDirection facing) => GeometryFor(facing).IsValid;

    private bool HasBothAxes =>
        HorizontalCollider != VerticalCollider && HasGeometry(FacingDirection.Right) && HasGeometry(FacingDirection.Up);

    public override string[] _GetConfigurationWarnings() =>
        HasBothAxes ? [] : ["Assign distinct, valid horizontal and vertical colliders."];

    public void SetFacing(FacingDirection facing)
    {
        if (!Engine.IsEditorHint() && !HasBothAxes)
        {
            throw new InvalidOperationException($"OrientedHurtbox on '{GetParent()?.Name}' requires distinct, valid horizontal and vertical colliders.");
        }

        ActiveFacing = facing;
        bool horizontal = IsHorizontal(facing);
        if (horizontal && HorizontalCollider is MirroredHurtboxPolygon polygon)
        {
            polygon.SetMirrored(facing == FacingDirection.Right);
        }

        SetActive(HorizontalCollider, horizontal);
        SetActive(VerticalCollider, !horizontal);
    }

    private static void SetActive(Node2D? collider, bool active)
    {
        if (collider is null)
        {
            return;
        }

        new HurtboxGeometry(collider).SetDisabled(!active);
        collider.Visible = active;
    }

    public Vector2 GetLocalCenter(FacingDirection facing) => GeometryFor(facing).LocalCenter;
    public Rect2 GetLocalBounds(FacingDirection facing) => GeometryFor(facing).GetLocalBounds();
    public Vector2 ToGlobal(Vector2 localPoint) => GetParentOrNull<Node2D>()?.ToGlobal(localPoint) ?? localPoint;

    public bool TryMeasureLocalSupportExtent(FacingDirection facing, Vector2 localOrigin, Vector2 unitDir, out float extent) =>
        GeometryFor(facing).TryMeasureSupport(localOrigin, unitDir, useGlobalTransform: false, out extent);

    public bool TryMeasureWorldSupportExtent(Vector2 worldOrigin, Vector2 unitDir, out float extent) =>
        GeometryFor(ActiveFacing).TryMeasureSupport(worldOrigin, unitDir, useGlobalTransform: true, out extent);
}
