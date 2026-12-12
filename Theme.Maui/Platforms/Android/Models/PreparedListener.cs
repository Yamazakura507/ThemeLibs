using Theme.Maui.Controls;
using Android.Media;

namespace Theme.Maui.Platforms.Android.Models
{
    /// <summary>
    /// Forwards Android MediaPlayer prepared events to the owning video view handler.
    /// </summary>
    internal sealed class PreparedListener(ThemeVideoViewHandler owner) : Java.Lang.Object, MediaPlayer.IOnPreparedListener
    {
        /// <summary>
        /// Forwards the native media player
        /// </summary>
        public void OnPrepared(MediaPlayer? mp) => owner.OnPrepared(mp);
    }
}
