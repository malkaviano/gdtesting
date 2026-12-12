"""Draw village ground marks, clutter and crate debris.

Grass, flowers and crate debris have contact shadows. Intact props sit on
their bottom pixels so the collider stays on the ground. Grass uses a
four-frame sway strip.
"""

from pathlib import Path

from PIL import Image, ImageDraw


PALETTE = {
    "#": "#322636",
    # Broken, translucent edges blend the soil stamp into the yard.
    "~": "#795d483b",
    ":": "#81654cb0",
    "d": "#896c51",
    "e": "#987a59",
    "G": "#2f5528",
    "g": "#4e7a3c",
    "l": "#87b85a",
    "k": "#c47a28",
    "f": "#e2b84a",
    "F": "#f6e7a4",
    "s": "#664034",
    "w": "#985938",
    "a": "#c0854b",
    "h": "#e3ad6b",
    "i": "#414650",
    "m": "#677178",
    "+": "#a2afb0",
    "c": "#6e4c32",
    "b": "#a68458",
    "n": "#d4bc8e",
    "t": "#503b36",  # Deep creases in coarse linen
    "o": "#3e4650",
    "r": "#5c6772",
    "u": "#8b98a3",
    "U": "#b6bdb8",
}

SHADOW = (23, 20, 30, 80)


def paint_pixels(draw, rows, x=0, y=0):
    for dy, row in enumerate(rows):
        for dx, pixel in enumerate(row):
            if pixel != ".":
                draw.point((x + dx, y + dy), fill=PALETTE[pixel])


def image_from_rows(rows, shadow_box=None):
    width = len(rows[0])
    for row in rows:
        if len(row) != width:
            raise ValueError(f"row width {len(row)} != {width}: {row}")
    image = Image.new("RGBA", (width, len(rows)))
    draw = ImageDraw.Draw(image)
    if shadow_box is not None:
        draw.ellipse(shadow_box, fill=SHADOW)
    paint_pixels(draw, rows)
    return image


def build_dirt_patch():
    # Worn, uninterrupted soil at the center, with tapering margins and a few bent blades.
    return image_from_rows((
        "........~~:~~...........",
        ".....~::ddddd:~~...~~...",
        "...~:dddddeeeddd:::::~..",
        "..::ddddeeeeddddddddd:~.",
        ".:dddeeedddddddddddedd:~",
        "~:dddddddddddddddeeeddd:",
        ":dddddddddddddddeeedddd:",
        ":dddeeddddddddddddddddd:",
        "~:dddddddddddeeddddddd:~",
        ".:ddddddeeddddedddddd:~.",
        "..:ddddedddddddddddd::~.",
        "..::gddddddddddddd::~...",
        "...~Ggddddddd::d::~~....",
        "...gGgG:dddd:~~:~.......",
        "....GG~:d:::~...........",
        "........~~..............",
    ))


GRASS_REST = (
    "................",
    "................",
    "................",
    ".......l........",
    "......#l#...l...",
    ".....l#.#..#l#..",
    "......#...l#.#..",
    "...l#.....#.....",
    "..#l#....#g#....",
    "...#g...#g#.....",
    "....#g#g#.......",
    ".....#g#........",
    "......#.........",
    "................",
    "................",
    "................",
)


def shift_rows(rows, dx_by_row):
    shifted = []
    for index, row in enumerate(rows):
        dx = dx_by_row.get(index, 0)
        if dx == 0:
            shifted.append(row)
            continue
        chars = ["."] * len(row)
        for x, pixel in enumerate(row):
            nx = x + dx
            if pixel != "." and 0 <= nx < len(row):
                chars[nx] = pixel
        shifted.append("".join(chars))
    return tuple(shifted)


def build_grass_strip():
    """Four 16×16 frames. Tips sway. The root and the shadow stay put."""
    right = shift_rows(GRASS_REST, {3: 1, 4: 1, 5: 1, 6: 1, 7: 1})
    left = shift_rows(GRASS_REST, {3: -1, 4: -1, 5: -1, 6: -1, 7: -1})
    frames = [GRASS_REST, right, GRASS_REST, left]
    strip = Image.new("RGBA", (16 * len(frames), 16))
    for index, rows in enumerate(frames):
        strip.paste(image_from_rows(rows, shadow_box=(4, 12, 12, 15)), (index * 16, 0))
    return strip


def write_grass_frames(path: Path) -> None:
    lines = [
        '[gd_resource type="SpriteFrames" format=3 uid="uid://315dx5q44kgo"]',
        "",
        '[ext_resource type="Texture2D" uid="uid://divhnvbnd6xkr" path="res://assets/sprites/grass_tuft_16x16.png" id="atlas"]',
        "",
    ]
    for index in range(4):
        lines.extend([
            f'[sub_resource type="AtlasTexture" id="sway_{index}"]',
            'atlas = ExtResource("atlas")',
            f"region = Rect2({index * 16}, 0, 16, 16)",
            "",
        ])
    frames = ", ".join(
        '{{\n"duration": 1.0,\n"texture": SubResource("sway_{index}")\n}}'.format(index=index)
        for index in range(4)
    )
    lines.append("[resource]")
    lines.append("animations = [{")
    lines.append(f'"frames": [{frames}],')
    lines.append('"loop": 1,')
    lines.append('"name": &"sway",')
    lines.append('"speed": 4.0')
    lines.append("}]")
    lines.append("")
    path.write_text("\n".join(lines))


def build_pebble_cluster():
    # Three low fieldstones, each with a different facet and ground line.
    return image_from_rows((
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        ".............uuuu.......",
        "...........uUUuuurr.....",
        "..........ouuuuurrrr....",
        "..........orruurrrro....",
        "...........oorrrroo.....",
        "....uuu......oooo.......",
        "..uUUuurr...............",
        ".ouuuurrrr.......uuurr..",
        ".orrrurrro......uUuurro.",
        "..oorrroo.......orrrro..",
        ".................oooo...",
    ))


def build_weed_flower():
    return image_from_rows((
        "................",
        "................",
        "......#f#.......",
        ".....#FkF#......",
        ".....#f#f#......",
        "......#k#.......",
        "......#g#.......",
        "....l##g........",
        "...#l#.#........",
        "....##g#........",
        "......#.........",
        "......#.........",
        "................",
        "................",
        "................",
        "................",
    ), shadow_box=(5, 12, 11, 15))


def build_grain_sack():
    # Flared linen gathers into a cord. Broad folds turn under the weight of the grain.
    return image_from_rows((
        "........................",
        ".........tt...tt........",
        "........tnnt.tbbt.......",
        ".........tbnnbbt........",
        "..........tcbbt.........",
        ".........thaaawtt.......",
        "..........tccct.ww......",
        ".........tncbnct........",
        "........tnccbbnct.......",
        ".......tnncbbbnnbt......",
        "......tnnbbbnbbnnbt.....",
        ".....tbnnbbnnnbbbnct....",
        "....tbnnbbnnnnbbbbcct...",
        "....tnnbbnnnnnbbbbcbt...",
        "...tbnnbnnnnnbbbbbcbct..",
        "...tbnnbbnnnbbbbbbcbct..",
        "...tbnbbbbbbbbbbbccbct..",
        "...tbbbbbbbbbbbbbccct...",
        "...tbbbcbbbbbbbcccbct...",
        "...tcbbbccbbbcccbccct...",
        "....tcccbbbbbbbbccct....",
        "....tbbbbbcccccccct.....",
        ".....ttccbbbbcccct......",
        ".......tttttttttt.......",
    ))


def build_crate():
    # Lid, braced front and recessed right end share one raised corner.
    return image_from_rows((
        "........................",
        "........................",
        "........................",
        ".....ssssssssssssss.....",
        "....sahhhaaaaaaahhass...",
        "...sawwwwwwwwwwaaawws#..",
        "..sahhaaaaaahhaaawwsw#..",
        ".sahaaaaawwwaaaawwsas#..",
        ".shaaaaahhhhhhaaaswaw#..",
        ".#ahhhhaaaaaaaaawssas#..",
        ".#awwwwwwwwwwwww#wwsw#..",
        ".#awasaawaswwhaw#swsa#..",
        ".#aawsaawaswhahw#swsa#..",
        ".#awasaawasahaww#swss#..",
        ".#awasaawahahaaw#swsw#..",
        ".#hwasaahahaasaw#wwsw#..",
        ".#awasahahawsaww#swsa#..",
        ".#awaahahaawsaww#swsa#..",
        ".#awahahaaswsaww#swsw#..",
        ".#awhhawwaswsaww#ssww#..",
        ".#aahawwwaswsaww#swsw#..",
        ".#hhhhhaaaaaaaaawwws#...",
        ".#awaaaaaaaaawww#ss#....",
        "..sssssssssssssss##.....",
    ))


def build_destroyed_crate():
    # Keep the intact crate's foot pivot and leave room for the split diagonal brace.
    image = Image.new("RGBA", (32, 24))
    draw = ImageDraw.Draw(image)
    draw.ellipse((3, 18, 28, 23), fill=SHADOW)
    paint_pixels(draw, (
        ".................h...",
        "....a#..........#a#..",
        "....hw#....h....#aw#.",
        "...#awa#..#w#..haww#.",
        "..#swaawss#ws##wwss#.",
        ".#asssswwsssss#sw#s#.",
        ".#w#s####ssssss#w#s#.",
        "#hw#..h..##sh##wa#w#.",
        "#aw#.#a#..#aw#sww##..",
        "#wwa#haw##waawww##...",
        "#hhhaaaaaaaawww##....",
        "#awwwwwwwwwwwss#.....",
        ".##############......",
    ), 6, 11)
    paint_pixels(draw, (
        ".ha#......",
        "#ahha#....",
        ".#waaha#..",
        "...#wwahaw",
        ".....#ww#.",
        ".......#..",
    ), 0, 15)
    paint_pixels(draw, (
        "......ah#",
        "....#haa#",
        "..#haaw#.",
        ".haww#...",
        "aw##.....",
    ), 22, 17)
    paint_pixels(draw, ("hhaaawwwws#", "#wwwwsss##."), 19, 22)
    return image


def build_bucket():
    # The iron bail clears the open rim. Curved hoops taper with the staves.
    return image_from_rows((
        "................",
        "................",
        "................",
        "......immmmi....",
        ".....m++mmii#...",
        "....m+......i#..",
        "...m+........i..",
        "...m.........i..",
        "..smshaaaawssi..",
        ".#amaaasssswawi.",
        ".#hw#iiiiii#sw#.",
        ".#ahwm+mmmmisw#.",
        ".#maahhaaaawsmi.",
        "..#+aawaawaws#..",
        "..#ahawaawaws#..",
        "..#ahaasawaws#..",
        "..#maaawaawsi#..",
        "...#++mmmmmi#...",
        "...#ahwawaws#...",
        "...#aawasaws#...",
        "...#wawaswss#...",
        "....#mmaaami....",
        ".....#sssss#....",
        "......#####.....",
    ))


def build_stool():
    # A thick adzed seat overlaps the rear leg and both splayed front legs.
    return image_from_rows((
        "........sssssssss.......",
        ".....ssshhhhaaaaass.....",
        "....shhhaaaawwhaaaas....",
        "...shhhaaaaahhaawwaas...",
        "...saawwwaaaahaaaaaas...",
        "...shhhhaaaaaaaaawwws...",
        "...swaahhhhhaaaaawss#...",
        "....sswaaaaawwwwsss#....",
        "......sswwsssssss#......",
        "......saw#.sw#.saw#.....",
        ".....saw#..ss#.saw#.....",
        ".....saw#..ss#..saw#....",
        "....saw#........saw#....",
        "....saw#........sww#....",
        "....sw#..........ss#....",
        "....##...........###....",
    ))


def build_chopped_log():
    # A sawn face sits in front of long bark ridges and a snapped branch.
    return image_from_rows((
        "........................",
        "............ss..........",
        "...........shws.........",
        "...........saws...ssss..",
        ".........ssswassswaaws#.",
        "....sssssaaawwsswwwsww#.",
        "...shhhasswwwwwaaawwss#.",
        "..shaaahaswwaawwwsswwws#",
        "..shwwahaawwwsswwwsssw#.",
        ".shwahhawaswssswwwwsss#.",
        ".shwahwawaswwwwssssssw#.",
        ".shwahwaha#ssssswwwwws#.",
        "..shawwaha#wwwwwssss##..",
        "..sahhhaaw#sssss####....",
        "...saawwss######........",
        "....sssss#..............",
    ))


def build_fence_post():
    # Chipped end grain, a dark rail mortise and two turns of cord around a squared post.
    return image_from_rows((
        "......ssss......",
        "....sshhhaas....",
        "...shaaaawwws...",
        "...sahhawwws#...",
        "...shaaawawss...",
        "...shaawaawss...",
        "...saaawawsws...",
        "...saassswsws...",
        "...saw##swsws...",
        "...saw##swwws...",
        "...shassswwws...",
        "..cnhhaaaaaws...",
        "..cbbnnhhhaac...",
        "...caabbnnnbc...",
        "...cnhhhabbcc...",
        "...sccbbnnnbc...",
        "...saawacccws...",
        "...saawwaasws...",
        "...sawawaasws...",
        "...sawawaawss...",
        "...sawwswawss...",
        "...swwwswawss...",
        "...sswwswwss#...",
        "....sssssss#....",
    ))


def build_milestone():
    # The cut waymark catches light along its lower lip. Moss collects at the chipped foot.
    return image_from_rows((
        "................",
        "................",
        "................",
        "................",
        "................",
        "......oooo......",
        "....oouUUuoo....",
        "...ouUUuuuruo...",
        "..ouuuuuuuurro..",
        "..ouuuouruurro..",
        "..ouruuoouurro..",
        "..ouoooooourro..",
        "..ouUUUuooUrro..",
        "..ouuuuoUuurro..",
        "..ouuuuuuurrro..",
        "..ouuuuruurrro..",
        "...ouuurururro..",
        "..ouruuurrorro..",
        "..orrruuurrroo..",
        "..ogrurrrrogoo..",
        "..ogguurgggrro..",
        "..oGggggggrroo..",
        "...ooGGrrrooo...",
        "....oooooooo....",
    ))


def main():
    sprites = Path(__file__).resolve().parents[1] / "assets" / "sprites"
    sprites.mkdir(parents=True, exist_ok=True)
    outputs = {
        "dirt_patch_24x16.png": build_dirt_patch(),
        "grass_tuft_16x16.png": build_grass_strip(),
        "pebble_cluster_24x16.png": build_pebble_cluster(),
        "weed_flower_16x16.png": build_weed_flower(),
        "grain_sack_24x24.png": build_grain_sack(),
        "crate_24x24.png": build_crate(),
        "crate_destroyed_32x24.png": build_destroyed_crate(),
        "bucket_16x24.png": build_bucket(),
        "stool_24x16.png": build_stool(),
        "chopped_log_24x16.png": build_chopped_log(),
        "fence_post_16x24.png": build_fence_post(),
        "milestone_16x24.png": build_milestone(),
    }
    for name, image in outputs.items():
        image.save(sprites / name)
    write_grass_frames(sprites / "grass_tuft_frames.tres")


if __name__ == "__main__":
    main()
