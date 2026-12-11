using UnityEngine;

namespace MergingBlocks.Game.UI
{
    // Where the game scene's bottom UI sits, in reference pixels of the 1080x1920 canvas: the one place
    // these numbers live. The powerup buttons are placed from them (PowerupBarView at runtime, the setup
    // menu in the editor), and GamePresenter converts them to world units to keep the tray clear of them.
    public static class HudLayout
    {
        // Gap between the bottom of the safe area and the powerup band.
        public const float BottomMargin = 50f;

        // Height of the band the powerup buttons sit in; the buttons must not be taller than this.
        public const float PowerupBandHeight = 140f;

        // Vertical centre of a powerup button, from the bottom of the safe area.
        public const float PowerupCenterY = BottomMargin + PowerupBandHeight * 0.5f;

        // World units covered by this many canvas pixels, seen through the camera. The canvas scaler
        // blends width and height, so this is not a fixed ratio: it changes with the screen's shape.
        public static float ToWorld(float canvasPixels, Canvas canvas, Camera camera)
        {
            float screenPixels = canvasPixels * canvas.scaleFactor;
            return screenPixels * camera.orthographicSize * 2f / Mathf.Max(1, camera.pixelHeight);
        }
    }
}
