using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.SandGolem.Rendering
{
    //以固定尺寸的无损压缩像素保存召唤时的完整外观。
    public static class SandGolemSnapshotStorage
    {
        private const int Size = SandGolemPawnCapture.CaptureSize;

        //主线程只读取四份独立像素副本，压缩线程不接触贴图或游戏对象。
        public static List<string> Encode(Texture2D[] textures)
        {
            if (!UnityData.IsInMainThread) throw new InvalidOperationException("沙傀截图编码必须在主线程执行。");
            var pixels = new Color32[textures.Length][];
            for (int i = 0; i < textures.Length; i++) pixels[i] = textures[i].GetPixels32();
            var result = new string[pixels.Length];
            Parallel.For(0, pixels.Length, i =>
            {
                using var output = new MemoryStream();
                using (var stream = new ZLibStream(output, CompressionLevel.Fastest, leaveOpen: true))
                    stream.Write(MemoryMarshal.AsBytes(pixels[i].AsSpan()));
                result[i] = Convert.ToBase64String(output.GetBuffer(), 0, (int)output.Length);
            });
            return new List<string>(result);
        }

        //函数职责：还原本次存档中的召唤外观，缺失数据时明确报告错误。
        public static Texture2D[] Decode(List<string> images)
        {
            if (!UnityData.IsInMainThread) throw new InvalidOperationException("沙傀截图解码必须在主线程执行。");
            if (images == null || images.Count != Rot4.RotationCount)
                throw new InvalidOperationException("沙傀存档缺少完整的四方向截图。");
            Texture2D[] result = new Texture2D[Rot4.RotationCount];
            var pixels = new Color32[Size * Size];
            try
            {
                for (int i = 0; i < result.Length; i++)
                {
                    using var input = new MemoryStream(Convert.FromBase64String(images[i]));
                    using var stream = new ZLibStream(input, CompressionMode.Decompress);
                    stream.ReadExactly(MemoryMarshal.AsBytes(pixels.AsSpan()));
                    if (stream.ReadByte() != -1) throw new InvalidDataException("沙傀截图尺寸错误，方向：" + i);
                    result[i] = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
                    result[i].SetPixels32(pixels);
                    result[i].Apply(false, false);
                    result[i].wrapMode = TextureWrapMode.Clamp;
                    result[i].filterMode = FilterMode.Bilinear;
                }
                return result;
            }
            catch
            {
                foreach (Texture2D texture in result) if (texture != null) UnityEngine.Object.Destroy(texture);
                throw;
            }
        }
    }
}
