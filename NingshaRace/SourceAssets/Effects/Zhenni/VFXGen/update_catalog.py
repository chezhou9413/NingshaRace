# -*- coding: utf-8 -*-
"""根据 RimUnity.ShaderTool 编译产物更新 1.7/Data/RimUnity/catalog.json 中的震尼 Shader 与噪声贴图条目。"""

import hashlib
import json
import os


def sha256_bytes(*paths: str) -> str:
    h = hashlib.sha256()
    for p in paths:
        with open(p, "rb") as f:
            h.update(f.read())
    return h.hexdigest()


def build_defaults(shader_json: dict) -> list[dict]:
    defaults = []
    for prop in shader_json.get("properties", []):
        name = prop["name"]
        ptype = prop["type"]
        if ptype == "2D":
            defaults.append({
                "name": name + "_ST",
                "property": False,
                "value": {"kind": "vector", "number": 0.0, "vector": [1.0, 1.0, 0.0, 0.0]},
            })
            defaults.append({
                "name": name,
                "property": False,
                "value": {"kind": "textureDefault", "text": prop.get("defaultTexture") or "white", "number": 0.0},
            })
        elif ptype in ("Color", "Vector"):
            vec = list(prop.get("defaultValue") or [1.0, 1.0, 1.0, 1.0])
            while len(vec) < 4:
                vec.append(0.0)
            defaults.append({
                "name": name,
                "property": False,
                "value": {"kind": "vector", "number": 0.0, "vector": vec[:4]},
            })
        else:
            val = prop.get("defaultValue") or [0.0]
            defaults.append({
                "name": name,
                "property": False,
                "value": {"kind": "number", "number": float(val[0])},
            })
    return defaults


def main() -> None:
    script_dir = os.path.dirname(os.path.abspath(__file__))
    rimunity_root = os.path.normpath(os.path.join(script_dir, "..", "..", "..", "..", "1.7", "Data", "RimUnity"))
    catalog_path = os.path.join(rimunity_root, "catalog.json")

    with open(catalog_path, "r", encoding="utf-8") as f:
        catalog = json.load(f)

    shader_specs = [
        {
            "folder": "MeleeFlameTrail",
            "path": "Shaders/MeleeFlameTrail",
            "description": "震尼近战：立体分层紫焰刀光、墨焰底衬与高速火屑",
            "depthOnly": False,
        },
        {
            "folder": "ZhenniImpactBurst",
            "path": "Shaders/ZhenniImpactBurst",
            "description": "震尼商业级3D冲击：十字斩闪、冲击环、放射尖刺、体积爆焰穹顶、地裂铭文、音爆锥与瞬移裂隙",
            "depthOnly": False,
        },
        {
            "folder": "BowbearerGhost",
            "path": "Shaders/BowbearerGhost",
            "description": "挽弓者：幽焰双三螺旋、中心穿刺流光与蓄力铭文星芒",
            "depthOnly": False,
        },
        {
            "folder": "BladebearerFlame",
            "path": "Shaders/BladebearerFlame",
            "description": "震尼角色与武器幽焰：电浆脉冲、暗墨边反差与细胞裂纹瞬移消散",
            "depthOnly": False,
        },
        {
            "folder": "BladebearerDepth",
            "path": "Shaders/BladebearerDepth",
            "description": "震尼实体轮廓深度遮罩",
            "depthOnly": True,
        },
        {
            "folder": "BladebearerParticles",
            "path": "Shaders/BladebearerParticles",
            "description": "震尼多形态幽焰火屑与菱形灵晶粒子",
            "depthOnly": False,
        },
        {
            "folder": "BladebearerPhaseEmbers",
            "path": "Shaders/BladebearerPhaseEmbers",
            "description": "震尼瞬移与死亡旋涡碎屑",
            "depthOnly": False,
        },
    ]

    assets = catalog["assets"]

    def upsert_asset(entry: dict) -> None:
        for idx, item in enumerate(assets):
            if item.get("path") == entry["path"]:
                assets[idx] = entry
                return
        assets.append(entry)

    for spec in shader_specs:
        rel_dir = f"exports/zhenni-vfx-shaders/{spec['folder']}"
        abs_dir = os.path.join(rimunity_root, rel_dir)
        vert_abs = os.path.join(abs_dir, "shader.vert.glsl")
        frag_abs = os.path.join(abs_dir, "shader.frag.glsl")
        desc_abs = os.path.join(abs_dir, "shader.json")
        with open(desc_abs, "r", encoding="utf-8") as f:
            manifest = json.load(f)

        digest = sha256_bytes(vert_abs, frag_abs, desc_abs)
        key = f"RimUnity_Custom_{spec['folder']}_{digest}"
        is_depth = spec["depthOnly"]

        shader_data = {
            "formatVersion": 1,
            "key": key,
            "sourceName": manifest["shaderName"],
            "profile": "world",
            "colorSpace": "Linear",
            "vertexFile": f"{rel_dir}/shader.vert.glsl",
            "fragmentFile": f"{rel_dir}/shader.frag.glsl",
            "descriptorFile": f"{rel_dir}/shader.json",
            "defaults": build_defaults(manifest),
            "keywords": [],
            "approximations": manifest.get("approximations", []),
            "blend": not is_depth,
            "depthTest": True,
            "depthWrite": is_depth,
            "colorWrite": not is_depth,
            "stencil": False,
            "srcColor": "One",
            "dstColor": "Zero" if is_depth else "OneMinusSrcAlpha",
            "srcAlpha": "One",
            "dstAlpha": "Zero" if is_depth else "OneMinusSrcAlpha",
            "colorOp": "Add",
            "alphaOp": "Add",
            "cull": "None",
            "stencilCompare": "Always",
            "stencilPass": "Keep",
            "stencilFail": "Keep",
            "stencilZFail": "Keep",
            "stencilRef": 0,
            "stencilReadMask": 255,
            "stencilWriteMask": 255,
            "renderQueue": 2499 if is_depth else 3000,
            "depthBiasConstant": 0.0,
            "depthBiasSlope": 0.0,
        }

        wrapper_rel = f"{rel_dir}/asset.json"
        wrapper_abs = os.path.join(rimunity_root, wrapper_rel)
        with open(wrapper_abs, "w", encoding="utf-8") as f:
            json.dump(shader_data, f, ensure_ascii=False, indent=2)

        upsert_asset({
            "id": key,
            "name": manifest["shaderName"],
            "description": spec["description"],
            "path": spec["path"],
            "file": wrapper_rel,
            "type": "Shader",
            "dependencies": [],
        })
        print(f"已登记 Shader：{manifest['shaderName']} -> {wrapper_rel}")

    texture_specs = [
        ("ZhenniNoiseAtlas", "震尼多通道无缝噪声图（拉丝幽焰/Voronoi电脉/卷曲墨烟/细胞火星）"),
        ("ZhenniSlashPattern", "震尼刀光笔触、分叉焰舌、电浆裂脉与速度针图"),
        ("ZhenniPolarVfx", "震尼极坐标冲击波环、异向星芒、虚空地裂与几何铭文环"),
    ]
    for name, desc in texture_specs:
        rel_json = f"exports/zhenni-vfx-textures/{name}.json"
        rel_png = f"exports/zhenni-vfx-textures/{name}.png"
        digest = sha256_bytes(os.path.join(rimunity_root, rel_png))
        upsert_asset({
            "id": f"ZhenniTex_{name}_{digest[:24]}",
            "name": name,
            "description": desc,
            "path": f"Textures/{name}",
            "file": rel_json,
            "type": "Texture2D",
            "dependencies": [],
        })
        print(f"已登记 Texture2D：Textures/{name} -> {rel_json}")

    with open(catalog_path, "w", encoding="utf-8") as f:
        json.dump(catalog, f, ensure_ascii=False)
    print(f"已更新 catalog.json（共 {len(assets)} 项资源）。")


if __name__ == "__main__":
    main()
