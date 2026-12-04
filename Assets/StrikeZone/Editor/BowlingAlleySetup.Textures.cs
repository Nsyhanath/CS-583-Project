using System.IO;
using UnityEditor;
using UnityEngine;

namespace StrikeZone.EditorTools
{
    /// <summary>
    /// Wood textures for the lanes, approach, walls and ceiling. Only drawn when the file is missing, so
    /// they can be replaced with painted or photographed ones.
    /// </summary>
    public static partial class BowlingAlleySetup
    {
        const string PlankTexPath = TexDir + "/Planks.png";

        /// <summary>Brightness of wood at a point on one board: long streaks plus fine pores. Around 1.</summary>
        static float Grain(float across, float along, float board)
        {
            float seed = board * 17.31f;
            float waves = Mathf.PerlinNoise(across * 2.2f + seed, along * 0.9f + seed * 0.7f);
            float rings = Mathf.Sin((across * 1.6f + waves * 2.4f) * 9f) * 0.5f + 0.5f;
            float pores = Mathf.PerlinNoise(across * 34f + seed, along * 5f + seed);
            return 0.93f + rings * 0.06f + (pores - 0.5f) * 0.09f;
        }

        /// <summary>Pale wall and floor boards, tinted by each material's color. Repeats seamlessly.</summary>
        static Texture2D PlankTexture()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(PlankTexPath);
            if (existing != null) return existing;

            const int size = 1024, boards = 8, px = size / boards;
            var pixels = new Color32[size * size];
            var random = new System.Random(88);
            for (int b = 0; b < boards; b++)
            {
                float tone = 0.80f + (float)random.NextDouble() * 0.18f;
                int joint = random.Next(size);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < px; x++)
                {
                    // Measured from the board's end, so the picture only breaks where two boards meet.
                    int along = (y - joint + size) % size;
                    float light = tone * Grain(x / (float)px, along / (float)size * 6f, b + 1);
                    int edge = Mathf.Min(Mathf.Min(x, px - 1 - x), Mathf.Min(along, size - 1 - along));
                    if (edge < 3) light *= 0.55f + edge * 0.15f;
                    pixels[y * size + b * px + x] = new Color(light, light * 0.985f, light * 0.96f, 1f);
                }
            }
            return SaveTexture(PlankTexPath, pixels, size, size, TextureWrapMode.Repeat);
        }

        static Texture2D SaveTexture(string path, Color32[] pixels, int width, int height, TextureWrapMode wrap)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return TuneTexture(path, wrap);
        }

        /// <summary>Import settings for surfaces seen at a shallow angle: sharp in the distance, no stretching.</summary>
        static Texture2D TuneTexture(string path, TextureWrapMode wrap)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer != null && (importer.anisoLevel != 16 || importer.maxTextureSize != 4096))
            {
                importer.wrapMode = wrap;
                importer.anisoLevel = 16;
                importer.maxTextureSize = 4096;
                importer.npotScale = TextureImporterNPOTScale.ToLarger;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
