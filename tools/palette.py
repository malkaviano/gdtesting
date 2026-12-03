"""Color palettes and weapon skins for pixel-art character sprite generation."""

T = (0, 0, 0, 0)

PAL = {
    # Ground shadow
    "shd_in":    (14, 18, 32, 95),
    "shd_out":   (14, 18, 32, 48),

    # Selective Outlines (hue-shifted darks)
    "out_hair":  (44, 22, 28, 255),
    "out_skin":  (68, 36, 36, 255),
    "out_cloth": (22, 34, 58, 255),
    "out_dark":  (22, 24, 38, 255),
    "out_boot":  (38, 22, 20, 255),

    # Hair (warm chestnut-auburn with golden specular & plum shadow)
    "hair_hi":   (220, 142, 78, 255),
    "hair_mid":  (172, 92, 50, 255),
    "hair_shd":  (122, 56, 40, 255),
    "hair_deep": (82, 36, 34, 255),

    # Skin (warm peach with rosy shadow)
    "skin_hi":   (255, 226, 198, 255),
    "skin_mid":  (242, 196, 160, 255),
    "skin_shd":  (204, 148, 118, 255),
    "skin_far":  (176, 120, 96, 255),

    # Eyes & facial details
    "eye_dark":  (26, 30, 54, 255),
    "eye_iris":  (62, 96, 156, 255),
    "eye_white": (250, 250, 255, 255),
    "blush":     (234, 156, 138, 255),

    # Collar / Cuffs (warm cream)
    "cream_hi":  (248, 240, 222, 255),
    "cream_shd": (198, 184, 162, 255),

    # Tunic (cerulean adventurer tunic)
    "tunic_hi":  (98, 184, 224, 255),
    "tunic_mid": (58, 138, 188, 255),
    "tunic_shd": (36, 92, 144, 255),
    "tunic_far": (28, 68, 112, 255),

    # Belt & Brass Buckle
    "belt_mid":  (102, 60, 40, 255),
    "belt_shd":  (66, 38, 28, 255),
    "gold_hi":   (246, 210, 96, 255),
    "gold_shd":  (188, 138, 48, 255),

    # Trousers (dark slate-indigo)
    "pant_hi":   (86, 98, 132, 255),
    "pant_mid":  (60, 68, 100, 255),
    "pant_shd":  (40, 46, 72, 255),

    # Boots (sturdy warm leather)
    "boot_hi":   (164, 104, 66, 255),
    "boot_mid":  (122, 72, 44, 255),
    "boot_shd":  (82, 46, 32, 255),
    "sole":      (48, 30, 26, 255),
}

WEAPON_SKINS = {
    "steel_longsword_1h": {
        "grip_class": "1h",
        "out_metal": (28, 34, 52, 255),
        "blade_edge": (244, 248, 255, 255),
        "blade_hi": (204, 218, 236, 255),
        "blade_mid": (148, 166, 194, 255),
        "blade_shd": (92, 108, 140, 255),
        "guard_hi": (246, 210, 96, 255),
        "guard_mid": (196, 146, 52, 255),
        "guard_shd": (132, 86, 34, 255),
        "out_gold": (68, 42, 20, 255),
        "grip_mid": (112, 64, 42, 255),
        "grip_shd": (70, 38, 26, 255),
        "slash_hi": (252, 254, 255, 255),
        "slash_mid": (166, 224, 252, 230),
        "slash_tail": (90, 162, 226, 130),
        "slash_ghost": (150, 212, 248, 95),
    },
    "steel_greatsword_2h": {
        "grip_class": "2h",
        "out_metal": (26, 32, 50, 255),
        "blade_edge": (246, 250, 255, 255),
        "blade_hi": (206, 220, 238, 255),
        "blade_mid": (144, 162, 192, 255),
        "blade_shd": (86, 102, 134, 255),
        "guard_hi": (246, 210, 96, 255),
        "guard_mid": (196, 146, 52, 255),
        "guard_shd": (132, 86, 34, 255),
        "out_gold": (68, 42, 20, 255),
        "grip_hi": (146, 62, 58, 255),
        "grip_mid": (108, 44, 44, 255),
        "grip_shd": (68, 28, 32, 255),
        "slash_hi": (255, 253, 246, 255),
        "slash_mid": (182, 226, 252, 238),
        "slash_tail": (96, 162, 228, 140),
        "slash_ghost": (156, 212, 248, 100),
    },
    # Light hunting crossbow. Steel prod matches the longsword; wood matches the boots.
    "ash_crossbow": {
        "grip_class": "xbow",
        "out_metal": (28, 34, 52, 255),
        "out_wood": (48, 28, 22, 255),
        "prod_edge": (244, 248, 255, 255),
        "prod_hi": (204, 218, 236, 255),
        "prod_mid": (148, 166, 194, 255),
        "prod_shd": (92, 108, 140, 255),
        "wood_hi": (176, 116, 72, 255),
        "wood_mid": (134, 82, 48, 255),
        "wood_shd": (92, 54, 34, 255),
        "wood_deep": (58, 32, 24, 255),
        "brass_hi": (246, 210, 96, 255),
        "brass_shd": (168, 112, 40, 255),
        "string": (248, 240, 222, 255),
        "string_hi": (255, 252, 244, 255),
        "bolt_shaft": (196, 150, 96, 255),
        "bolt_shd": (140, 96, 58, 255),
        "fletch": (248, 240, 222, 255),
        "fletch_shd": (186, 170, 148, 255),
        "spark": (255, 248, 220, 255),
        "spark_mid": (255, 196, 96, 220),
        "streak": (255, 228, 170, 150),
    },
}

# Cool steel and aged bronze distinguish the dagger from the longsword.
WEAPON_SKINS["bronze_hilt_dagger"] = {
    **WEAPON_SKINS["steel_longsword_1h"],
    "blade_edge": (202, 226, 225, 255),
    "blade_mid": (110, 149, 155, 255),
    "guard_hi": (215, 159, 93, 255),
    "guard_mid": (143, 90, 57, 255),
    "grip_mid": (104, 52, 46, 255),
}

# Forged iron crossguard and olive-slate leather distinguish the shortsword from the brass-hilted longsword.
WEAPON_SKINS["steel_shortsword_1h"] = {
    **WEAPON_SKINS["steel_longsword_1h"],
    "blade_edge": (248, 252, 255, 255),
    "blade_hi": (214, 224, 240, 255),
    "blade_mid": (158, 174, 198, 255),
    "blade_shd": (102, 118, 146, 255),
    "guard_hi": (186, 196, 210, 255),
    "guard_mid": (132, 144, 162, 255),
    "guard_shd": (84, 94, 114, 255),
    "grip_mid": (74, 86, 76, 255),
    "grip_shd": (48, 56, 52, 255),
}

# Forged iron flanged mace head on hardwood haft with brass fittings and warm blunt impact trails.
WEAPON_SKINS["iron_mace_1h"] = {
    "grip_class": "1h",
    "out_metal": (26, 30, 46, 255),
    "head_edge": (232, 240, 248, 255),
    "head_hi": (178, 190, 206, 255),
    "head_mid": (124, 136, 156, 255),
    "head_shd": (78, 88, 108, 255),
    "haft_hi": (176, 120, 74, 255),
    "haft_mid": (136, 86, 50, 255),
    "haft_shd": (92, 56, 36, 255),
    "guard_hi": (246, 210, 96, 255),
    "guard_mid": (196, 146, 52, 255),
    "guard_shd": (132, 86, 34, 255),
    "grip_mid": (86, 52, 40, 255),
    "grip_shd": (54, 32, 26, 255),
    "slash_hi": (255, 250, 236, 255),
    "slash_mid": (244, 204, 128, 225),
    "slash_tail": (192, 138, 78, 130),
    "slash_ghost": (232, 194, 124, 95),
}

# Ash haft and a cool steel cutting edge for the single-handed axe.
WEAPON_SKINS["steel_axe_1h"] = {
    **WEAPON_SKINS["iron_mace_1h"],
    "head_hi": (173, 195, 202, 255),
    "head_edge": (232, 248, 245, 255),
    "haft_hi": (188, 137, 80, 255),
    "slash_hi": (245, 254, 250, 255),
    "slash_mid": (171, 217, 220, 230),
    "slash_tail": (106, 162, 180, 130),
    "slash_ghost": (157, 201, 204, 95),
}

# Heavy forged iron 2H warhammer maul on dark oak polehaft with brass collar and shockwave ember trails.
WEAPON_SKINS["iron_warhammer_2h"] = {
    "grip_class": "2h",
    "out_metal": (24, 28, 44, 255),
    "head_edge": (236, 244, 252, 255),
    "head_hi": (178, 190, 206, 255),
    "head_mid": (122, 134, 154, 255),
    "head_shd": (74, 84, 104, 255),
    "haft_hi": (166, 112, 68, 255),
    "haft_mid": (126, 78, 46, 255),
    "haft_shd": (84, 50, 32, 255),
    "guard_hi": (246, 210, 96, 255),
    "guard_mid": (196, 146, 52, 255),
    "guard_shd": (132, 86, 34, 255),
    "grip_hi": (146, 62, 58, 255),
    "grip_mid": (108, 44, 44, 255),
    "grip_shd": (68, 28, 32, 255),
    "slash_hi": (255, 250, 232, 255),
    "slash_mid": (248, 206, 122, 232),
    "slash_tail": (196, 140, 74, 136),
    "slash_ghost": (236, 196, 122, 98),
}
