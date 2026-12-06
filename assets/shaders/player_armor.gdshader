shader_type canvas_item;

uniform bool cuirass_enabled = false;
uniform sampler2D cuirass_texture : filter_nearest, repeat_disable;
uniform bool sleeve_lut_enabled = false;
uniform sampler2D sleeve_lut : filter_nearest, repeat_disable;
uniform bool pants_enabled = false;
uniform sampler2D pants_lut : filter_nearest, repeat_disable;
uniform bool boots_enabled = false;
uniform sampler2D boots_lut : filter_nearest, repeat_disable;
uniform vec4 frame_region = vec4(0.0, 0.0, 32.0, 32.0);
uniform int torso_facing = 0;
uniform vec2 torso_offset = vec2(0.0, 0.0);

varying vec4 v_modulate;

const float COLOR_EPS = 0.012;

bool col_eq(vec3 a, vec3 b) {
    return all(lessThan(abs(a - b), vec3(COLOR_EPS)));
}

int match_pant_slot(vec3 rgb) {
    if (col_eq(rgb, vec3(40.0, 46.0, 72.0) / 255.0)) {
        return 1; // pant_shd
    }
    if (col_eq(rgb, vec3(60.0, 68.0, 100.0) / 255.0)) {
        return 2; // pant_mid
    }
    if (col_eq(rgb, vec3(86.0, 98.0, 132.0) / 255.0)) {
        return 3; // pant_hi
    }
    return -1;
}

bool is_pant_fill(vec4 sample_col) {
    return sample_col.a > 0.5 && match_pant_slot(sample_col.rgb) >= 1;
}

bool is_out_dark(vec3 rgb) {
    return col_eq(rgb, vec3(22.0, 24.0, 38.0) / 255.0);
}

int match_boot_slot(vec3 rgb) {
    if (col_eq(rgb, vec3(38.0, 22.0, 20.0) / 255.0)) {
        return 0; // out_boot
    }
    if (col_eq(rgb, vec3(48.0, 30.0, 26.0) / 255.0)) {
        return 1; // sole
    }
    if (col_eq(rgb, vec3(82.0, 46.0, 32.0) / 255.0)) {
        return 2; // boot_shd
    }
    if (col_eq(rgb, vec3(122.0, 72.0, 44.0) / 255.0)) {
        return 3; // boot_mid
    }
    if (col_eq(rgb, vec3(164.0, 104.0, 66.0) / 255.0)) {
        return 4; // boot_hi
    }
    return -1;
}

bool is_boot_fill(vec4 sample_col) {
    return sample_col.a > 0.5 && match_boot_slot(sample_col.rgb) >= 1;
}

int match_tunic_slot(vec3 rgb) {
    if (col_eq(rgb, vec3(22.0, 34.0, 58.0) / 255.0)) {
        return 0; // out_cloth
    }
    if (col_eq(rgb, vec3(28.0, 68.0, 112.0) / 255.0)) {
        return 1; // tunic_far
    }
    if (col_eq(rgb, vec3(36.0, 92.0, 144.0) / 255.0)) {
        return 2; // tunic_shd
    }
    if (col_eq(rgb, vec3(58.0, 138.0, 188.0) / 255.0)) {
        return 3; // tunic_mid
    }
    if (col_eq(rgb, vec3(98.0, 184.0, 224.0) / 255.0)) {
        return 4; // tunic_hi
    }
    if (col_eq(rgb, vec3(198.0, 184.0, 162.0) / 255.0)) {
        return 5; // cream_shd
    }
    if (col_eq(rgb, vec3(248.0, 240.0, 222.0) / 255.0)) {
        return 6; // cream_hi
    }
    return -1;
}

bool is_tunic_cloth(vec4 sample_col) {
    if (sample_col.a < 0.5) {
        return false;
    }
    int slot = match_tunic_slot(sample_col.rgb);
    return slot >= 1 && slot <= 4;
}

bool is_belt(vec3 rgb) {
    return col_eq(rgb, vec3(102.0, 60.0, 40.0) / 255.0)
        || col_eq(rgb, vec3(66.0, 38.0, 28.0) / 255.0);
}

bool is_gold(vec3 rgb) {
    return col_eq(rgb, vec3(246.0, 210.0, 96.0) / 255.0)
        || col_eq(rgb, vec3(188.0, 138.0, 48.0) / 255.0);
}

bool is_skin_pixel(vec4 sample_col) {
    if (sample_col.a < 0.5) {
        return false;
    }
    vec3 rgb = sample_col.rgb;
    return col_eq(rgb, vec3(255.0, 226.0, 198.0) / 255.0)
        || col_eq(rgb, vec3(242.0, 196.0, 160.0) / 255.0)
        || col_eq(rgb, vec3(204.0, 148.0, 118.0) / 255.0)
        || col_eq(rgb, vec3(176.0, 120.0, 96.0) / 255.0)
        || col_eq(rgb, vec3(68.0, 36.0, 36.0) / 255.0);
}

bool has_cardinal_pant_neighbor(sampler2D tex, vec2 uv, vec2 px_size) {
    return is_pant_fill(texture(tex, uv + vec2(px_size.x, 0.0)))
        || is_pant_fill(texture(tex, uv + vec2(-px_size.x, 0.0)))
        || is_pant_fill(texture(tex, uv + vec2(0.0, px_size.y)))
        || is_pant_fill(texture(tex, uv + vec2(0.0, -px_size.y)));
}

bool has_cardinal_boot_neighbor(sampler2D tex, vec2 uv, vec2 px_size) {
    return is_boot_fill(texture(tex, uv + vec2(px_size.x, 0.0)))
        || is_boot_fill(texture(tex, uv + vec2(-px_size.x, 0.0)))
        || is_boot_fill(texture(tex, uv + vec2(0.0, px_size.y)))
        || is_boot_fill(texture(tex, uv + vec2(0.0, -px_size.y)));
}

bool has_tunic_neighbor(sampler2D tex, vec2 uv, vec2 px_size) {
    return is_tunic_cloth(texture(tex, uv + vec2(px_size.x, 0.0)))
        || is_tunic_cloth(texture(tex, uv + vec2(-px_size.x, 0.0)))
        || is_tunic_cloth(texture(tex, uv + vec2(0.0, px_size.y)))
        || is_tunic_cloth(texture(tex, uv + vec2(0.0, -px_size.y)));
}

bool has_skin_neighbor(sampler2D tex, vec2 uv, vec2 px_size) {
    return is_skin_pixel(texture(tex, uv + vec2(px_size.x, 0.0)))
        || is_skin_pixel(texture(tex, uv + vec2(-px_size.x, 0.0)))
        || is_skin_pixel(texture(tex, uv + vec2(0.0, px_size.y)))
        || is_skin_pixel(texture(tex, uv + vec2(0.0, -px_size.y)));
}

bool has_horizontal_belt_neighbor(sampler2D tex, vec2 uv, vec2 px_size) {
    for (int i = -2; i <= 2; i++) {
        if (i == 0) {
            continue;
        }
        vec4 s = texture(tex, uv + vec2(float(i) * px_size.x, 0.0));
        if (s.a > 0.5 && is_belt(s.rgb)) {
            return true;
        }
    }
    return false;
}

void vertex() {
    v_modulate = COLOR;
}

void fragment() {
    vec4 base = texture(TEXTURE, UV);
    if (base.a < 0.01) {
        COLOR = vec4(0.0);
    } else {
        vec4 result = base;
        vec2 sheet_px = floor(UV / TEXTURE_PIXEL_SIZE);
        vec2 local_px = (sheet_px - frame_region.xy) - (frame_region.zw - vec2(32.0)) * 0.5;

        bool pant_claimed = false;
        if (pants_enabled) {
            int pant_slot = match_pant_slot(base.rgb);
            if (pant_slot < 0 && local_px.y <= 26.5 && is_out_dark(base.rgb)
                && has_cardinal_pant_neighbor(TEXTURE, UV, TEXTURE_PIXEL_SIZE)) {
                pant_slot = 0;
            }
            if (pant_slot >= 0) {
                pant_claimed = true;
                float u = (float(pant_slot) + 0.5) / 4.0;
                float v = (clamp(local_px.y - 22.0, 0.0, 4.0) + 0.5) / 5.0;
                result.rgb = texture(pants_lut, vec2(u, v)).rgb;
            }
        }

        if (boots_enabled && !pant_claimed) {
            int boot_slot = match_boot_slot(base.rgb);
            if (boot_slot < 0 && local_px.y >= 24.5 && is_out_dark(base.rgb)
                && has_cardinal_boot_neighbor(TEXTURE, UV, TEXTURE_PIXEL_SIZE)) {
                boot_slot = 0;
            }
            if (boot_slot >= 0) {
                float u = (float(boot_slot) + 0.5) / 5.0;
                float v = (clamp(local_px.y - 25.0, 0.0, 5.0) + 0.5) / 6.0;
                result.rgb = texture(boots_lut, vec2(u, v)).rgb;
            }
        }

        if (cuirass_enabled) {
            vec2 torso_px = local_px - torso_offset;
            int tunic_slot = match_tunic_slot(base.rgb);
            bool belt_px = is_belt(base.rgb);
            bool is_buckle = !belt_px
                && is_gold(base.rgb)
                && abs(torso_px.y - 21.0) <= 0.5
                && has_horizontal_belt_neighbor(TEXTURE, UV, TEXTURE_PIXEL_SIZE);
            bool is_collar_cream = (tunic_slot == 6)
                && torso_px.y <= 17.5
                && torso_px.x >= 12.0
                && torso_px.x <= 19.0
                && has_tunic_neighbor(TEXTURE, UV, TEXTURE_PIXEL_SIZE);
            bool is_cuff_cream = (tunic_slot == 6)
                && !is_collar_cream
                && has_tunic_neighbor(TEXTURE, UV, TEXTURE_PIXEL_SIZE)
                && has_skin_neighbor(TEXTURE, UV, TEXTURE_PIXEL_SIZE);
            bool is_torso_mask = (tunic_slot >= 0 && tunic_slot <= 5)
                || belt_px
                || is_buckle
                || is_collar_cream;

            if (is_torso_mask) {
                bool replaced = false;
                if (torso_px.x >= 0.0 && torso_px.x < 32.0 && torso_px.y >= 0.0 && torso_px.y < 32.0) {
                    vec2 cuv = vec2(
                        (float(torso_facing) * 32.0 + torso_px.x + 0.5) / 128.0,
                        (torso_px.y + 0.5) / 32.0
                    );
                    vec4 ov = texture(cuirass_texture, cuv);
                    if (ov.a > 0.5) {
                        result.rgb = ov.rgb;
                        replaced = true;
                    }
                }
                if (!replaced && sleeve_lut_enabled && tunic_slot >= 0 && tunic_slot <= 5) {
                    result.rgb = texture(sleeve_lut, vec2((float(tunic_slot) + 0.5) / 7.0, 0.5)).rgb;
                }
            } else if (is_cuff_cream && sleeve_lut_enabled) {
                result.rgb = texture(sleeve_lut, vec2(6.5 / 7.0, 0.5)).rgb;
            }
        }

        COLOR = result * v_modulate;
    }
}
