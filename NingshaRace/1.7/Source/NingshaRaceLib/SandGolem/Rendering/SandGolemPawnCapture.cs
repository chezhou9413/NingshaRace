using RimWorld;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.SandGolem.Rendering
{
    //类职责：把施法者当前四方向完整外观截图成沙傀运行时贴图。
    public static class SandGolemPawnCapture
    {
        //字段职责：控制沙傀截图纹理尺寸。
        internal const int CaptureSize = 512;

        //字段职责：控制 Pawn 在截图里的缩放比例。
        private const float CameraZoom = 1.08f;

        //函数职责：在主线程捕获 Pawn 当前外观的四方向彩色贴图，拒绝后台调用原生渲染接口。
        public static Texture2D[] CapturePawn(Pawn pawn)
        {
            if (!UnityData.IsInMainThread)
            {
                throw new System.InvalidOperationException("沙傀外观截图只能在游戏主线程执行。");
            }

            if (pawn == null || Find.PawnCacheRenderer == null)
            {
                throw new System.InvalidOperationException("沙傀截图缺少召唤者或角色缓存相机。");
            }

            Texture2D[] textures = new Texture2D[Rot4.RotationCount];
            RenderTexture previousActive = RenderTexture.active;
            var renderTexture = new RenderTexture(CaptureSize, CaptureSize, 24, RenderTextureFormat.ARGB32);
            try
            {
                renderTexture.antiAliasing = 4;
                renderTexture.Create();
                using (new SandGolemCaptureScope(pawn))
                {
                    foreach (Rot4 rotation in Rot4.AllRotations)
                    {
                        Find.PawnCacheRenderer.RenderPawn(pawn, renderTexture, Vector3.zero, CameraZoom, 0f, rotation,
                            renderHead: true, renderHeadgear: true, renderClothes: true, portrait: true);
                        var texture = new Texture2D(CaptureSize, CaptureSize, TextureFormat.RGBA32, mipChain: false);
                        textures[rotation.AsInt] = texture;
                        RenderTexture.active = renderTexture;
                        texture.ReadPixels(new Rect(0, 0, CaptureSize, CaptureSize), 0, 0);
                        RenderTexture.active = previousActive;
                        texture.Apply(updateMipmaps: false, makeNoLongerReadable: false);
                        texture.wrapMode = TextureWrapMode.Clamp;
                        texture.filterMode = FilterMode.Bilinear;
                        texture.name = "NingshaRace_SandGolemCapture_" + pawn.thingIDNumber + "_" + rotation.AsInt;
                    }
                }
                return textures;
            }
            catch
            {
                foreach (var texture in textures)
                    if (texture != null) Object.Destroy(texture);
                throw;
            }
            finally
            {
                RenderTexture.active = previousActive;
                renderTexture.Release();
                Object.Destroy(renderTexture);
            }
        }
    }
}
