using UnityEngine;

namespace TagGame.Utility
{
    /// <summary>
    /// Runtime sprite creation utilities. Generates simple geometric sprites
    /// for platforms, teleporters, shields, and decorations.
    /// All sprites use PPU = 1 (1 pixel = 1 Unity unit).
    /// </summary>
    public static class SpriteUtility
    {
        private static Sprite _whitePixelSprite;
        private static Sprite _circleSprite;

        /// <summary>
        /// Returns a cached 4x4 white sprite. Use SpriteRenderer.color and
        /// transform.localScale to create solid-color rectangles of any size.
        /// </summary>
        public static Sprite GetWhitePixelSprite()
        {
            if (_whitePixelSprite != null) return _whitePixelSprite;

            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();

            _whitePixelSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            _whitePixelSprite.name = "WhitePixel";
            return _whitePixelSprite;
        }

        /// <summary>
        /// Returns a cached circle sprite of the given diameter in pixels.
        /// Default diameter 64px. Uses PPU = 1.
        /// </summary>
        public static Sprite CreateCircleSprite(int diameter = 64)
        {
            if (diameter == 64 && _circleSprite != null) return _circleSprite;

            var tex = new Texture2D(diameter, diameter, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float radius = diameter / 2f;
            float radiusSq = radius * radius;
            var pixels = new Color[diameter * diameter];

            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float dx = x - radius + 0.5f;
                    float dy = y - radius + 0.5f;
                    float distSq = dx * dx + dy * dy;

                    if (distSq <= radiusSq)
                    {
                        // Slight anti-aliasing at the edge
                        float edge = radiusSq - distSq;
                        float alpha = Mathf.Clamp01(edge / (radius * 2f));
                        pixels[y * diameter + x] = new Color(1f, 1f, 1f, alpha);
                    }
                    else
                    {
                        pixels[y * diameter + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            var sprite = Sprite.Create(tex, new Rect(0, 0, diameter, diameter), new Vector2(0.5f, 0.5f), 1f);
            sprite.name = $"Circle_{diameter}";

            if (diameter == 64) _circleSprite = sprite;
            return sprite;
        }

        /// <summary>
        /// Creates a triangle sprite pointing upward, useful for tree decorations.
        /// Width and height in pixels. PPU = 1.
        /// </summary>
        public static Sprite CreateTriangleSprite(int width = 40, int height = 60)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            var pixels = new Color[width * height];
            float halfW = width / 2f;

            for (int y = 0; y < height; y++)
            {
                // Fraction from bottom (0) to top (1)
                float t = (float)y / height;
                // Triangle width narrows toward the top
                float rowHalfWidth = halfW * (1f - t);

                for (int x = 0; x < width; x++)
                {
                    float dx = Mathf.Abs(x - halfW + 0.5f);
                    if (dx <= rowHalfWidth)
                    {
                        float edge = rowHalfWidth - dx;
                        float alpha = Mathf.Clamp01(edge / 1.5f);
                        pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                    }
                    else
                    {
                        pixels[y * width + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            // Pivot at bottom-center so the triangle sits on top of a platform
            var sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0f), 1f);
            sprite.name = $"Triangle_{width}x{height}";
            return sprite;
        }

        /// <summary>
        /// Convert game coordinates (Y-down) to Unity world coordinates (Y-up).
        /// </summary>
        public static Vector3 GameToWorld(float x, float y)
        {
            return new Vector3(x, -y, 0f);
        }

        /// <summary>
        /// Convert game coordinates (Y-down) to Unity world coordinates (Y-up).
        /// </summary>
        public static Vector3 GameToWorld(Vector2 gamePos)
        {
            return new Vector3(gamePos.x, -gamePos.y, 0f);
        }
    }
}
