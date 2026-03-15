using UnityEditor;
using UnityEngine;

namespace TagGame.Editor
{
    public class SpriteGeneratorEditor : EditorWindow
    {
        // Extra skin tint colors duplicated from GameConstants (Editor can't reference runtime asmdef)
        private static readonly (string name, Color tint)[] ExtraColors = {
            ("orange", new Color(230f/255f, 130f/255f, 30f/255f)),
            ("purple", new Color(160f/255f, 50f/255f, 200f/255f)),
            ("cyan",   new Color(50f/255f,  200f/255f, 220f/255f)),
            ("pink",   new Color(230f/255f, 100f/255f, 180f/255f)),
            ("lime",   new Color(140f/255f, 230f/255f, 40f/255f)),
            ("teal",   new Color(0f/255f,   160f/255f, 160f/255f)),
        };

        private const int SheetCount = 6;
        private const string SpritePath = "Assets/Sprites/Players";
        private const string BaseColor = "blue_skin";

        [MenuItem("Tools/Generate Player Sprites")]
        public static void ShowWindow()
        {
            GetWindow<SpriteGeneratorEditor>("Sprite Generator").Show();
        }

        /// <summary>
        /// Batch-mode entry point for sprite generation.
        /// Call via: Unity -executeMethod TagGame.Editor.SpriteGeneratorEditor.GenerateFromCommandLine
        /// </summary>
        public static void GenerateFromCommandLine()
        {
            GenerateAllSprites();
        }

        private void OnGUI()
        {
            GUILayout.Label("Player Sprite Generator", EditorStyles.boldLabel);
            GUILayout.Space(8);
            GUILayout.Label(
                "Generates 6 extra color sprite sheets (orange, purple, cyan, pink, lime, teal)\n" +
                "from the blue_skin base sprites using the PyGame color algorithm.",
                EditorStyles.wordWrappedLabel);
            GUILayout.Space(12);

            if (GUILayout.Button("Generate All Extra Color Sprites", GUILayout.Height(32)))
            {
                GenerateAllSprites();
            }
        }

        private static void GenerateAllSprites()
        {
            int totalSheets = ExtraColors.Length * SheetCount;
            int completed = 0;

            try
            {
                for (int c = 0; c < ExtraColors.Length; c++)
                {
                    var (colorName, tint) = ExtraColors[c];

                    for (int s = 0; s < SheetCount; s++)
                    {
                        string progressMsg = $"Generating {colorName}_skin-sheet{s} ({completed + 1}/{totalSheets})";
                        float progress = (float)completed / totalSheets;

                        if (EditorUtility.DisplayCancelableProgressBar("Generating Sprites", progressMsg, progress))
                        {
                            Debug.Log("Sprite generation cancelled by user.");
                            return;
                        }

                        GenerateSheet(colorName, tint, s);
                        completed++;
                    }

                    Debug.Log($"[SpriteGenerator] Finished generating {colorName} sprites ({SheetCount} sheets).");
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.Refresh();
            Debug.Log($"[SpriteGenerator] All done! Generated {completed} sprite sheets for {ExtraColors.Length} colors.");
        }

        private static void GenerateSheet(string colorName, Color tint, int sheetIndex)
        {
            string srcAssetPath = $"{SpritePath}/{BaseColor}-sheet{sheetIndex}.png";
            string dstAssetPath = $"{SpritePath}/{colorName}_skin-sheet{sheetIndex}.png";

            // Ensure the source texture is readable before loading
            var importer = AssetImporter.GetAtPath(srcAssetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"[SpriteGenerator] Source texture not found: {srcAssetPath}");
                return;
            }

            bool wasReadable = importer.isReadable;
            if (!wasReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }

            Texture2D srcTex = AssetDatabase.LoadAssetAtPath<Texture2D>(srcAssetPath);
            if (srcTex == null)
            {
                Debug.LogError($"[SpriteGenerator] Failed to load texture: {srcAssetPath}");
                return;
            }

            Color[] pixels = srcTex.GetPixels();
            ApplyColorTransform(pixels, tint);

            var dstTex = new Texture2D(srcTex.width, srcTex.height, TextureFormat.RGBA32, false);
            dstTex.SetPixels(pixels);
            dstTex.Apply();

            byte[] pngBytes = dstTex.EncodeToPNG();
            Object.DestroyImmediate(dstTex);

            string fullPath = System.IO.Path.Combine(
                System.IO.Path.GetDirectoryName(Application.dataPath),
                dstAssetPath.Replace('/', System.IO.Path.DirectorySeparatorChar));

            System.IO.File.WriteAllBytes(fullPath, pngBytes);

            // Restore original readable state
            if (!wasReadable)
            {
                importer.isReadable = false;
                importer.SaveAndReimport();
            }
        }

        /// <summary>
        /// Applies the PyGame color transformation algorithm:
        /// 1. BLEND_RGBA_MULT with tint at alpha factor 100/255
        /// 2. BLEND_RGBA_ADD with (80, 80, 80, 0)
        /// </summary>
        private static void ApplyColorTransform(Color[] pixels, Color tint)
        {
            const float factor = 100f / 255f;
            const float additive = 80f / 255f;

            float blendR = tint.r * factor + (1f - factor);
            float blendG = tint.g * factor + (1f - factor);
            float blendB = tint.b * factor + (1f - factor);

            for (int i = 0; i < pixels.Length; i++)
            {
                Color p = pixels[i];
                p.r = Mathf.Clamp01(p.r * blendR + additive);
                p.g = Mathf.Clamp01(p.g * blendG + additive);
                p.b = Mathf.Clamp01(p.b * blendB + additive);
                // p.a preserved
                pixels[i] = p;
            }
        }
    }
}
