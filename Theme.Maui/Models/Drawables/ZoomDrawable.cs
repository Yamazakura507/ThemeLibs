namespace Theme.Maui.Models.Drawables
{
    /// <summary>
    /// Renders the zoom track and thumb used by media framing controls.
    /// </summary>
    internal sealed class ZoomDrawable : IDrawable
    {
        /// <summary>
        /// Gets or sets the normalized zoom value represented by the control.
        /// </summary>
        public double Value { get; set; } = 1d;
        /// <summary>
        /// Gets or sets the background color of the zoom track.
        /// </summary>
        public Color TrackColor { get; set; } = Color.FromArgb("#263552");

        /// <summary>
        /// Gets or sets the color of the completed portion of the zoom track.
        /// </summary>
        public Color ProgressColor { get; set; } = Color.FromArgb("#806DFF");

        /// <summary>
        /// Gets or sets the fill color of the zoom thumb.
        /// </summary>
        public Color ThumbColor { get; set; } = Color.FromArgb("#A9A1FF");

        /// <summary>
        /// Gets or sets the outline color of the zoom thumb.
        /// </summary>
        public Color ThumbStrokeColor { get; set; } = Color.FromArgb("#E8E8FF");

        /// <summary>
        /// Draws the zoom track, progress, and thumb.
        /// </summary>
        public void Draw(ICanvas canvas, RectF rect)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return;

            float trackWidth = 6f;
            float x = rect.Center.X - trackWidth / 2f;
            float top = 14f;
            float bottom = rect.Height - 14f;
            float available = Math.Max(1f, bottom - top);
            float progress = (float)((Value - 1d) / 3d);
            float thumbY = bottom - available * progress;

            canvas.FillColor = TrackColor;

            canvas.FillRoundedRectangle(x, top, trackWidth, available, trackWidth / 2f);

            canvas.FillColor = ProgressColor;

            canvas.FillRoundedRectangle(x, thumbY, trackWidth, bottom - thumbY, trackWidth / 2f);

            canvas.FillColor = ThumbColor;

            canvas.FillCircle(rect.Center.X, thumbY, 8f);

            canvas.StrokeColor = ThumbStrokeColor;
            canvas.StrokeSize = 1.5f;

            canvas.DrawCircle(rect.Center.X, thumbY, 8f);
        }
    }
}
