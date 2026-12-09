namespace Theme.Maui.Models.Drawables
{
    internal sealed class ZoomDrawable : IDrawable
    {
        public double Value { get; set; } = 1d;
        public Color TrackColor { get; set; } = Color.FromArgb("#263552");

        public Color ProgressColor { get; set; } = Color.FromArgb("#806DFF");

        public Color ThumbColor { get; set; } = Color.FromArgb("#A9A1FF");

        public Color ThumbStrokeColor { get; set; } = Color.FromArgb("#E8E8FF");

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
