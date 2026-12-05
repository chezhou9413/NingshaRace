using System;
using ChezhouLib.ALLmap;
using ChezhouLib.Startup;
using NingshaRaceLib.Zhenni.Bladebearer;
using NingshaRaceLib.Zhenni.VFX;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Combat.MeleeAnimation
{
    //近战框架持有立体分层刀光 Shader、多通道程序化噪声与星芒材质。
    [StaticConstructorOnStartup]
    internal static class MeleeAnimationResources
    {
        private static readonly Material world, preview, flash, previewFlash;
        private static readonly Texture2D noise;
        private static readonly Color SecondaryHighlight = new(0.68f, 0.78f, 1.0f, 1f);

        //地图与即时预览分别持有材质，参数通过独立属性块提交。
        static MeleeAnimationResources()
        {
            InitiaUnityShaderLord.EnsureInitialized();
            const string package = "chezhou.race.ningsharace";
            Shader shader = abDatabase.GetShader("NingshaRace/Combat/MeleeFlameTrail", package);
            if (shader == null || !shader.isSupported) throw new InvalidOperationException("近战刀光 Shader 无法加载：NingshaRace/Combat/MeleeFlameTrail。");
            if (!abDatabase.Texture2dDataBase.TryGetValue(package + "=>MeleeFlameDisplacement", out noise))
                throw new InvalidOperationException("近战框架缺少 MeleeFlameDisplacement 置换图。");
            world = new Material(shader) { name = "近战火焰刀光", hideFlags = HideFlags.HideAndDontSave,
                renderQueue = Mathf.Max(MatBases.LightOverlay.renderQueue, MatBases.LightOverlayGravship.renderQueue) + 1 };
            preview = new Material(world);
            Texture2D star = ContentFinder<Texture2D>.Get("Combat/MeleeAnimation/MeleeChargeStar", false);
            if (star == null) throw new InvalidOperationException("近战预警缺少柔光星芒素材：Combat/MeleeAnimation/MeleeChargeStar。");
            star.filterMode = FilterMode.Bilinear; star.wrapMode = TextureWrapMode.Clamp;
            flash = new Material(ShaderDatabase.MoteGlow)
            {
                name = "近战柔光星芒", mainTexture = star, color = Color.white,
                hideFlags = HideFlags.HideAndDontSave, renderQueue = world.renderQueue
            };
            previewFlash = new Material(flash);
        }

        //全部参数与多通道线性噪声每次写入，避免不同单位或不同动作串色。
        internal static Material Apply(MeleeAnimationMove move, float time, Color tint, MaterialPropertyBlock block, bool immediate)
        {
            Material mat = immediate ? preview : world;
            block.SetTexture("_DisplacementTex", noise);
#if RW_1_7
            //置换图的 RG 是有正负中心的数值，不能按颜色进行 Gamma 解码。
            block.SetFloat("_RimUnitySrgb_DisplacementTex", 0);
#endif
            ZhenniVfxResources.BindNoiseTextures(block, immediate ? mat : null, includeSlash: true, includePolar: false);
            Color primary = move.color * tint;
            Color secondary = SecondaryHighlight * tint;
            block.SetColor("_Color", primary);
            block.SetColor("_SecondaryColor", secondary);
            block.SetFloat("_SlashTime", time);
            block.SetFloat("_SlashDistortion", move.flameDistortion);
            block.SetFloat("_Glow", move.bloom);
            if (!immediate) return world;
            preview.SetTexture("_DisplacementTex", noise);
            preview.SetColor("_Color", primary);
            preview.SetColor("_SecondaryColor", secondary);
#if RW_1_7
            preview.SetFloat("_RimUnitySrgb_DisplacementTex", 0);
#endif
            preview.SetFloat("_SlashTime", time);
            preview.SetFloat("_SlashDistortion", move.flameDistortion);
            preview.SetFloat("_Glow", move.bloom);
            return preview;
        }

        //近战刀光与星芒统一送入 RimUnity Layer 28 线性 HDR 辉光层，预览沿用同一通道。
        internal static void DrawBloom(Mesh mesh, Matrix4x4 matrix, Material material, bool immediate, MaterialPropertyBlock block)
        {
#if RW_1_7
            BladebearerRimUnityBloom.Draw(mesh, matrix, material, bloom: true, immediate: immediate, block: block);
#else
            GenDraw.DrawMeshNowOrLater(mesh, matrix, material, immediate, block);
#endif
        }

        //星芒使用独立缓存材质；透明度渐隐保留主体色调，不被刀光置换拉成长条。
        internal static Material Flash(Color color, MaterialPropertyBlock block, bool immediate)
        {
            block.SetColor(ShaderPropertyIDs.Color, color);
            if (!immediate) return flash;
            previewFlash.color = color;
            return previewFlash;
        }
    }
}
