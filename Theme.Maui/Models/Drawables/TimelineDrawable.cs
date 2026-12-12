namespace Theme.Maui.Models.Drawables
{
    /// <summary>
    /// Renders the timeline and trim handles used by media editing controls.
    /// </summary>
    internal sealed class TimelineDrawable : IDrawable
    {
        /// <summary>
        /// Gets or sets the maximum duration represented by the timeline.
        /// </summary>
        public float MaximumSeconds { get; set; } = 600;

        /// <summary>
        /// Gets or sets the selected trim range start in seconds.
        /// </summary>
        public float StartSeconds { get; set; }

        /// <summary>
        /// Gets or sets the selected trim range end in seconds.
        /// </summary>
        public float EndSeconds { get; set; }

        /// <summary>
        /// Draws the media trim timeline and its start and end handles.
        /// </summary>
        public void Draw(ICanvas c, RectF r)
        {
            float left = r.Left + 18;
            float right = r.Right - 18;
            float top = r.Top + 18;
            float height = 28;
            float width = Math.Max(1, right - left);
            float start = left + StartSeconds / MaximumSeconds * width;
            float endTime = EndSeconds <= 0 ? MaximumSeconds : EndSeconds;
            float end = left + endTime / MaximumSeconds * width;

            c.FillColor = Color.FromArgb("#131B2B");

            c.FillRoundedRectangle(left, top, width, height, 7);

            c.FillColor = Color.FromArgb("#28344A");

            for (int i = 0; i < 10; i++)
            {
                float frameX = left + 4 + i * (width - 8) / 10;

                c.FillRoundedRectangle(frameX, top + 5, Math.Max(2, width / 13), height - 10, 2);
            }

            c.FillColor = Color.FromArgb("#6476C9").WithAlpha(0.18f);

            c.FillRoundedRectangle(start, top, Math.Max(0, end - start), height, 5);

            c.FillColor = Color.FromArgb("#8EA1FF").WithAlpha(0.9f);

            c.FillRectangle(start, top + 1, Math.Max(1, end - start), 2);
            c.FillRectangle(start, top + height - 3, Math.Max(1, end - start), 2);

            c.StrokeColor = Color.FromArgb("#677895");
            c.StrokeSize = 1;

            for (int i = 0; i <= 10; i++)
            {
                float x = left + width * i / 10f;

                c.DrawLine(x, top + height + 5, x, top + height + (i % 5 == 0 ? 13 : 9));
            }

            DrawHandle(c, start, top - 4, Color.FromArgb("#C5CEFF"));
            DrawHandle(c, end, top - 4, Color.FromArgb("#C5CEFF"));

            c.FontColor = Color.FromArgb("#A7B6D4");
            c.FontSize = 9;

            c.DrawString(Format(StartSeconds), left, r.Bottom - 14, 54, 12, HorizontalAlignment.Left, VerticalAlignment.Center);
            c.DrawString(EndSeconds <= 0 ? "КОНЕЦ" : Format(EndSeconds), right - 54, r.Bottom - 14, 54, 12, HorizontalAlignment.Right, VerticalAlignment.Center);
        }

        private static void DrawHandle(ICanvas c, float x, float y, Color color)
        {
            c.FillColor = color;

            c.FillRoundedRectangle(x - 5, y, 10, 38, 4);

            c.FillColor = Color.FromArgb("#252E46");

            c.FillRoundedRectangle(x - 1, y + 9, 2, 20, 1);
        }

        private static string Format(float seconds)
        {
            TimeSpan t = TimeSpan.FromSeconds(Math.Max(0, seconds));

            return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"mm\:ss");
        }
    }
}
