using System;
using Godot;

namespace GdTesting.Scenes.Player;

/// <summary>
/// Player-following <see cref="Camera2D"/> with smooth mouse-wheel zoom clamped between <see cref="MinZoom"/> and <see cref="MaxZoom"/>.
/// </summary>
public partial class PlayerCamera : Camera2D
{
    private const float AbsoluteMinZoom = 0.05f;
    private const float SnapEpsilon = 0.0005f;

    private float _targetZoom;

    [Export(PropertyHint.Range, "0.1,4.0,0.05")]
    public float MinZoom { get; set; } = 0.5f;

    [Export(PropertyHint.Range, "0.1,4.0,0.05")]
    public float MaxZoom { get; set; } = 1.0f;

    [Export(PropertyHint.Range, "0.01,1.0,0.05")]
    public float ZoomStep { get; set; } = 0.1f;

    [Export(PropertyHint.Range, "0.0,30.0,0.5")]
    public float ZoomSmoothingSpeed { get; set; } = 10.0f;

    /// <summary>
    /// Clamped zoom target that the camera is smoothly approaching.
    /// </summary>
    public float TargetZoom => _targetZoom;

    public override void _Ready()
    {
        _targetZoom = ClampZoom(Zoom.X);
        Zoom = new Vector2(_targetZoom, _targetZoom);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { Pressed: true } mouseEvent)
        {
            return;
        }

        switch (mouseEvent.ButtonIndex)
        {
            case MouseButton.WheelUp:
                AdjustZoom(ZoomStep);
                break;
            case MouseButton.WheelDown:
                AdjustZoom(-ZoomStep);
                break;
        }
    }

    public override void _Process(double delta)
    {
        float current = Zoom.X;
        if (MathF.Abs(current - _targetZoom) <= SnapEpsilon && MathF.Abs(Zoom.Y - _targetZoom) <= SnapEpsilon)
        {
            if (current != _targetZoom || Zoom.Y != _targetZoom)
            {
                Zoom = new Vector2(_targetZoom, _targetZoom);
            }

            return;
        }

        if (ZoomSmoothingSpeed <= 0.0f)
        {
            Zoom = new Vector2(_targetZoom, _targetZoom);
            return;
        }

        float weight = 1.0f - MathF.Exp(-ZoomSmoothingSpeed * (float)delta);
        float next = Mathf.Lerp(current, _targetZoom, weight);
        if (MathF.Abs(next - _targetZoom) <= SnapEpsilon)
        {
            next = _targetZoom;
        }

        Zoom = new Vector2(next, next);
    }

    /// <summary>
    /// Sets the target uniform zoom clamped to [<see cref="MinZoom"/>, <see cref="MaxZoom"/>].
    /// </summary>
    public void SetTargetZoom(float zoom)
    {
        _targetZoom = ClampZoom(zoom);
        if (ZoomSmoothingSpeed <= 0.0f)
        {
            Zoom = new Vector2(_targetZoom, _targetZoom);
        }
    }

    /// <summary>
    /// Adjusts <see cref="TargetZoom"/> by <paramref name="delta"/> within configured zoom bounds.
    /// </summary>
    public void AdjustZoom(float delta) => SetTargetZoom(_targetZoom + delta);

    private float ClampZoom(float zoom)
    {
        float safeMin = MathF.Max(AbsoluteMinZoom, MinZoom);
        float safeMax = MathF.Max(safeMin, MaxZoom);
        float candidate = float.IsFinite(zoom) ? zoom : safeMin;
        return Math.Clamp(candidate, safeMin, safeMax);
    }
}
