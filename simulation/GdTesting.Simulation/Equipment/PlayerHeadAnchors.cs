using GdTesting.Simulation.Weapons;

namespace GdTesting.Simulation.Equipment;

/// <summary>
/// Resolved directional head orientation and local pixel displacement for layered head/helmet overlays.
/// </summary>
public readonly record struct HeadPose(FacingDirection Facing, int OffsetX, int OffsetY);

/// <summary>
/// Exact per-frame head pixel offsets matching the procedural player sprite generators.
/// </summary>
public static class PlayerHeadAnchors
{
    private static readonly HeadPose[] WalkOffsetsDown =
        [new(FacingDirection.Down, 0, -1), new(FacingDirection.Down, 0, 0), new(FacingDirection.Down, 0, -1), new(FacingDirection.Down, 0, 0)];
    private static readonly HeadPose[] WalkOffsetsLeft =
        [new(FacingDirection.Left, 0, -1), new(FacingDirection.Left, 0, 0), new(FacingDirection.Left, 0, -1), new(FacingDirection.Left, 0, 0)];
    private static readonly HeadPose[] WalkOffsetsRight =
        [new(FacingDirection.Right, 0, -1), new(FacingDirection.Right, 0, 0), new(FacingDirection.Right, 0, -1), new(FacingDirection.Right, 0, 0)];
    private static readonly HeadPose[] WalkOffsetsUp =
        [new(FacingDirection.Up, 0, -1), new(FacingDirection.Up, 0, 0), new(FacingDirection.Up, 0, -1), new(FacingDirection.Up, 0, 0)];

    private static readonly HeadPose[][] Slash1H =
    [
        [new(FacingDirection.Down, -1, -1), new(FacingDirection.Down, 1, 2), new(FacingDirection.Down, 1, 2), new(FacingDirection.Down, 0, 1), new(FacingDirection.Down, 0, 0)],
        [new(FacingDirection.Left, 1, 0), new(FacingDirection.Left, -3, 1), new(FacingDirection.Left, -2, 1), new(FacingDirection.Left, -1, 0), new(FacingDirection.Left, 0, 0)],
        [new(FacingDirection.Right, -1, 0), new(FacingDirection.Right, 3, 1), new(FacingDirection.Right, 2, 1), new(FacingDirection.Right, 1, 0), new(FacingDirection.Right, 0, 0)],
        [new(FacingDirection.Up, 1, 1), new(FacingDirection.Up, -1, -2), new(FacingDirection.Up, -1, -2), new(FacingDirection.Up, 0, -1), new(FacingDirection.Up, 0, 0)],
    ];

    private static readonly HeadPose[][] HeavySlash2H =
    [
        [new(FacingDirection.Down, -1, 0), new(FacingDirection.Down, -2, -1), new(FacingDirection.Down, 2, 2), new(FacingDirection.Down, 2, 2), new(FacingDirection.Down, 1, 1), new(FacingDirection.Down, 0, 0)],
        [new(FacingDirection.Left, 1, 0), new(FacingDirection.Left, 2, -1), new(FacingDirection.Left, -3, 1), new(FacingDirection.Left, -2, 1), new(FacingDirection.Left, -1, 0), new(FacingDirection.Left, 0, 0)],
        [new(FacingDirection.Right, -1, 0), new(FacingDirection.Right, -2, -1), new(FacingDirection.Right, 3, 1), new(FacingDirection.Right, 2, 1), new(FacingDirection.Right, 1, 0), new(FacingDirection.Right, 0, 0)],
        [new(FacingDirection.Up, 0, 1), new(FacingDirection.Up, 2, 1), new(FacingDirection.Up, -1, -2), new(FacingDirection.Up, -1, -2), new(FacingDirection.Up, 0, -1), new(FacingDirection.Up, 0, 0)],
    ];

    private static readonly HeadPose[][] XbowShot =
    [
        [new(FacingDirection.Down, 0, 0), new(FacingDirection.Down, 0, -1), new(FacingDirection.Down, 0, -1), new(FacingDirection.Down, 0, 0), new(FacingDirection.Down, 0, 1)],
        [new(FacingDirection.Left, -1, 0), new(FacingDirection.Left, 2, 0), new(FacingDirection.Left, 1, 0), new(FacingDirection.Left, 0, 0), new(FacingDirection.Left, 0, 1)],
        [new(FacingDirection.Right, 1, 0), new(FacingDirection.Right, -2, 0), new(FacingDirection.Right, -1, 0), new(FacingDirection.Right, 0, 0), new(FacingDirection.Right, 0, 1)],
        [new(FacingDirection.Up, 0, -1), new(FacingDirection.Up, 0, 1), new(FacingDirection.Up, 0, 1), new(FacingDirection.Up, 0, 0), new(FacingDirection.Up, 0, 1)],
    ];

    private static readonly HeadPose[][] Thrust =
    [
        [new(FacingDirection.Down, 0, -1), new(FacingDirection.Down, 0, 1), new(FacingDirection.Down, 0, 2), new(FacingDirection.Down, 0, 1), new(FacingDirection.Down, 0, 0)],
        [new(FacingDirection.Left, 1, 0), new(FacingDirection.Left, -1, 0), new(FacingDirection.Left, -3, 0), new(FacingDirection.Left, -1, 0), new(FacingDirection.Left, 0, 0)],
        [new(FacingDirection.Right, -1, 0), new(FacingDirection.Right, 1, 0), new(FacingDirection.Right, 3, 0), new(FacingDirection.Right, 1, 0), new(FacingDirection.Right, 0, 0)],
        [new(FacingDirection.Up, 0, 1), new(FacingDirection.Up, 0, -1), new(FacingDirection.Up, 0, -2), new(FacingDirection.Up, 0, 0), new(FacingDirection.Up, 0, 0)],
    ];

    private static readonly HeadPose[][] PairedCut =
    [
        [new(FacingDirection.Down, 0, -1), new(FacingDirection.Down, 0, 1), new(FacingDirection.Down, 0, 2), new(FacingDirection.Down, 0, 1), new(FacingDirection.Down, 0, 0)],
        [new(FacingDirection.Left, 1, 0), new(FacingDirection.Left, -1, 0), new(FacingDirection.Left, -3, 0), new(FacingDirection.Left, -2, 0), new(FacingDirection.Left, 0, 0)],
        [new(FacingDirection.Right, -1, 0), new(FacingDirection.Right, 1, 0), new(FacingDirection.Right, 3, 0), new(FacingDirection.Right, 2, 0), new(FacingDirection.Right, 0, 0)],
        [new(FacingDirection.Up, 0, 1), new(FacingDirection.Up, 0, -1), new(FacingDirection.Up, 0, -2), new(FacingDirection.Up, 0, -1), new(FacingDirection.Up, 0, 0)],
    ];

    private static readonly HeadPose[][] SwipeThrow =
    [
        [new(FacingDirection.Down, -1, -1), new(FacingDirection.Down, 1, 2), new(FacingDirection.Down, 1, 2), new(FacingDirection.Down, 1, 1), new(FacingDirection.Down, 0, 1), new(FacingDirection.Down, 0, 0), new(FacingDirection.Down, 0, 0)],
        [new(FacingDirection.Left, 1, 0), new(FacingDirection.Left, -3, 1), new(FacingDirection.Left, -2, 1), new(FacingDirection.Left, -2, 0), new(FacingDirection.Left, -1, 0), new(FacingDirection.Left, 0, 0), new(FacingDirection.Left, 0, 0)],
        [new(FacingDirection.Right, -1, 0), new(FacingDirection.Right, 3, 1), new(FacingDirection.Right, 2, 1), new(FacingDirection.Right, 2, 0), new(FacingDirection.Right, 1, 0), new(FacingDirection.Right, 0, 0), new(FacingDirection.Right, 0, 0)],
        [new(FacingDirection.Up, 1, 1), new(FacingDirection.Up, -1, -2), new(FacingDirection.Up, -1, -2), new(FacingDirection.Up, -1, -1), new(FacingDirection.Up, 0, -1), new(FacingDirection.Up, 0, 0), new(FacingDirection.Up, 0, 0)],
    ];

    private static readonly HeadPose[][] Slam =
    [
        [new(FacingDirection.Down, -1, -1), new(FacingDirection.Down, 0, -2), new(FacingDirection.Down, 0, 2), new(FacingDirection.Down, 0, 2), new(FacingDirection.Down, 0, 1), new(FacingDirection.Down, 0, 0), new(FacingDirection.Down, 0, 0)],
        [new(FacingDirection.Left, 1, 0), new(FacingDirection.Left, 1, -1), new(FacingDirection.Left, -3, 2), new(FacingDirection.Left, -2, 2), new(FacingDirection.Left, -1, 1), new(FacingDirection.Left, 0, 0), new(FacingDirection.Left, 0, 0)],
        [new(FacingDirection.Right, -1, 0), new(FacingDirection.Right, -1, -1), new(FacingDirection.Right, 3, 2), new(FacingDirection.Right, 2, 2), new(FacingDirection.Right, 1, 1), new(FacingDirection.Right, 0, 0), new(FacingDirection.Right, 0, 0)],
        [new(FacingDirection.Up, 1, 1), new(FacingDirection.Up, 0, -1), new(FacingDirection.Up, 0, -2), new(FacingDirection.Up, 0, -2), new(FacingDirection.Up, 0, -1), new(FacingDirection.Up, 0, 0), new(FacingDirection.Up, 0, 0)],
    ];

    private static readonly HeadPose[][] BackstepShot =
    [
        [new(FacingDirection.Down, 0, 3), new(FacingDirection.Down, 0, 4), new(FacingDirection.Down, 0, 2), new(FacingDirection.Down, 0, -1), new(FacingDirection.Down, 0, -1), new(FacingDirection.Down, 0, 1)],
        [new(FacingDirection.Left, 0, 3), new(FacingDirection.Left, 2, 4), new(FacingDirection.Left, 1, 2), new(FacingDirection.Left, 2, 0), new(FacingDirection.Left, 1, 0), new(FacingDirection.Left, 0, 1)],
        [new(FacingDirection.Right, 0, 3), new(FacingDirection.Right, -2, 4), new(FacingDirection.Right, -1, 2), new(FacingDirection.Right, -2, 0), new(FacingDirection.Right, -1, 0), new(FacingDirection.Right, 0, 1)],
        [new(FacingDirection.Up, 0, 3), new(FacingDirection.Up, 0, 4), new(FacingDirection.Up, 0, 2), new(FacingDirection.Up, 0, 1), new(FacingDirection.Up, 0, 1), new(FacingDirection.Up, 0, 1)],
    ];

    private static readonly HeadPose[][] Whirlwind =
    [
        [
            new(FacingDirection.Down, 0, 1), new(FacingDirection.Left, 0, 0), new(FacingDirection.Up, 0, 1), new(FacingDirection.Up, 0, 0), new(FacingDirection.Up, 0, 1),
            new(FacingDirection.Right, 0, 0), new(FacingDirection.Down, 0, 1), new(FacingDirection.Down, 0, 0), new(FacingDirection.Down, 0, 1), new(FacingDirection.Down, 0, 0),
        ],
        [
            new(FacingDirection.Left, 0, 0), new(FacingDirection.Up, 0, 1), new(FacingDirection.Up, 0, 0), new(FacingDirection.Up, 0, 1), new(FacingDirection.Right, 0, 0),
            new(FacingDirection.Down, 0, 1), new(FacingDirection.Down, 0, 0), new(FacingDirection.Down, 0, 1), new(FacingDirection.Left, 0, 0), new(FacingDirection.Left, 0, 0),
        ],
        [
            new(FacingDirection.Right, 0, 0), new(FacingDirection.Up, 0, 1), new(FacingDirection.Up, 0, 0), new(FacingDirection.Up, 0, 1), new(FacingDirection.Left, 0, 0),
            new(FacingDirection.Down, 0, 1), new(FacingDirection.Down, 0, 0), new(FacingDirection.Down, 0, 1), new(FacingDirection.Right, 0, 0), new(FacingDirection.Right, 0, 0),
        ],
        [
            new(FacingDirection.Up, 0, 1), new(FacingDirection.Right, 0, 0), new(FacingDirection.Down, 0, 1), new(FacingDirection.Down, 0, 0), new(FacingDirection.Down, 0, 1),
            new(FacingDirection.Left, 0, 0), new(FacingDirection.Up, 0, 1), new(FacingDirection.Up, 0, 0), new(FacingDirection.Up, 0, 1), new(FacingDirection.Up, 0, 0),
        ],
    ];

    /// <summary>
    /// Resolves the overlay facing and local pixel offset for <paramref name="animationName"/> at <paramref name="frame"/>.
    /// </summary>
    public static HeadPose Resolve(
        string? animationName,
        int frame,
        WeaponKind weaponKind,
        FacingDirection fallbackFacing)
    {
        if (!TryParseAnimation(animationName, out string prefix, out FacingDirection animFacing))
        {
            return new HeadPose(fallbackFacing, 0, 0);
        }

        HeadPose[]? track = prefix switch
        {
            AnimationNames.Idle => null,
            AnimationNames.Walk => animFacing switch
            {
                FacingDirection.Down => WalkOffsetsDown,
                FacingDirection.Left => WalkOffsetsLeft,
                FacingDirection.Right => WalkOffsetsRight,
                FacingDirection.Up => WalkOffsetsUp,
                _ => null,
            },
            AnimationNames.Attack => ResolveAttackTrack(weaponKind, animFacing),
            AnimationNames.Thrust or AnimationNames.OffhandThrust => Thrust[(int)animFacing],
            AnimationNames.PairedCut => PairedCut[(int)animFacing],
            AnimationNames.SwipeThrow => SwipeThrow[(int)animFacing],
            AnimationNames.OverheadSlam or AnimationNames.GroundSlam => Slam[(int)animFacing],
            AnimationNames.BackstepShot => BackstepShot[(int)animFacing],
            AnimationNames.Whirlwind => Whirlwind[(int)animFacing],
            _ => null,
        };

        if (track is null || track.Length == 0)
        {
            return new HeadPose(animFacing, 0, 0);
        }

        int clamped = Math.Clamp(frame, 0, track.Length - 1);
        return track[clamped];
    }

    private static HeadPose[] ResolveAttackTrack(WeaponKind weaponKind, FacingDirection facing) => weaponKind switch
    {
        WeaponKind.Crossbow => XbowShot[(int)facing],
        WeaponKind.Greatsword => HeavySlash2H[(int)facing],
        _ => Slash1H[(int)facing],
    };

    private static bool TryParseAnimation(string? animationName, out string prefix, out FacingDirection facing)
    {
        prefix = string.Empty;
        facing = FacingDirection.Down;
        if (string.IsNullOrEmpty(animationName))
        {
            return false;
        }

        int sep = animationName.LastIndexOf('_');
        if (sep <= 0 || sep >= animationName.Length - 1)
        {
            return false;
        }

        string suffix = animationName[(sep + 1)..];
        facing = suffix switch
        {
            "down" => FacingDirection.Down,
            "left" => FacingDirection.Left,
            "right" => FacingDirection.Right,
            "up" => FacingDirection.Up,
            _ => (FacingDirection)(-1),
        };
        if (!Enum.IsDefined(facing))
        {
            return false;
        }

        prefix = animationName[..sep];
        return true;
    }
}
