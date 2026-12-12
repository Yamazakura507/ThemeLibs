using Theme.Controls.Maui.Enums;

namespace Theme.Controls.Maui.Drawables
{
    /// <summary>
    /// Draws the visual track and thumb used by the themed slider control.
    /// </summary>
    internal sealed class SliderDrawing(ThemeSlider owner) : IDrawable
    {
        /// <summary>
        /// Draws the slider track, filled range, and thumb within the supplied bounds.
        /// </summary>
        public void Draw(ICanvas canvas, RectF bounds)
        {
            float left = 10, right = Math.Max(11, bounds.Width - 10), centerY = bounds.Height / 2;
            float ratio = (float)Math.Clamp((owner.Value - owner.Minimum) / Math.Max(0.0001, owner.Maximum - owner.Minimum), 0, 1);
            float thumbX = left + (right - left) * ratio;
            canvas.FillColor = Color.FromArgb("#354258");

            canvas.FillRoundedRectangle(left, centerY - 3, right - left, 6, 3);

            canvas.FillColor = owner.AccentColor;

            canvas.FillRoundedRectangle(left, centerY - 3, Math.Max(0, thumbX - left), 6, 3);

            canvas.FillColor = Colors.White;

            canvas.FillCircle(thumbX, centerY, owner.Variant == ThemeControlVariant.Candy ? 8 : 7);

            if (owner.Variant is ThemeControlVariant.Glass or ThemeControlVariant.Candy)
            {
                canvas.StrokeColor = owner.AccentColor.WithAlpha(.55f);
                canvas.StrokeSize = 2;

                canvas.DrawCircle(thumbX, centerY, 10);
            }
        }
    }
}
