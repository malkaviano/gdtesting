#!/usr/bin/env python3
"""
12x4 (768x256) 64x64-cell RGBA spritesheet for the light-crossbow moveset.

Same rows as the 1H longsword sheet so the player can swap stances:
  Row 0 down, row 1 left, row 2 right (mirror of left), row 3 up.
  Cols 0-3 idle + walk. Cols 4-8 shoot: aim, fire/snap, vibrate, settle, re-cock.

  Cols 9-11 crouch, push back, and plant for the backstep shot.

The quarrel is not baked into the shot. It is a separate 16x16 sprite,
one cell per direction, written next to the character sheet. The point
leads each cell.

Foot pivot stays at local y=30 (canvas y=46), matching the sword sheet.
"""

import base64
from pathlib import Path

from PIL import Image, ImageDraw

from palette import T, PAL, WEAPON_SKINS
from canvas import Canvas
import character_parts as cp
from symmetry import validate_mirrored_poses
from weapons import draw_crossbow, draw_quarrel


DEFAULT_SKIN_NAME = "ash_crossbow"
PROJECT_ROOT = Path(__file__).resolve().parent.parent
SPRITES_DIR = PROJECT_ROOT / "assets" / "sprites"
ARTIFACT_SCRATCH = Path(
    "/home/malk/.gemini/antigravity/brain/acf49423-4b62-4063-b48c-2b58273de8be/scratch"
)

# Aim, fire/snap, recoil vibrate, empty settle, re-cock.
ATTACK_DURATIONS = (1.1, 0.7, 0.9, 0.9, 1.0)
ATTACK_SPEED = 12.0
SHEET_COLS = 12
BACKSTEP_POSES = ((3, "windup", 0), (4, "lunge", -1), (2, "follow", 1))
# Right-handed shoulder. The stock sits flush with that side of the torso.
# Front view: character's right is the viewer's left. Back view flips it.
DOWN_AX = 12
UP_AX = 19


def _walk_params(frame_idx):
    bob = -1 if frame_idx in (1, 3) else 0
    hair_bounce = 1 if frame_idx == 2 else (-1 if frame_idx == 1 else (1 if frame_idx == 3 else 0))
    hip_shift = -1 if frame_idx == 1 else (1 if frame_idx == 3 else 0)
    sway = -1 if frame_idx == 1 else (1 if frame_idx == 3 else 0)
    return bob, hair_bounce, hip_shift, sway


def _stamp_hand(c, hx, hy, tone="hi"):
    """2x2 fist used after the weapon so the grip reads on top of the stock."""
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


def _down_hold(c, ax, ay, bob, dx, state, bolt, stock_len=3):
    """Arms reach the stock. The hands stay underneath, covered by the bow."""
    # End the sleeves on the stock itself so the bow, drawn after, hides the wrists.
    left_grip = (ax - 2, ay + 2)
    right_grip = (ax, ay + 2)
    cp.draw_arm_to_hand(
        c, (dx + 8, 17 + bob), left_grip, is_front=True, skin_tone="hi", draw_hand=False
    )
    cp.draw_arm_to_hand(
        c, (dx + 21, 17 + bob), right_grip, is_front=True, skin_tone="hi", draw_hand=False
    )
    draw_crossbow(
        c, ax, ay, "down", SKIN, state=state, bolt=bolt, stock_len=stock_len
    )


def _left_hold(c, ax, ay, bob, dx, state, bolt):
    """Profile hold at chest height, below the chin. Rear hand sits forward of the butt."""
    trigger = (ax - 2, ay + 2)
    fore = (ax - 6, ay + 1)
    cp.draw_arm_to_hand(
        c, (dx + 15, 17 + bob), trigger, is_front=True, skin_tone="hi", outline_sleeve=False
    )
    draw_crossbow(c, ax, ay, "left", SKIN, state=state, bolt=bolt)
    _stamp_hand(c, trigger[0], trigger[1], "hi")
    _stamp_hand(c, fore[0], fore[1], "hi")


def make_down_frame(col):
    c = Canvas(64, 64, ox=16, oy=16)

    if col >= 9:
        pose = col - 9
        dip, stance, bounce = BACKSTEP_POSES[pose]
        cp.draw_shadow(c, wide=1)
        cp.draw_legs_down(c, stance)
        cp.draw_torso_down(c, dy=dip, hip_shift=-1)
        _down_hold(c, DOWN_AX, 17 + dip, dip, 0, "cocked", "nocked", stock_len=2)
        cp.draw_head_down(c, dy=dip, hair_bounce=bounce)
        return c.img

    if col < 4:
        bob, hair_bounce, hip_shift, sway = _walk_params(col)
        cp.draw_shadow(c, dx=0, dy=0, wide=1 if col in (1, 3) else 0)
        cp.draw_legs_down(c, col, dx=0, dy=0)
        cp.draw_torso_down(c, dx=0, dy=bob, hip_shift=hip_shift)
        _down_hold(c, DOWN_AX + sway, 17 + bob, bob, 0, "cocked", "nocked", stock_len=3)
        cp.draw_head_down(c, dx=0, dy=bob, hair_bounce=hair_bounce)
        return c.img

    if col == 4:
        # Aim / Brace: locked on target, string cocked, quarrel seated.
        dx, dy = 0, 0
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_down(c, "windup", dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=-1)
        _down_hold(c, DOWN_AX, 17, dy, dx, "cocked", "nocked", stock_len=2)
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 5:
        # Fire / Snap: crisp upward recoil, kinetic muzzle burst, string forward.
        dx, dy = 0, -1
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_down(c, "windup", dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=0)
        _down_hold(c, DOWN_AX, 16, dy, dx, "fired", "none", stock_len=2)
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=1)
        return c.img

    if col == 6:
        # Recoil Vibrate: string oscillating, fading air wisp.
        dx, dy = 0, -1
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_down(c, 0, dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=0)
        _down_hold(c, DOWN_AX, 17, dy, dx, "vibrate", "none", stock_len=3)
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=0)
        return c.img

    if col == 7:
        # Empty Settle: slack string, empty rail, neutral stance.
        cp.draw_shadow(c, dx=0, dy=0, wide=0)
        cp.draw_legs_down(c, 0, dx=0, dy=0)
        cp.draw_torso_down(c, dx=0, dy=0, hip_shift=0)
        _down_hold(c, DOWN_AX, 18, 0, 0, "slack", "none", stock_len=3)
        cp.draw_head_down(c, dx=0, dy=0, hair_bounce=0)
        return c.img

    # col == 8: Re-cock / Recovery: subtle 1px dip loading the next quarrel.
    dx, dy = 0, 1
    cp.draw_shadow(c, dx=dx, dy=0, wide=0)
    cp.draw_legs_down(c, 0, dx=dx, dy=0)
    cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=0)
    _down_hold(c, DOWN_AX, 19, dy, dx, "cocked", "nocked", stock_len=3)
    cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=-1)
    return c.img


def make_left_frame(col):
    c = Canvas(64, 64, ox=16, oy=16)

    if col >= 9:
        pose = col - 9
        dip, stance, bounce = BACKSTEP_POSES[pose]
        cp.draw_shadow(c, wide=1)
        lean = (0, 2, 1)[pose]
        cp.draw_legs_left(c, stance)
        cp.draw_torso_left(c, dx=lean, dy=dip)
        _left_hold(c, 15 + lean, 20 + dip, dip, lean, "cocked", "nocked")
        cp.draw_head_left(c, dx=lean, dy=dip, hair_bounce=bounce)
        return c.img

    if col < 4:
        bob, hair_bounce, _hip, sway = _walk_params(col)
        cp.draw_shadow(c, dx=0, dy=0, wide=1 if col in (1, 3) else 0)
        cp.draw_legs_left(c, col, dx=0, dy=0)
        cp.draw_torso_left(c, dx=0, dy=bob)
        _left_hold(c, 16 + sway, 21 + bob, bob, 0, "cocked", "nocked")
        cp.draw_head_left(c, dx=0, dy=bob, hair_bounce=hair_bounce)
        return c.img

    if col == 4:
        # Aim / Brace: leaning slightly forward into the shot.
        dx = -1
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_left(c, "windup", dx=dx, dy=0)
        cp.draw_torso_left(c, dx=dx, dy=0)
        _left_hold(c, 15, 20, 0, dx, "cocked", "nocked")
        cp.draw_head_left(c, dx=dx, dy=0, hair_bounce=-1)
        return c.img

    if col == 5:
        # Fire / Snap: sharp 3px backward recoil + kinetic muzzle burst.
        dx = 2
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_left(c, "windup", dx=dx, dy=0)
        cp.draw_torso_left(c, dx=dx, dy=0)
        _left_hold(c, 18, 20, 0, dx, "fired", "none")
        cp.draw_head_left(c, dx=dx, dy=0, hair_bounce=1)
        return c.img

    if col == 6:
        # Recoil Vibrate: easing forward from kickback while string vibrates.
        dx = 1
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_left(c, 0, dx=dx, dy=0)
        cp.draw_torso_left(c, dx=dx, dy=0)
        _left_hold(c, 17, 21, 0, dx, "vibrate", "none")
        cp.draw_head_left(c, dx=dx, dy=0, hair_bounce=0)
        return c.img

    if col == 7:
        # Empty Settle: slack bow, neutral posture.
        cp.draw_shadow(c, dx=0, dy=0, wide=0)
        cp.draw_legs_left(c, 0, dx=0, dy=0)
        cp.draw_torso_left(c, dx=0, dy=0)
        _left_hold(c, 16, 22, 0, 0, "slack", "none")
        cp.draw_head_left(c, dx=0, dy=0, hair_bounce=0)
        return c.img

    # col == 8: Re-cock / Recovery: subtle 1px dip returning to ready hold.
    dy = 1
    cp.draw_shadow(c, dx=0, dy=0, wide=0)
    cp.draw_legs_left(c, 0, dx=0, dy=0)
    cp.draw_torso_left(c, dx=0, dy=dy)
    _left_hold(c, 16, 22, dy, 0, "cocked", "nocked")
    cp.draw_head_left(c, dx=0, dy=dy, hair_bounce=-1)
    return c.img


def make_right_frame(col):
    return make_left_frame(col).transpose(Image.Transpose.FLIP_LEFT_RIGHT)


def _up_behind(c, ax, ay, bob, dx, state, bolt):
    """Crossbow and both grips, drawn before the body so the back covers them."""
    left_grip = (ax - 2, ay + 2)
    right_grip = (ax + 1, ay + 2)
    draw_crossbow(c, ax, ay, "up", SKIN, state=state, bolt=bolt, stock_len=3)
    cp.draw_arm_to_hand(
        c, (dx + 8, 17 + bob), left_grip, is_front=False, skin_tone="mid",
        outline_sleeve=False, draw_hand=False,
    )
    cp.draw_arm_to_hand(
        c, (dx + 21, 17 + bob), right_grip, is_front=False, skin_tone="mid",
        outline_sleeve=False, draw_hand=False,
    )


def make_up_frame(col):
    c = Canvas(64, 64, ox=16, oy=16)

    if col >= 9:
        pose = col - 9
        dip, stance, bounce = BACKSTEP_POSES[pose]
        cp.draw_shadow(c, wide=1)
        _up_behind(c, UP_AX, 12 + dip, dip, 0, "cocked", "nocked")
        cp.draw_legs_up(c, stance)
        cp.draw_torso_up(c, dy=dip)
        cp.draw_head_up(c, dy=dip, hair_bounce=bounce)
        return c.img

    if col < 4:
        bob, hair_bounce, _hip, sway = _walk_params(col)
        cp.draw_shadow(c, dx=0, dy=0, wide=1 if col in (1, 3) else 0)
        _up_behind(c, UP_AX - sway, 16 + bob, bob, 0, "cocked", "nocked")
        cp.draw_legs_up(c, col, dx=0, dy=0)
        cp.draw_torso_up(c, dx=0, dy=bob)
        cp.draw_head_up(c, dx=0, dy=bob, hair_bounce=hair_bounce)
        return c.img

    if col == 4:
        # Aim / Brace: leaning slightly forward into the shot.
        dx, dy = 0, -1
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        _up_behind(c, UP_AX, 12, dy, dx, "cocked", "nocked")
        cp.draw_legs_up(c, "windup", dx=dx, dy=0)
        cp.draw_torso_up(c, dx=dx, dy=dy)
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=0)
        return c.img

    if col == 5:
        # Fire / Snap: downward recoil + kinetic muzzle burst clearing the top-right head edge.
        dx, dy = 0, 1
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        _up_behind(c, UP_AX, 13, dy, dx, "fired", "none")
        cp.draw_legs_up(c, "windup", dx=dx, dy=0)
        cp.draw_torso_up(c, dx=dx, dy=dy)
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=1)
        return c.img

    if col == 6:
        # Recoil Vibrate: string oscillating + subtle fading wisp.
        dx, dy = 0, 1
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        _up_behind(c, UP_AX, 14, dy, dx, "vibrate", "none")
        cp.draw_legs_up(c, 0, dx=dx, dy=0)
        cp.draw_torso_up(c, dx=dx, dy=dy)
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=0)
        return c.img

    if col == 7:
        # Empty Settle: slack string, neutral stance.
        cp.draw_shadow(c, dx=0, dy=0, wide=0)
        _up_behind(c, UP_AX, 14, 0, 0, "slack", "none")
        cp.draw_legs_up(c, 0, dx=0, dy=0)
        cp.draw_torso_up(c, dx=0, dy=0)
        cp.draw_head_up(c, dx=0, dy=0, hair_bounce=0)
        return c.img

    # col == 8: Re-cock / Recovery: subtle 1px dip returning to ready hold.
    dx, dy = 0, 1
    cp.draw_shadow(c, dx=dx, dy=0, wide=0)
    _up_behind(c, UP_AX, 15, dy, dx, "cocked", "nocked")
    cp.draw_legs_up(c, 0, dx=dx, dy=0)
    cp.draw_torso_up(c, dx=dx, dy=dy)
    cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=-1)
    return c.img


def _write_sprite_frames(path: Path):
    """Write the crossbow movement and attack animations."""
    directions = ("down", "left", "right", "up")
    # ext_resource + one AtlasTexture per cell + the SpriteFrames resource itself.
    load_steps = 1 + len(directions) * SHEET_COLS + 1
    lines = [
        f'[gd_resource type="SpriteFrames" load_steps={load_steps} format=3 uid="uid://ofgeyvu56sjy"]',
        "",
        '[ext_resource type="Texture2D" uid="uid://c3ewf0ksofdko" path="res://assets/sprites/character_xbow_64x64.png" id="1_atlas"]',
        "",
    ]
    for row, direction in enumerate(directions):
        for col in range(SHEET_COLS):
            lines.append(f'[sub_resource type="AtlasTexture" id="AtlasTexture_{direction}_{col}"]')
            lines.append('atlas = ExtResource("1_atlas")')
            lines.append(f"region = Rect2({col * 64}, {row * 64}, 64, 64)")
            lines.append("")

    def frame(direction, col, duration=None):
        tex = f'SubResource("AtlasTexture_{direction}_{col}")'
        if duration is None:
            return f'{{"duration": 1.0, "texture": {tex}}}'
        return f'{{"duration": {duration}, "texture": {tex}}}'

    anims = []
    for direction in directions:
        anims.append(
            "{\n"
            f'"frames": [{frame(direction, 0)}],\n'
            '"loop": true,\n'
            f'"name": &"idle_{direction}",\n'
            '"speed": 5.0\n'
            "}"
        )
    for direction in directions:
        frames = ", ".join(frame(direction, col) for col in (1, 2, 3, 0))
        anims.append(
            "{\n"
            f'"frames": [{frames}],\n'
            '"loop": true,\n'
            f'"name": &"walk_{direction}",\n'
            '"speed": 8.0\n'
            "}"
        )
    for direction in directions:
        frames = ", ".join(
            frame(direction, 4 + i, ATTACK_DURATIONS[i]) for i in range(len(ATTACK_DURATIONS))
        )
        anims.append(
            "{\n"
            f'"frames": [{frames}],\n'
            '"loop": false,\n'
            f'"name": &"attack_{direction}",\n'
            f'"speed": {ATTACK_SPEED}\n'
            "}"
        )

    for direction in directions:
        # Plant before releasing from the same muzzle pose as the primary shot.
        poses = ((9, 1.5), (10, 2.0), (11, 1.5), (5, 1.5), (6, 1.0), (8, 2.0))
        frames = ", ".join(frame(direction, col, duration) for col, duration in poses)
        anims.append(
            "{\n"
            f'"frames": [{frames}],\n'
            '"loop": false,\n'
            f'"name": &"backstep_shot_{direction}",\n'
            '"speed": 20.0\n'
            "}"
        )

    lines.append("[resource]")
    lines.append("animations = [" + ", ".join(anims) + "]")
    lines.append("")
    path.write_text("\n".join(lines))


def _check_cells(atlas: Image.Image):
    """Flag cells whose opaque pixels touch the cell border (clipped art)."""
    clipped = []
    for row in range(4):
        for col in range(SHEET_COLS):
            cell = atlas.crop((col * 64, row * 64, (col + 1) * 64, (row + 1) * 64))
            bbox = cell.getbbox()
            if bbox is None:
                clipped.append((row, col, "empty"))
                continue
            if bbox[0] <= 0 or bbox[1] <= 0 or bbox[2] >= 64 or bbox[3] >= 64:
                clipped.append((row, col, bbox))
    return clipped


def _save_previews(atlas: Image.Image, atlas_path: Path):
    """Checkerboard zooms and base64 output saved in artifact scratch directory."""
    ARTIFACT_SCRATCH.mkdir(parents=True, exist_ok=True)

    def checker(w, h, scale, cell):
        img = Image.new("RGBA", (w, h), (28, 32, 44, 255))
        draw = ImageDraw.Draw(img)
        tile = 8 * scale
        for gy in range(0, h, tile):
            for gx in range(0, w, tile):
                if ((gx // tile) + (gy // tile)) % 2 == 1:
                    draw.rectangle([gx, gy, gx + tile - 1, gy + tile - 1], fill=(46, 52, 68, 255))
        img.alpha_composite(atlas.resize((w, h), Image.Resampling.NEAREST))
        for col in range(1, SHEET_COLS):
            x = col * cell * scale
            draw.line([(x, 0), (x, h)], fill=(255, 255, 255, 70), width=1)
        for row in range(1, 4):
            y = row * cell * scale
            draw.line([(0, y), (w, y)], fill=(255, 255, 255, 70), width=1)
        return img

    scale = 3
    checker(atlas.width * scale, atlas.height * scale, scale, 64).save(
        ARTIFACT_SCRATCH / "preview_xbow_full_3x.png"
    )

    # Attack columns (4..8) at 6x zoom for visual inspection.
    z = 6
    rows = 4
    attack_cols = (4, 5, 6, 7, 8)
    atk = Image.new("RGBA", (len(attack_cols) * 64, rows * 64), T)
    for row in range(rows):
        for i, col in enumerate(attack_cols):
            cell = atlas.crop((col * 64, row * 64, (col + 1) * 64, (row + 1) * 64))
            atk.paste(cell, (i * 64, row * 64))
    preview = Image.new("RGBA", (atk.width * z, atk.height * z), (28, 32, 44, 255))
    draw = ImageDraw.Draw(preview)
    tile = 8 * z
    for gy in range(0, preview.height, tile):
        for gx in range(0, preview.width, tile):
            if ((gx // tile) + (gy // tile)) % 2 == 1:
                draw.rectangle([gx, gy, gx + tile - 1, gy + tile - 1], fill=(46, 52, 68, 255))
    preview.alpha_composite(atk.resize(preview.size, Image.Resampling.NEAREST))
    for i in range(1, len(attack_cols)):
        draw.line([(i * 64 * z, 0), (i * 64 * z, preview.height)], fill=(255, 220, 120, 90), width=1)
    for row in range(rows):
        if row:
            draw.line([(0, row * 64 * z), (preview.width, row * 64 * z)], fill=(255, 255, 255, 80), width=1)
        by = (row * 64 + 46) * z
        draw.line([(0, by), (preview.width, by)], fill=(255, 180, 60, 100), width=1)
    preview.save(ARTIFACT_SCRATCH / "preview_xbow_attacks_6x.png")

    b64 = base64.b64encode(atlas_path.read_bytes()).decode("ascii")
    (ARTIFACT_SCRATCH / "xbow_b64.txt").write_text(b64)


SKIN = None  # set in build_atlas so frame fns can stay column-only


def _build_bolt_sheet(out_dir: Path):
    """One 16x16 quarrel per direction. The point leads; the sprite itself moves."""
    cell = 16
    directions = ("down", "left", "right", "up")
    # Tip inset by one pixel so the outline stays inside the cell.
    tips = {
        "down": (7, 13),
        "left": (2, 7),
        "right": (13, 7),
        "up": (7, 2),
    }
    sheet = Image.new("RGBA", (cell * len(directions), cell), T)
    for i, direction in enumerate(directions):
        c = Canvas(cell, cell, ox=0, oy=0)
        draw_quarrel(c, *tips[direction], direction, SKIN)
        sheet.paste(c.img, (i * cell, 0))

    bolt_path = out_dir / "bolt_xbow_16x16.png"
    sheet.save(bolt_path)
    clipped = []
    for i in range(len(directions)):
        crop = sheet.crop((i * cell, 0, (i + 1) * cell, cell))
        bbox = crop.getbbox()
        if bbox is None or bbox[0] <= 0 or bbox[1] <= 0 or bbox[2] >= cell or bbox[3] >= cell:
            clipped.append((directions[i], bbox))

    frames_path = out_dir / "bolt_xbow_frames.tres"
    load_steps = 1 + len(directions) + 1
    lines = [
        f'[gd_resource type="SpriteFrames" load_steps={load_steps} format=3 uid="uid://cg637cro63kg0"]',
        "",
        '[ext_resource type="Texture2D" uid="uid://bsxy1mgfnmdsh" path="res://assets/sprites/bolt_xbow_16x16.png" id="1_bolt"]',
        "",
    ]
    for i, direction in enumerate(directions):
        lines.append(f'[sub_resource type="AtlasTexture" id="AtlasTexture_{direction}"]')
        lines.append('atlas = ExtResource("1_bolt")')
        lines.append(f"region = Rect2({i * cell}, 0, {cell}, {cell})")
        lines.append("")
    anims = []
    for direction in directions:
        anims.append(
            "{\n"
            f'"frames": [{{"duration": 1.0, "texture": SubResource("AtlasTexture_{direction}")}}],\n'
            '"loop": true,\n'
            f'"name": &"bolt_{direction}",\n'
            '"speed": 5.0\n'
            "}"
        )
    lines.append("[resource]")
    lines.append("animations = [" + ", ".join(anims) + "]")
    lines.append("")
    frames_path.write_text("\n".join(lines))
    return bolt_path, frames_path, clipped


def build_atlas(out_dir=SPRITES_DIR, skin_name=DEFAULT_SKIN_NAME, include_bolt=False):
    global SKIN
    out_dir.mkdir(parents=True, exist_ok=True)
    SKIN = WEAPON_SKINS[skin_name]
    atlas = Image.new("RGBA", (SHEET_COLS * 64, 4 * 64), T)
    builders = [make_down_frame, make_left_frame, make_right_frame, make_up_frame]
    for row, fn in enumerate(builders):
        for col in range(SHEET_COLS):
            atlas.paste(fn(col), (col * 64, row * 64))

    validate_mirrored_poses(atlas, 64, 64, allow_mirrored_du_x=True, du_cols=range(4))
    atlas_path = out_dir / "character_xbow_64x64.png"
    atlas.save(atlas_path)
    frames_path = out_dir / "character_xbow_frames.tres"
    _write_sprite_frames(frames_path)
    clipped = _check_cells(atlas)
    if ARTIFACT_SCRATCH.exists():
        _save_previews(atlas, atlas_path)
    print(f"Saved {atlas_path} ({atlas.size}, {atlas.mode})")
    print(f"Saved {frames_path}")
    if include_bolt:
        bolt_path, bolt_frames, bolt_clipped = _build_bolt_sheet(out_dir)
        print(f"Saved {bolt_path}")
        print(f"Saved {bolt_frames}")
        if bolt_clipped:
            print(f"Bolt cells clipped: {bolt_clipped}")
    if clipped:
        print(f"BORDER pixels in {len(clipped)} cells: {clipped}")
    else:
        print("No cell touches its border.")


if __name__ == "__main__":
    build_atlas()
