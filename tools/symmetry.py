"""Programmatic symmetry and bounding-box checks for 4-row directional sprite sheets."""

from collections.abc import Iterable
from PIL import Image


def _opaque_bbox(cell: Image.Image, alpha_threshold: int) -> tuple[int, int, int, int] | None:
    """Return inclusive (x0, y0, x1, y1) bounding box of opaque body pixels in cell."""
    w, h = cell.size
    px = cell.load()
    xs: list[int] = []
    ys: list[int] = []
    for y in range(h):
        for x in range(w):
            if px[x, y][3] >= alpha_threshold:
                xs.append(x)
                ys.append(y)
    if not xs:
        return None
    return (min(xs), min(ys), max(xs), max(ys))


def _bbox_size(bbox: tuple[int, int, int, int]) -> tuple[int, int]:
    return (bbox[2] - bbox[0] + 1, bbox[3] - bbox[1] + 1)


def _mirror_x_span(x0: int, x1: int, cell_width: int) -> tuple[int, int]:
    return (cell_width - 1 - x1, cell_width - 1 - x0)


def _check_horizontal_pair(
    col: int,
    left_cell: Image.Image,
    right_cell: Image.Image,
    left_box: tuple[int, int, int, int],
    right_box: tuple[int, int, int, int],
    cell_width: int,
    require_exact_lr_pixels: bool,
) -> list[str]:
    violations: list[str] = []
    l_size = _bbox_size(left_box)
    r_size = _bbox_size(right_box)
    if l_size != r_size:
        violations.append(
            f"col {col}: left size {l_size} != right size {r_size} "
            f"(left={left_box}, right={right_box})"
        )

    expected_rx0, expected_rx1 = _mirror_x_span(left_box[0], left_box[2], cell_width)
    expected_right = (expected_rx0, left_box[1], expected_rx1, left_box[3])
    if right_box != expected_right:
        violations.append(
            f"col {col}: right bbox {right_box} != mirrored left {expected_right}"
        )

    if require_exact_lr_pixels:
        mirrored = left_cell.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        if mirrored.tobytes() != right_cell.tobytes():
            violations.append(
                f"col {col}: right cell pixels do not match horizontally flipped left cell"
            )

    return violations


def _check_vertical_pair(
    col: int,
    down_box: tuple[int, int, int, int],
    up_box: tuple[int, int, int, int],
    cell_width: int,
    require_exact_du_bounds: bool,
    allow_mirrored_du_x: bool,
    require_exact_du_y: bool,
) -> list[str]:
    violations: list[str] = []
    d_size = _bbox_size(down_box)
    u_size = _bbox_size(up_box)
    if d_size != u_size:
        violations.append(
            f"col {col}: down size {d_size} != up size {u_size} "
            f"(down={down_box}, up={up_box})"
        )

    if require_exact_du_y and (down_box[1], down_box[3]) != (up_box[1], up_box[3]):
        violations.append(
            f"col {col}: down vertical span ({down_box[1]}..{down_box[3]}) != "
            f"up vertical span ({up_box[1]}..{up_box[3]})"
        )

    if require_exact_du_bounds:
        dx = (down_box[0], down_box[2])
        ux = (up_box[0], up_box[2])
        if allow_mirrored_du_x:
            mirrored_dx = _mirror_x_span(down_box[0], down_box[2], cell_width)
            if ux not in (dx, mirrored_dx):
                violations.append(
                    f"col {col}: up X span {ux} matches neither down {dx} nor mirrored {mirrored_dx}"
                )
        elif ux != dx:
            violations.append(
                f"col {col}: down X span {dx} != up X span {ux}"
            )

    return violations


def validate_mirrored_poses(
    atlas: Image.Image,
    cell_width: int,
    cell_height: int,
    *,
    alpha_threshold: int = 200,
    require_exact_lr_pixels: bool = True,
    require_exact_du_bounds: bool = True,
    allow_mirrored_du_x: bool = False,
    require_uniform_y_across_all_views: bool = False,
    du_cols: Iterable[int] | None = None,
    exact_du_y_cols: Iterable[int] | None = None,
) -> None:
    """Validate that a 4-row (down, left, right, up) atlas preserves mirrored pose symmetry."""
    if atlas.width <= 0 or atlas.width % cell_width != 0:
        raise ValueError(
            f"Atlas width {atlas.width} must be a positive multiple of cell_width {cell_width}."
        )
    if atlas.height != 4 * cell_height:
        raise ValueError(
            f"Atlas height {atlas.height} must equal 4 * cell_height ({4 * cell_height})."
        )

    cols = atlas.width // cell_width
    checked_du_cols = set(range(cols)) if du_cols is None else set(du_cols)
    checked_du_y_cols = set(checked_du_cols) if exact_du_y_cols is None else set(exact_du_y_cols)
    rgba = atlas.convert("RGBA")
    row_names = ("down", "left", "right", "up")
    violations: list[str] = []

    for col in range(cols):
        cells = [
            rgba.crop((col * cell_width, row * cell_height, (col + 1) * cell_width, (row + 1) * cell_height))
            for row in range(4)
        ]
        boxes = [_opaque_bbox(cell, alpha_threshold) for cell in cells]

        empty_rows = [row_names[row] for row, box in enumerate(boxes) if box is None]
        if empty_rows:
            violations.append(f"col {col}: empty cell(s) in row(s) {', '.join(empty_rows)}")
            continue

        down_box, left_box, right_box, up_box = (box for box in boxes if box is not None)
        violations.extend(
            _check_horizontal_pair(
                col,
                cells[1],
                cells[2],
                left_box,
                right_box,
                cell_width,
                require_exact_lr_pixels,
            )
        )
        if col in checked_du_cols:
            violations.extend(
                _check_vertical_pair(
                    col,
                    down_box,
                    up_box,
                    cell_width,
                    require_exact_du_bounds,
                    allow_mirrored_du_x,
                    col in checked_du_y_cols,
                )
            )

        if require_uniform_y_across_all_views:
            y_spans = {name: (box[1], box[3]) for name, box in zip(row_names, (down_box, left_box, right_box, up_box))}
            if len(set(y_spans.values())) > 1:
                summary = ", ".join(f"{name}={span}" for name, span in y_spans.items())
                violations.append(f"col {col}: vertical spans differ across views ({summary})")

    if violations:
        raise ValueError("Mirrored pose symmetry check failed:\n  - " + "\n  - ".join(violations))
