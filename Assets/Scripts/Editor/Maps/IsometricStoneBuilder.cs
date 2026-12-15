using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DarkFlare.Editor
{
    // 先写入隔离目录，经过透明边界和拼缝检查后再导入。
    public static class IsometricStoneBuilder
    {
        const string Source = "Assets/Art/Editor/IsometricSources/";

        public static void Build(string output)
        {
            Directory.CreateDirectory(output);
            var paving = new Texture2D(2, 2, TextureFormat.RGBA32, true, true);
            var masonry = new Texture2D(2, 2, TextureFormat.RGBA32, true, true);
            try
            {
                Load(paving, "paving");
                Load(masonry, "masonry");
                for (int turn = 0; turn < 4; turn++)
                {
                    Write(output, $"paving_{turn}", 128, 64, 32, p =>
                    {
                        if (Mathf.Abs(p.x) >= 0.5f || Mathf.Abs(p.y) >= 0.5f) { return Color.clear; }
                        for (int i = 0; i < turn; i++) { p = new Vector2(-p.y, p.x); }
                        return paving.GetPixelBilinear(p.x + 0.5f, p.y + 0.5f, 3);
                    });
                }
                Write(output, "wall_x", 160, 256, 40, p => Block(p, 1f, 0.25f, 160, paving, masonry));
                Write(output, "wall_y", 160, 256, 40, p => Block(p, 0.25f, 1f, 160, paving, masonry));
                Write(output, "pier", 160, 256, 40, p => Block(p, 0.4375f, 0.4375f, 188, paving, masonry));
                Write(output, "arch_x", 160, 256, 40, p => Arch(p, true, paving, masonry));
                Write(output, "arch_y", 160, 256, 40, p => Arch(p, false, paving, masonry));
                // 镇门两柱相距 6.5 格，扣除柱宽后平分两个拱跨。
                Write(output, "town_arch", 212, 288, 53, p => Arch(p, true, paving, masonry, 1.40625f));
            }
            finally
            {
                Object.DestroyImmediate(paving);
                Object.DestroyImmediate(masonry);
            }
        }

        static void Load(Texture2D texture, string name)
        {
            if (!texture.LoadImage(File.ReadAllBytes(Source + name + ".png"))
                || texture.width != 1254 || texture.height != 1254)
            {
                throw new InvalidDataException($"等距材质源尺寸错误：{name}");
            }
            texture.wrapMode = TextureWrapMode.Clamp;
        }

        // 沿视线求最近的可见面。每升高 64 像素，反投影的两个格坐标各增加 1。
        static Color Block(Vector2 p, float x, float y, float height, Texture2D top, Texture2D side)
        {
            float z = Mathf.Min(p.x + x, p.y + y);
            if (z < 0f) { return Color.clear; }
            float limit = height / 64f;
            float u = p.x - Mathf.Min(z, limit);
            float v = p.y - Mathf.Min(z, limit);
            if (u >= x || v >= y) { return Color.clear; }
            if (z >= limit)
            {
                return Shade(top.GetPixelBilinear(Mathf.Repeat(u * 0.5f + 0.5f, 1f), v * 0.5f + 0.5f, 3), 1.65f);
            }
            bool left = p.x + x < p.y + y;
            float along = Mathf.Repeat(left ? v + y : u + x, 2f);
            float light = left ? 1.17f : 0.82f;
            float bevel = along < 0.025f ? 1.65f : 1f;
            return Shade(side.GetPixelBilinear(along * 0.5f, z / limit, 2), light * bevel);
        }

        static Color Arch(Vector2 p, bool alongX, Texture2D top, Texture2D side, float halfSpan = 1f)
        {
            Color wall = alongX ? Block(p, halfSpan, 0.25f, 160, top, side) : Block(p, 0.25f, halfSpan, 160, top, side);
            if (wall.a == 0f) { return wall; }
            float depth = (alongX ? p.y : p.x) + 0.25f;
            float span = ((alongX ? p.x : p.y) - depth) / halfSpan;
            float rise = (depth * 64f - 76f) / 52f;
            float radius = Mathf.Sqrt(span * span + rise * rise);
            if (rise >= 0f && radius >= 1.25f) { return wall; }
            if (rise >= 0f && radius >= 1f && Mathf.Abs(span) <= 1f)
            {
                // 拱券石沿半圆分布。两端由独立柱体支撑。
                float arc = Mathf.Atan2(rise, span) * 13f / Mathf.PI;
                float joint = Mathf.Repeat(arc, 1f);
                float light = joint < 0.07f ? 0.38f : radius < 1.04f ? 2.4f : 1.45f;
                return Shade(side.GetPixelBilinear(arc / 13f, 0.01f + (radius - 1f) * 0.55f, 2), light);
            }
            // 背面的开口沿视线偏移半格，穿过前后两个开口才能看见后方。
            float backRise = rise - 32f / 52f;
            float backSpan = span + 0.5f / halfSpan;
            if (backRise > 0f && backSpan * backSpan + backRise * backRise > 1f && backSpan < 1f)
            {
                return Shade(wall, 0.42f);
            }
            return Color.clear;
        }

        static Color Shade(Color color, float factor)
        {
            return new Color(color.r * factor, color.g * factor, color.b * factor, 1f);
        }

        static void Write(string folder, string name, int width, int height, int baseline, Func<Vector2, Color> sample)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                var projection = new IsometricProjection(128, 64);
                var pixels = new Color32[width * height];
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        var offset = new Vector2(x + 0.5f - width / 2f, y + 0.5f - baseline);
                        pixels[y * width + x] = sample(projection.Unproject(offset));
                    }
                }
                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(texture); }
        }
    }
}
