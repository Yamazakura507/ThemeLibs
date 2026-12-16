namespace Theme.Maui.Models.Drawables
{
    /// <summary>
    /// Renders the vector-style icon used by settings controls.
    /// </summary>
    internal sealed class SettingsIconDrawable(string name, Color color) : IDrawable
    {
        /// <summary>
        /// Draws the settings icon glyph inside the supplied rectangle.
        /// </summary>
        public void Draw(ICanvas canvas, RectF rect)
        {
            float s = MathF.Min(rect.Width, rect.Height);
            float x = rect.Left + (rect.Width - s) / 2f;
            float y = rect.Top + (rect.Height - s) / 2f;
            float u = s / 24f;

            canvas.SaveState();
            canvas.Translate(x, y);
            canvas.Scale(u, u);

            canvas.StrokeColor = color;
            canvas.FillColor = color;
            canvas.StrokeSize = 1.8f;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeLineJoin = LineJoin.Round;

            switch (name.ToLowerInvariant())
            {
                case "add-audio":
                    canvas.DrawRoundedRectangle(4, 2.5f, 15, 19, 2.2f);
                    canvas.DrawLine(8, 6, 14, 6);
                    canvas.DrawLine(8, 9, 14, 9);
                    canvas.DrawLine(13, 11, 13, 17);
                    canvas.DrawLine(13, 11, 17, 10);
                    canvas.FillCircle(10, 17, 2);
                    canvas.FillCircle(15.5f, 16, 2);
                    canvas.DrawLine(8, 20, 10, 20);
                    break;
                case "add-video":
                    canvas.DrawRoundedRectangle(3, 3, 18, 18, 2.2f);

                    PathF addVideo = new();

                    addVideo.MoveTo(9, 8);
                    addVideo.LineTo(16, 12);
                    addVideo.LineTo(9, 16);
                    addVideo.Close();
                    canvas.FillPath(addVideo);
                    break;
                case "visualizer-bars":
                    DrawBars(canvas, 0, false);
                    break;
                case "visualizer-mirror":
                    DrawBars(canvas, 0, true);
                    break;
                case "visualizer-wave":
                    DrawWave(canvas, 12, 6);
                    break;
                case "visualizer-radial":
                    canvas.DrawCircle(12, 12, 3);

                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * MathF.Tau / 12;

                        canvas.DrawLine(12 + MathF.Cos(a) * 5, 12 + MathF.Sin(a) * 5, 12 + MathF.Cos(a) * 9, 12 + MathF.Sin(a) * 9);
                    }
                    break;
                case "visualizer-dots":
                    for (int i = 0; i < 7; i++)
                    {
                        float dotY = 6 + i * 2;
                        float dotX = 5 + MathF.Abs(3 - i) * 2;

                        canvas.FillCircle(dotX, dotY, 1.7f);
                        canvas.FillCircle(24 - dotX, dotY, 1.7f);
                    }
                    break;
                case "visualizer-spectrum":
                    DrawBars(canvas, 1, false);
                    break;
                case "visualizer-liquid":
                    for (int i = 0; i < 3; i++)
                    {
                        PathF liquid = new();
                        float liquidY = 8 + i * 4;

                        liquid.MoveTo(2, liquidY + 3);
                        liquid.CurveTo(6, liquidY - 4, 9, liquidY + 7, 13, liquidY);
                        liquid.CurveTo(17, liquidY - 6, 20, liquidY + 5, 22, liquidY - 1);
                        canvas.DrawPath(liquid);
                    }
                    break;
                case "artwork-center":
                case "artwork-left":
                case "artwork-right":
                case "artwork-fill":
                    canvas.DrawRoundedRectangle(2.5f, 4, 19, 16, 2);

                    if (name.Equals("artwork-center", StringComparison.OrdinalIgnoreCase)) canvas.FillRoundedRectangle(9, 7, 6, 10, 1.4f);
                    else if (name.Equals("artwork-left", StringComparison.OrdinalIgnoreCase)) canvas.FillRoundedRectangle(4, 7, 6, 10, 1.4f);
                    else if (name.Equals("artwork-right", StringComparison.OrdinalIgnoreCase)) canvas.FillRoundedRectangle(14, 7, 6, 10, 1.4f);
                    else
                    {
                        canvas.FillRoundedRectangle(4, 6, 16, 12, 1.5f);

                        canvas.StrokeColor = Color.FromArgb("#17213B");

                        canvas.DrawLine(6, 16, 11, 11);
                        canvas.DrawLine(11, 11, 15, 15);
                    }
                    break;
                case "none":
                    canvas.DrawCircle(12, 12, 8);
                    canvas.DrawLine(6, 18, 18, 6);
                    break;
                case "appearance":
                case "palette":
                    canvas.DrawCircle(12, 12, 8.5f);
                    canvas.FillCircle(8, 8, 1.5f);
                    canvas.FillCircle(15.5f, 7.5f, 1.5f);
                    canvas.FillCircle(8.5f, 15.5f, 1.5f);
                    canvas.FillCircle(15.5f, 15, 1.5f);
                    break;
                case "effects":
                case "sparkles":
                    Star(canvas, 12, 9, 6, 2.2f);
                    Star(canvas, 5, 17, 2.7f, 1.1f);
                    Star(canvas, 19, 17, 2.2f, 1f);
                    break;
                case "interface":
                    canvas.DrawRoundedRectangle(3, 3, 18, 18, 4);
                    canvas.DrawLine(3, 9, 21, 9);
                    canvas.DrawCircle(8, 15, 2);
                    canvas.DrawLine(13, 14, 18, 14);
                    canvas.DrawLine(13, 18, 18, 18);
                    break;
                case "text":
                    canvas.DrawLine(4, 5, 20, 5);
                    canvas.DrawLine(12, 5, 12, 19);
                    canvas.DrawLine(8, 19, 16, 19);
                    canvas.DrawLine(6, 9, 10, 9);
                    canvas.DrawLine(14, 9, 18, 9);
                    break;
                case "wallpaper":
                    canvas.DrawRoundedRectangle(2.5f, 4, 19, 16, 2.5f);
                    canvas.DrawCircle(8, 10, 1.5f);
                    canvas.DrawLine(4, 17, 10, 12);
                    canvas.DrawLine(10, 12, 14, 16);
                    canvas.DrawLine(14, 16, 18, 11);
                    break;
                case "formats":
                    canvas.DrawRoundedRectangle(5, 2.5f, 14, 19, 2);
                    canvas.DrawLine(8, 8, 16, 8);
                    canvas.DrawLine(8, 12, 16, 12);
                    canvas.DrawLine(8, 16, 13, 16);
                    break;
                case "storage":
                case "folder":
                    canvas.DrawRoundedRectangle(2.5f, 6, 19, 14, 2.2f);
                    canvas.DrawLine(3, 9, 21, 9);
                    canvas.DrawLine(4, 5, 10, 5);
                    canvas.DrawLine(10, 5, 12, 7);
                    break;
                case "audio":
                case "equalizer":
                    for (int i = 0; i < 5; i++)
                    {
                        float h = new[] { 7f, 14f, 10f, 18f, 8f }[i];

                        canvas.DrawLine(4 + i * 4, 20 - h, 4 + i * 4, 20);
                    }
                    break;
                case "solid":
                case "color":
                    canvas.FillCircle(12, 12, 7.5f);
                    break;
                case "gradient":
                    canvas.DrawRoundedRectangle(3, 5, 18, 14, 3);
                    canvas.DrawLine(6, 16, 18, 8);
                    canvas.DrawLine(6, 8, 18, 16);
                    break;
                case "image":
                    canvas.DrawRoundedRectangle(2.5f, 4.5f, 19, 15, 2);
                    canvas.DrawCircle(8, 9, 1.5f);

                    PathF hill = new();

                    hill.MoveTo(4, 17);
                    hill.LineTo(9, 12);
                    hill.LineTo(12, 15);
                    hill.LineTo(16, 10);
                    hill.LineTo(20, 17);
                    canvas.DrawPath(hill);
                    break;
                case "video":
                    canvas.DrawRoundedRectangle(2.5f, 5, 19, 14, 2.2f);

                    PathF play = new();

                    play.MoveTo(10, 9);
                    play.LineTo(16, 12);
                    play.LineTo(10, 15);
                    play.Close();
                    canvas.FillPath(play);
                    break;
                case "youtube":
                    canvas.DrawRoundedRectangle(2, 5, 20, 14, 4);

                    PathF triangle = new();

                    triangle.MoveTo(10, 9);
                    triangle.LineTo(16, 12);
                    triangle.LineTo(10, 15);
                    triangle.Close();
                    canvas.FillPath(triangle);
                    break;
                case "trim":
                    canvas.DrawLine(3, 5, 3, 19);
                    canvas.DrawLine(21, 5, 21, 19);
                    canvas.DrawLine(3, 12, 21, 12);
                    canvas.DrawLine(7, 9, 7, 15);
                    canvas.DrawLine(17, 9, 17, 15);
                    break;
                case "zoom":
                    canvas.DrawCircle(10, 10, 6.5f);
                    canvas.DrawLine(15, 15, 21, 21);
                    canvas.DrawLine(10, 6.5f, 10, 13.5f);
                    canvas.DrawLine(6.5f, 10, 13.5f, 10);
                    break;
                case "blur":
                    canvas.DrawCircle(12, 12, 2);
                    canvas.DrawCircle(12, 12, 6);
                    canvas.DrawCircle(12, 12, 9);
                    break;
                case "snow":
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * MathF.Tau / 3;
                        float dx = MathF.Cos(a) * 8, dy = MathF.Sin(a) * 8;

                        canvas.DrawLine(12 - dx, 12 - dy, 12 + dx, 12 + dy);
                    }
                    break;
                case "rain":
                    for (int i = 0; i < 4; i++) canvas.DrawLine(5 + i * 5, 5 + (i % 2) * 2, 3 + i * 5, 17 + (i % 2) * 2);
                    break;
                case "matrixrain":
                    for (int i = 0; i < 3; i++)
                    {
                        canvas.DrawLine(5 + i * 7, 4, 5 + i * 7, 20);
                        canvas.FillRectangle(3 + i * 7, 7 + i % 2 * 4, 4, 2);
                    }
                    break;
                case "matrix-digits":
                    canvas.DrawRoundedRectangle(3, 5, 7, 14, 1.4f);
                    canvas.DrawLine(15, 8, 18, 5);
                    canvas.DrawLine(18, 5, 18, 19);
                    canvas.DrawLine(14, 19, 21, 19);
                    break;
                case "matrix-blocks":
                    canvas.FillRoundedRectangle(4, 5, 5, 5, 1);
                    canvas.FillRoundedRectangle(11, 5, 5, 5, 1);
                    canvas.FillRoundedRectangle(18, 5, 3, 5, 1);
                    canvas.FillRoundedRectangle(4, 12, 5, 5, 1);
                    canvas.FillRoundedRectangle(11, 12, 5, 5, 1);
                    canvas.FillRoundedRectangle(18, 12, 3, 5, 1);
                    break;
                case "stars":
                case "fireflies":
                case "dust":
                case "particles":
                case "bokeh":
                    canvas.FillCircle(6, 8, 1.7f);
                    canvas.FillCircle(15, 6, 1.3f);
                    canvas.FillCircle(18, 15, 2.2f);
                    canvas.FillCircle(8, 17, 1.1f);
                    Star(canvas, 12, 12, 4, 1.2f);
                    break;
                case "aurora":
                    for (int i = 0; i < 3; i++)
                    {
                        PathF curtain = new();
                        float xx = 5 + i * 7;

                        curtain.MoveTo(xx, 3);
                        curtain.CurveTo(xx - 4, 8, xx + 4, 14, xx, 21);

                        canvas.StrokeSize = i == 1 ? 3f : 2f;

                        canvas.DrawPath(curtain);
                    }
                    break;
                case "wavelines":
                case "gradientflow":
                case "gradientripple":
                    for (int i = 0; i < 3; i++)
                    {
                        PathF wave = new();

                        float yy = 7 + i * 5;

                        wave.MoveTo(2, yy);
                        wave.CurveTo(7, yy - 5, 10, yy + 5, 15, yy);
                        wave.CurveTo(18, yy - 3, 20, yy + 2, 22, yy);
                        canvas.DrawPath(wave);
                    }
                    break;
                case "neongrid":
                case "scanlines":
                    for (int i = 0; i < 4; i++) canvas.DrawLine(3, 6 + i * 4, 21, 6 + i * 4);

                    canvas.DrawLine(8, 4, 8, 20);
                    canvas.DrawLine(16, 4, 16, 20);
                    break;
                case "noise":
                    for (int i = 0; i < 8; i++) canvas.FillCircle(4 + (i * 7 % 17), 4 + (i * 11 % 17), 0.9f);
                    break;
                case "lightrays":
                    Star(canvas, 12, 12, 8, 1.2f);
                    canvas.DrawLine(3, 3, 7, 7);
                    canvas.DrawLine(17, 17, 21, 21);
                    break;
                case "highlights":
                    canvas.StrokeSize = 3f;

                    canvas.DrawLine(2, 17, 9, 10);
                    canvas.DrawLine(8, 19, 15, 12);
                    canvas.DrawLine(14, 20, 21, 13);

                    canvas.StrokeSize = 1f;
                    break;
                case "lightflares":
                    Star(canvas, 12, 12, 9, 1.8f);
                    canvas.DrawCircle(12, 12, 5);
                    canvas.DrawCircle(19, 6, 1.5f);
                    break;
                case "vignette":
                    canvas.DrawRoundedRectangle(3, 3, 18, 18, 3);
                    canvas.DrawRoundedRectangle(6, 6, 12, 12, 2);
                    break;
                case "orbitrings":
                    canvas.DrawEllipse(3, 8, 18, 8);
                    canvas.DrawEllipse(7, 3, 10, 18);
                    canvas.FillCircle(18, 8, 1.8f);
                    break;
                case "softglow":
                    canvas.DrawCircle(12, 12, 8);
                    canvas.DrawCircle(12, 12, 4);
                    canvas.FillCircle(12, 12, 1.8f);
                    break;
                case "gradienthuecycle":
                    canvas.DrawCircle(12, 12, 8);
                    canvas.DrawLine(12, 4, 12, 20);
                    canvas.DrawLine(4, 12, 20, 12);
                    break;
                case "gradientpulse":
                    canvas.DrawCircle(12, 12, 8);
                    canvas.DrawCircle(12, 12, 4);
                    break;
                case "back":
                    canvas.DrawLine(20, 12, 5, 12);
                    canvas.DrawLine(11, 6, 5, 12);
                    canvas.DrawLine(11, 18, 5, 12);
                    break;
                default:
                    canvas.DrawRoundedRectangle(4, 4, 16, 16, 3);
                    canvas.DrawLine(7, 12, 17, 12);
                    break;
            }

            canvas.RestoreState();
        }

        private static void DrawBars(ICanvas canvas, int variant, bool mirrored)
        {
            float[] heights = variant == 1 ? [5, 9, 14, 7, 17, 11, 6] : [7, 14, 10, 18, 8, 15, 6];

            for (int i = 0; i < heights.Length; i++)
            {
                float x = 4 + i * 2.7f;
                float height = heights[i] * 0.62f;

                if (mirrored)
                {
                    canvas.DrawLine(x, 12 - height, x, 12 + height);
                    canvas.DrawLine(x + 1, 12 - height, x + 1, 12 + height);
                }
                else canvas.DrawLine(x, 20 - height, x, 20);
            }
        }

        private static void DrawWave(ICanvas canvas, float centerY, float amplitude)
        {
            PathF wave = new();

            wave.MoveTo(2, centerY);
            wave.CurveTo(5, centerY - amplitude, 7, centerY - amplitude, 10, centerY);
            wave.CurveTo(13, centerY + amplitude, 15, centerY + amplitude, 18, centerY);
            wave.CurveTo(20, centerY - amplitude * .7f, 21, centerY - amplitude * .7f, 22, centerY);
            canvas.DrawPath(wave);
        }

        private static void Star(ICanvas canvas, float cx, float cy, float outer, float inner)
        {
            PathF path = new();

            for (int i = 0; i < 8; i++)
            {
                float a = -MathF.PI / 2 + i * MathF.PI / 4;
                float r = i % 2 == 0 ? outer : inner;
                float px = cx + MathF.Cos(a) * r;
                float py = cy + MathF.Sin(a) * r;

                if (i == 0) path.MoveTo(px, py);
                else path.LineTo(px, py);
            }

            path.Close();
            canvas.DrawPath(path);
        }
    }
}
