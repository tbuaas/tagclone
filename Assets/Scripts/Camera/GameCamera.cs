using UnityEngine;
using TagGame.Core;

namespace TagGame.Camera
{
    /// <summary>
    /// Dynamic zoom camera that follows all players.
    /// Exact port of the PyGame Camera class.
    /// </summary>
    public class GameCamera : MonoBehaviour
    {
        private float x, y;
        private float targetX, targetY;
        private float zoom, targetZoom;
        private float baseZoom;
        private float minZoom, maxZoom;
        private float worldWidth, worldHeight;
        private bool initialized;

        public float Zoom => zoom;
        public float X => x;
        public float Y => y;

        public void Initialize(float worldWidth, float worldHeight)
        {
            this.worldWidth = worldWidth;
            this.worldHeight = worldHeight;

            baseZoom = (float)Screen.width / 1920f;
            minZoom = (float)Screen.width / worldWidth;
            maxZoom = baseZoom * GameConstants.CAMERA_MAX_ZOOM_MULTIPLIER;
            zoom = baseZoom;
            targetZoom = baseZoom;
            initialized = true;
        }

        /// <summary>
        /// Update camera to follow given player positions.
        /// Call from GameManager.Update() with all alive player positions.
        /// </summary>
        public void UpdateCamera(Vector2[] playerPositions, Vector2[] playerSizes, float dt)
        {
            if (!initialized || playerPositions == null || playerPositions.Length == 0)
                return;

            float sw = Screen.width;
            float sh = Screen.height;

            // Calculate bounding box of all players with padding
            float padding = GameConstants.CAMERA_PADDING;
            float pMinX = float.MaxValue, pMaxX = float.MinValue;
            float pMinY = float.MaxValue, pMaxY = float.MinValue;

            for (int i = 0; i < playerPositions.Length; i++)
            {
                var pos = playerPositions[i];
                var size = playerSizes[i];
                if (pos.x < pMinX) pMinX = pos.x;
                if (pos.x + size.x > pMaxX) pMaxX = pos.x + size.x;
                if (pos.y < pMinY) pMinY = pos.y;
                if (pos.y + size.y > pMaxY) pMaxY = pos.y + size.y;
            }

            pMinX -= padding;
            pMaxX += padding;
            pMinY -= padding;
            pMaxY += padding;

            // Calculate required zoom
            float spreadX = pMaxX - pMinX;
            float spreadY = pMaxY - pMinY;
            float zoomX = spreadX > 0 ? sw / spreadX : maxZoom;
            float zoomY = spreadY > 0 ? sh / spreadY : maxZoom;
            targetZoom = Mathf.Min(zoomX, zoomY);

            // Update min zoom based on current screen size
            minZoom = sw / worldWidth;
            targetZoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);

            // Smooth zoom interpolation
            zoom += (targetZoom - zoom) * GameConstants.CAMERA_ZOOM_LERP * dt;

            // Calculate visible area
            float viewW = sw / zoom;
            float viewH = sh / zoom;

            // Center on players
            float centerX = (pMinX + pMaxX) / 2f;
            float centerY = (pMinY + pMaxY) / 2f;
            targetX = centerX - viewW / 2f;
            targetY = centerY - viewH / 2f;

            // Clamp to world bounds
            targetX = Mathf.Clamp(targetX, 0, worldWidth - viewW);
            targetY = Mathf.Clamp(targetY, 0, worldHeight - viewH);

            // Smooth position interpolation
            x += (targetX - x) * GameConstants.CAMERA_POSITION_LERP * dt;
            y += (targetY - y) * GameConstants.CAMERA_POSITION_LERP * dt;
        }

        /// <summary>Convert world coordinates to screen pixel coordinates.</summary>
        public Vector2 WorldToScreen(float wx, float wy)
        {
            return new Vector2((wx - x) * zoom, (wy - y) * zoom);
        }

        /// <summary>Get screen-space size from world size.</summary>
        public Vector2 WorldToScreenSize(float ww, float wh)
        {
            return new Vector2(ww * zoom, wh * zoom);
        }

        /// <summary>Get visible world rectangle.</summary>
        public Rect GetVisibleRect()
        {
            float sw = Screen.width;
            float sh = Screen.height;
            float viewW = sw / zoom;
            float viewH = sh / zoom;
            return new Rect(x, y, viewW, viewH);
        }
    }
}
