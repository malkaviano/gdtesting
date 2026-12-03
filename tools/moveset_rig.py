"""Composable 1H weapon registry, moveset specifications, and Godot SpriteFrames writers."""

from collections.abc import Callable, Sequence
from dataclasses import dataclass
from functools import partial
from io import BytesIO
from pathlib import Path
import re
from PIL import Image, ImageDraw

from canvas import Canvas
import character_parts as cp
from palette import PAL, T, WEAPON_SKINS
from symmetry import validate_mirrored_poses
from weapons import (
    draw_1h_axe,
    draw_1h_longsword,
    draw_1h_mace,
    draw_2h_greatsword,
    draw_2h_warhammer,
    draw_dagger,
    draw_shortsword,
    draw_thrown_dagger,
    greatsword_rear_hand,
)

PROJECT_ROOT = Path(__file__).resolve().parent.parent
SPRITES_DIR = PROJECT_ROOT / "assets" / "sprites"


@dataclass(frozen=True)
class GuardedBlade:
    """Bind a weapon renderer to the grip orientations used at guard or idle."""

    renderer: Callable
    front: str
    back: str
    near_side: str
    far_side: str

    def draw(self, canvas: Canvas, view: str, hand: tuple[int, int]):
        self.renderer(canvas, *hand, view)


@dataclass(frozen=True)
class WeaponArt:
    """Registered 1H weapon model that can be bound cleanly into any moveset."""

    name: str
    default_skin: str
    renderer: Callable
    guard_views: tuple[str, str, str, str] = ("down_right", "down_left", "shallow_down_left", "shallow_down_left")
    back_renderer: Callable | None = None

    def bind(self, skin_name: str | None = None, *, back_view: bool = False) -> "BoundWeapon":
        resolved_skin = skin_name or self.default_skin
        skin = WEAPON_SKINS[resolved_skin]
        renderer = self.back_renderer if back_view and self.back_renderer else self.renderer
        draw = partial(renderer, skin=skin, draw_grip_over_hand=True)
        guarded = GuardedBlade(draw, *self.guard_views)
        return BoundWeapon(art=self, skin_name=resolved_skin, skin=skin, draw=draw, guarded=guarded)


@dataclass(frozen=True)
class BoundWeapon:
    """Concrete weapon renderer + palette injected into a moveset builder."""

    art: WeaponArt
    skin_name: str
    skin: dict
    draw: Callable
    guarded: GuardedBlade

    @property
    def name(self) -> str:
        return self.art.name

    def __call__(self, canvas: Canvas, hand_x: int, hand_y: int, orientation: str):
        self.draw(canvas, hand_x, hand_y, orientation)


@dataclass(frozen=True)
class MovesetSpec:
    """Declarative sheet layout and frame renderer for a composable 1H moveset."""

    name: str
    columns: int
    requires_offhand: bool
    render_frame: Callable
    preview_columns: Sequence[int]
    animation_name: str | None = None
    fps: float | None = None
    frame_durations: tuple[float, ...] = ()


LONGSWORD = WeaponArt("longsword", "steel_longsword_1h", draw_1h_longsword)
SHORTSWORD = WeaponArt("shortsword", "steel_shortsword_1h", draw_shortsword)
DAGGER = WeaponArt("dagger", "bronze_hilt_dagger", draw_dagger, ("up_right", "up_left", "up_left", "up_left"))
MACE = WeaponArt("mace", "iron_mace_1h", draw_1h_mace)
AXE = WeaponArt("axe", "steel_axe_1h", draw_1h_axe, back_renderer=partial(draw_1h_axe, back_view=True))
WEAPONS = {item.name: item for item in (LONGSWORD, SHORTSWORD, DAGGER, MACE, AXE)}


@dataclass(frozen=True)
class WeaponArt2H:
    """Registered 2H weapon model that can be bound cleanly into any 2H clip."""

    name: str
    default_skin: str
    renderer: Callable
    rear_hand_fn: Callable = greatsword_rear_hand

    def bind(self, skin_name: str | None = None) -> "BoundWeapon2H":
        resolved_skin = skin_name or self.default_skin
        skin = WEAPON_SKINS[resolved_skin]
        draw = partial(self.renderer, skin=skin, draw_grip=True)
        return BoundWeapon2H(art=self, skin_name=resolved_skin, skin=skin, draw=draw, rear_hand_fn=self.rear_hand_fn)


@dataclass(frozen=True)
class BoundWeapon2H:
    """Concrete 2H weapon renderer + palette + rear-hand grip geometry."""

    art: WeaponArt2H
    skin_name: str
    skin: dict
    draw: Callable
    rear_hand_fn: Callable

    @property
    def name(self) -> str:
        return self.art.name

    def rear_hand(self, lead_x: int, lead_y: int, orientation: str) -> tuple[int, int]:
        return self.rear_hand_fn(lead_x, lead_y, orientation)

    def __call__(self, canvas: Canvas, lead_x: int, lead_y: int, orientation: str, draw_grip: bool = True):
        # draw partial already binds skin and draw_grip=True unless overridden cleanly via renderer
        if draw_grip:
            self.draw(canvas, lead_x, lead_y, orientation)
        else:
            self.art.renderer(canvas, lead_x, lead_y, orientation, self.skin, draw_grip=False)


GREATSWORD_2H = WeaponArt2H("greatsword", "steel_greatsword_2h", draw_2h_greatsword)
WARHAMMER_2H = WeaponArt2H("warhammer", "iron_warhammer_2h", draw_2h_warhammer)
WEAPONS_2H = {item.name: item for item in (GREATSWORD_2H, WARHAMMER_2H)}


def stamp_2h_hand(c: Canvas, hx: int, hy: int, tone: str = "hi"):
    """Stamp a crisp 2x2 outlined hand over a 2H hilt so both hands read clearly."""
    hx, hy = int(hx), int(hy)
    h_hi = PAL["skin_hi"] if tone == "hi" else PAL["skin_mid"]
    h_shd = PAL["skin_mid"] if tone == "hi" else PAL["skin_shd"]
    c.hline(hx, hx + 1, hy - 1, PAL["out_skin"])
    c.hline(hx, hx + 1, hy + 2, PAL["out_skin"])
    c.vline(hx - 1, hy, hy + 1, PAL["out_skin"])
    c.vline(hx + 2, hy, hy + 1, PAL["out_skin"])
    c.p(hx, hy, h_hi)
    c.p(hx + 1, hy, h_hi)
    c.p(hx, hy + 1, h_shd)
    c.p(hx + 1, hy + 1, h_shd)


def draw_2h_weapon_and_hands(
    c: Canvas,
    lead_xy: tuple[int, int],
    orientation: str,
    weapon: BoundWeapon2H,
    lead_tone: str = "hi",
    rear_tone: str = "hi",
    draw_hands: bool = True,
):
    """Draw a bound 2H weapon and stamp both lead and rear hands along its hilt."""
    lx, ly = lead_xy
    rx, ry = weapon.rear_hand(lx, ly, orientation)
    weapon(c, lx, ly, orientation, draw_grip=True)
    if draw_hands:
        stamp_2h_hand(c, rx, ry, tone=rear_tone)
        stamp_2h_hand(c, lx, ly, tone=lead_tone)
    return (lx, ly), (rx, ry)


def draw_up_left_shoulder_tucked(c: Canvas, dx: int = 0, dy: int = 0, raised: bool = False):
    """In back view, draw the left shoulder reaching inward toward the 2H hilt."""
    x0 = dx
    yt = 15 + dy
    if raised:
        c.p(x0 + 8, yt + 1, PAL["out_cloth"])
        c.p(x0 + 9, yt + 1, PAL["out_cloth"])
        c.p(x0 + 9, yt + 2, PAL["tunic_mid"])
        c.p(x0 + 8, yt + 2, PAL["tunic_shd"])
        c.p(x0 + 7, yt + 2, PAL["out_cloth"])
        c.p(x0 + 9, yt + 3, PAL["tunic_shd"])
        c.p(x0 + 8, yt + 3, PAL["out_cloth"])
    else:
        c.vline(x0 + 8, yt + 2, yt + 4, PAL["out_cloth"])
        c.rect(x0 + 9, yt + 2, x0 + 10, yt + 4, PAL["tunic_mid"])
        c.p(x0 + 10, yt + 3, PAL["tunic_shd"])
        c.p(x0 + 9, yt + 5, PAL["out_cloth"])


def write_png_checked(atlas: Image.Image, atlas_path: Path, replace: bool = False) -> Path:
    """Save an atlas PNG safely unless identical content already exists."""
    atlas_path.parent.mkdir(parents=True, exist_ok=True)
    png = BytesIO()
    atlas.save(png, format="PNG")
    data = png.getvalue()
    if atlas_path.exists() and atlas_path.read_bytes() == data:
        print(f"Up to date: {atlas_path}")
        return atlas_path

    try:
        with atlas_path.open("wb" if replace else "xb") as output:
            output.write(data)
    except FileExistsError:
        raise FileExistsError(
            f"{atlas_path} already exists with different content. "
            "Use --out-dir for an experiment or --replace to update it."
        ) from None

    print(f"Saved {atlas_path} ({atlas.size}, {atlas.mode})")
    return atlas_path


def render_moveset_atlas(
    spec: MovesetSpec,
    main: BoundWeapon,
    offhand: object | None = None,
    raw_renderer: Callable | None = None,
    validate_mirror: bool = False,
) -> Image.Image:
    """Render a 4-row 64x64 spritesheet by injecting main/offhand weapons into a moveset."""
    if spec.requires_offhand and offhand is None:
        raise ValueError(f"Moveset '{spec.name}' requires an off-hand item or weapon.")

    renderer = raw_renderer or spec.render_frame
    atlas = Image.new("RGBA", (spec.columns * 64, 4 * 64), T)
    for row, direction in enumerate(("down", "left", "right", "up")):
        row_main, row_offhand = main, offhand
        if direction == "up":
            if isinstance(main, BoundWeapon) and main.art.back_renderer:
                row_main = main.art.bind(main.skin_name, back_view=True)
            if isinstance(offhand, BoundWeapon) and offhand.art.back_renderer:
                row_offhand = offhand.art.bind(offhand.skin_name, back_view=True)
        for col in range(spec.columns):
            frame = renderer(direction, col, row_main, row_offhand)
            bounds = frame.getbbox()
            if bounds is None or min(bounds[:2]) == 0 or max(bounds[2:]) == 64:
                raise ValueError(f"Empty or clipped {direction} pose in {spec.name} column {col}")
            atlas.paste(frame, (col * 64, row * 64))

    if validate_mirror:
        _validate_weapon_symmetry(atlas, main, range(4))

    return atlas


def _validate_weapon_symmetry(atlas, main, locomotion_columns):
    # A single-edged head changes the silhouette between front and back views.
    if isinstance(main, BoundWeapon) and main.art.back_renderer:
        locomotion_columns = ()
    validate_mirrored_poses(atlas, 64, 64, allow_mirrored_du_x=True, du_cols=locomotion_columns)


def save_diagnostic_previews(atlas: Image.Image, atlas_path: Path, preview_dir: Path, attack_columns: Sequence[int]):
    """Write 3x full-sheet and 5x zoomed attack-strip previews outside the project root."""
    out = preview_dir / atlas_path.stem
    out.mkdir(parents=True, exist_ok=True)

    scale = 3
    pw, ph = atlas.width * scale, atlas.height * scale
    full = Image.new("RGBA", (pw, ph), (34, 38, 50, 255))
    draw = ImageDraw.Draw(full)
    tile = 16 * scale // 2
    for gy in range(0, ph, tile):
        for gx in range(0, pw, tile):
            if ((gx // tile) + (gy // tile)) % 2 == 1:
                draw.rectangle([gx, gy, gx + tile - 1, gy + tile - 1], fill=(42, 47, 62, 255))

    full.alpha_composite(atlas.resize((pw, ph), Image.Resampling.NEAREST))
    for col in range(1, atlas.width // 64):
        x = col * 64 * scale
        draw.line([(x, 0), (x, ph)], fill=(255, 255, 255, 75), width=2)
    for row in range(4):
        y = row * 64 * scale
        if row > 0:
            draw.line([(0, y), (pw, y)], fill=(255, 255, 255, 75), width=2)
        by = (row * 64 + 46) * scale
        draw.line([(0, by), (pw, by)], fill=(255, 200, 80, 75), width=1)
    full.save(out / f"{atlas_path.stem}_full_3x.png")

    z = 5
    cols = list(attack_columns)
    aw, ah = len(cols) * 64 * z, 4 * 64 * z
    atk = Image.new("RGBA", (aw, ah), (34, 38, 50, 255))
    adraw = ImageDraw.Draw(atk)
    ztile = 16 * z // 2
    for gy in range(0, ah, ztile):
        for gx in range(0, aw, ztile):
            if ((gx // ztile) + (gy // ztile)) % 2 == 1:
                adraw.rectangle([gx, gy, gx + ztile - 1, gy + ztile - 1], fill=(42, 47, 62, 255))

    for ri in range(4):
        for ci, src_col in enumerate(cols):
            cell = atlas.crop((src_col * 64, ri * 64, (src_col + 1) * 64, (ri + 1) * 64))
            atk.alpha_composite(cell.resize((64 * z, 64 * z), Image.Resampling.NEAREST), (ci * 64 * z, ri * 64 * z))

    for ci in range(1, len(cols)):
        adraw.line([(ci * 64 * z, 0), (ci * 64 * z, ah)], fill=(255, 255, 255, 80), width=2)
    for ri in range(4):
        if ri > 0:
            adraw.line([(0, ri * 64 * z), (aw, ri * 64 * z)], fill=(255, 255, 255, 80), width=2)
        by = (ri * 64 + 46) * z
        adraw.line([(0, by), (aw, by)], fill=(255, 200, 80, 90), width=1)
    atk.save(out / f"{atlas_path.stem}_moves_5x.png")


def _extract_existing_header_uid(path: Path) -> str | None:
    if not path.exists():
        return None
    first_line = path.read_text().splitlines()[0]
    match = re.search(r'uid="(uid://[^"]+)"', first_line)
    return match.group(1) if match else None


def write_loadout_sprite_frames(
    frames_path: Path,
    base_png_name: str,
    offhand_is_weapon: bool,
    extra_movesets: Sequence[tuple[MovesetSpec, str]] = (),
):
    """Write a Godot 4 SpriteFrames .tres combining the base 13x4 sheet and optional secondary moveset sheets."""
    directions = ("down", "left", "right", "up")
    existing_uid = _extract_existing_header_uid(frames_path)
    header = f'[gd_resource type="SpriteFrames" format=3 uid="{existing_uid}"]' if existing_uid else '[gd_resource type="SpriteFrames" format=3]'

    lines = [
        header,
        "",
        f'[ext_resource type="Texture2D" path="res://assets/sprites/{base_png_name}" id="1_atlas"]',
    ]

    extra_ids: list[tuple[MovesetSpec, str, str]] = []
    for spec, png_name in extra_movesets:
        if spec.animation_name is None:
            continue
        ext_id = f"{spec.name}_atlas"
        extra_ids.append((spec, png_name, ext_id))
        lines.append(f'[ext_resource type="Texture2D" path="res://assets/sprites/{png_name}" id="{ext_id}"]')

    lines.append("")

    for spec, _png_name, ext_id in extra_ids:
        for row, direction in enumerate(directions):
            for col in range(spec.columns):
                lines.append(f'[sub_resource type="AtlasTexture" id="{spec.name}_{direction}_{col}"]')
                lines.append(f'atlas = ExtResource("{ext_id}")')
                lines.append(f"region = Rect2({col * 64}, {row * 64}, 64, 64)")
                lines.append("")

    for row, direction in enumerate(directions):
        for col in range(13):
            lines.append(f'[sub_resource type="AtlasTexture" id="AtlasTexture_{direction}_{col}"]')
            lines.append('atlas = ExtResource("1_atlas")')
            lines.append(f"region = Rect2({col * 64}, {row * 64}, 64, 64)")
            lines.append("")

    def entry(tex_id: str, duration: float = 1.0) -> str:
        return f'{{"duration": {duration}, "texture": SubResource("{tex_id}")}}'

    anims: list[str] = []

    # Optional secondary movesets first (mirrors existing SpriteFrames ordering cleanly)
    for spec, _png_name, _ext_id in extra_ids:
        assert spec.animation_name is not None and spec.fps is not None
        durations = spec.frame_durations or tuple(1.0 for _ in range(spec.columns))
        for direction in directions:
            frames = ", ".join(entry(f"{spec.name}_{direction}_{c}", durations[c]) for c in range(spec.columns))
            anims.append(
                "{\n"
                f'"frames": [{frames}],\n'
                '"loop": false,\n'
                f'"name": &"{spec.animation_name}_{direction}",\n'
                f'"speed": {spec.fps}\n'
                "}"
            )

    attack_durations = (1.1, 0.7, 0.9, 0.8, 0.9)
    for direction in directions:
        frames = ", ".join(entry(f"AtlasTexture_{direction}_{4 + i}", attack_durations[i]) for i in range(5))
        anims.append(
            "{\n"
            f'"frames": [{frames}],\n'
            '"loop": false,\n'
            f'"name": &"attack_{direction}",\n'
            '"speed": 12.0\n'
            "}"
        )

    for direction in directions:
        anims.append(
            "{\n"
            f'"frames": [{entry(f"AtlasTexture_{direction}_0")}],\n'
            '"loop": true,\n'
            f'"name": &"idle_{direction}",\n'
            '"speed": 5.0\n'
            "}"
        )

    thrust_name = "offhand_thrust" if offhand_is_weapon else "thrust"
    thrust_fps = 25.0 if offhand_is_weapon else 20.0
    thrust_poses = ((9, 1.0), (10, 1.0), (11, 2.0), (12, 1.0), (8, 1.0))
    for direction in directions:
        frames = ", ".join(entry(f"AtlasTexture_{direction}_{col}", dur) for col, dur in thrust_poses)
        anims.append(
            "{\n"
            f'"frames": [{frames}],\n'
            '"loop": false,\n'
            f'"name": &"{thrust_name}_{direction}",\n'
            f'"speed": {thrust_fps}\n'
            "}"
        )

    for direction in directions:
        frames = ", ".join(entry(f"AtlasTexture_{direction}_{col}") for col in (1, 2, 3, 0))
        anims.append(
            "{\n"
            f'"frames": [{frames}],\n'
            '"loop": true,\n'
            f'"name": &"walk_{direction}",\n'
            '"speed": 8.0\n'
            "}"
        )

    lines.append("[resource]")
    lines.append("animations = [" + ", ".join(anims) + "]")
    lines.append("")
    frames_path.write_text("\n".join(lines))
    print(f"Saved {frames_path}")


def generate_thrown_dagger_assets(
    out_dir: Path = SPRITES_DIR,
    skin_name: str = "bronze_hilt_dagger",
    replace: bool = False,
    preview_dir: Path | None = None,
) -> Path:
    """Generate the 64x16 4-direction thrown dagger projectile strip and matching SpriteFrames."""
    directions = ("down", "left", "right", "up")
    skin = WEAPON_SKINS[skin_name]
    strip = Image.new("RGBA", (64, 16), T)
    for idx, direction in enumerate(directions):
        cell = Canvas(16, 16, ox=0, oy=0)
        draw_thrown_dagger(cell, 8, 8, direction, skin)
        bounds = cell.img.getbbox()
        if bounds is None or min(bounds[:2]) == 0 or max(bounds[2:]) == 16:
            raise ValueError(f"Empty or clipped thrown dagger cell for direction '{direction}'")
        strip.paste(cell.img, (idx * 16, 0))

    png_path = out_dir / "dagger_16x16.png"
    write_png_checked(strip, png_path, replace=replace)

    frames_path = out_dir / "dagger_frames.tres"
    existing_uid = _extract_existing_header_uid(frames_path)
    header = f'[gd_resource type="SpriteFrames" format=3 uid="{existing_uid}"]' if existing_uid else '[gd_resource type="SpriteFrames" format=3]'
    lines = [
        header,
        "",
        '[ext_resource type="Texture2D" path="res://assets/sprites/dagger_16x16.png" id="1_dagger"]',
        "",
    ]
    for idx, direction in enumerate(directions):
        lines.append(f'[sub_resource type="AtlasTexture" id="AtlasTexture_{direction}"]')
        lines.append('atlas = ExtResource("1_dagger")')
        lines.append(f"region = Rect2({idx * 16}, 0, 16, 16)")
        lines.append("")

    anims = [
        "{\n"
        f'"frames": [{{"duration": 1.0, "texture": SubResource("AtlasTexture_{direction}")}}],\n'
        '"loop": true,\n'
        f'"name": &"dagger_{direction}",\n'
        '"speed": 5.0\n'
        "}"
        for direction in directions
    ]
    lines.append("[resource]")
    lines.append("animations = [" + ", ".join(anims) + "]")
    lines.append("")
    frames_path.write_text("\n".join(lines))
    print(f"Saved {frames_path}")

    if preview_dir is not None:
        p_out = preview_dir / "dagger_projectile"
        p_out.mkdir(parents=True, exist_ok=True)
        z = 5
        pw, ph = 64 * z, 16 * z
        preview = Image.new("RGBA", (pw, ph), (34, 38, 50, 255))
        draw = ImageDraw.Draw(preview)
        preview.alpha_composite(strip.resize((pw, ph), Image.Resampling.NEAREST))
        for i in range(1, 4):
            draw.line([(i * 16 * z, 0), (i * 16 * z, ph)], fill=(255, 255, 255, 80), width=1)
        preview.save(p_out / "dagger_16x16_5x.png")

    return png_path


def render_packed_clips_atlas(
    locomotion_spec: MovesetSpec,
    clip_specs: Sequence[MovesetSpec],
    main: BoundWeapon,
    offhand: object | None = None,
    validate_mirror: bool = False,
) -> Image.Image:
    """Render locomotion + selected attack clips sequentially into a single packed 4-row atlas."""
    for spec in clip_specs:
        if spec.requires_offhand and offhand is None:
            raise ValueError(f"Clip '{spec.name}' requires an off-hand item or weapon.")

    total_cols = locomotion_spec.columns + sum(spec.columns for spec in clip_specs)
    atlas = Image.new("RGBA", (total_cols * 64, 4 * 64), T)

    start_col = 0
    for spec in (locomotion_spec, *clip_specs):
        atlas.paste(render_moveset_atlas(spec, main, offhand), (start_col * 64, 0))
        start_col += spec.columns

    if validate_mirror:
        _validate_weapon_symmetry(atlas, main, range(locomotion_spec.columns))

    return atlas


def write_packed_sprite_frames(
    frames_path: Path,
    atlas_png_name: str,
    total_columns: int,
    clip_placements: Sequence[tuple[MovesetSpec, str, int]],
):
    """Write a Godot 4 SpriteFrames .tres referencing a single packed on-demand clip atlas."""
    directions = ("down", "left", "right", "up")
    existing_uid = _extract_existing_header_uid(frames_path)
    header = f'[gd_resource type="SpriteFrames" format=3 uid="{existing_uid}"]' if existing_uid else '[gd_resource type="SpriteFrames" format=3]'

    lines = [
        header,
        "",
        f'[ext_resource type="Texture2D" path="res://assets/sprites/{atlas_png_name}" id="1_atlas"]',
        "",
    ]

    for row, direction in enumerate(directions):
        for col in range(total_columns):
            lines.append(f'[sub_resource type="AtlasTexture" id="AtlasTexture_{direction}_{col}"]')
            lines.append('atlas = ExtResource("1_atlas")')
            lines.append(f"region = Rect2({col * 64}, {row * 64}, 64, 64)")
            lines.append("")

    def entry(tex_id: str, duration: float = 1.0) -> str:
        return f'{{"duration": {duration}, "texture": SubResource("{tex_id}")}}'

    anims: list[str] = []

    for direction in directions:
        anims.append(
            "{\n"
            f'"frames": [{entry(f"AtlasTexture_{direction}_0")}],\n'
            '"loop": true,\n'
            f'"name": &"idle_{direction}",\n'
            '"speed": 5.0\n'
            "}"
        )

    for direction in directions:
        frames = ", ".join(entry(f"AtlasTexture_{direction}_{col}") for col in (1, 2, 3, 0))
        anims.append(
            "{\n"
            f'"frames": [{frames}],\n'
            '"loop": true,\n'
            f'"name": &"walk_{direction}",\n'
            '"speed": 8.0\n'
            "}"
        )

    for spec, anim_name, start_col in clip_placements:
        assert spec.fps is not None
        durations = spec.frame_durations or tuple(1.0 for _ in range(spec.columns))
        for direction in directions:
            frames = ", ".join(entry(f"AtlasTexture_{direction}_{start_col + c}", durations[c]) for c in range(spec.columns))
            anims.append(
                "{\n"
                f'"frames": [{frames}],\n'
                '"loop": false,\n'
                f'"name": &"{anim_name}_{direction}",\n'
                f'"speed": {spec.fps}\n'
                "}"
            )

    lines.append("[resource]")
    lines.append("animations = [" + ", ".join(anims) + "]")
    lines.append("")
    frames_path.write_text("\n".join(lines))
    print(f"Saved {frames_path}")
