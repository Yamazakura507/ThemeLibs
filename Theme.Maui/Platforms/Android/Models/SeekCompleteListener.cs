using Theme.Maui.Controls;
using Android.Media;

namespace Theme.Maui.Platforms.Android.Models
{
    /// <summary>
    /// Forwards Android MediaPlayer seek-completed events to the owning video view handler.
    /// </summary>
    internal sealed class SeekCompleteListener(ThemeVideoViewHandler owner) : Java.Lang.Object, MediaPlayer.IOnSeekCompleteListener
    {
        /// <summary>
        /// Forwards the native media player's seek-completed callback to the owning media view.
        /// </summary>
        public void OnSeekComplete(MediaPlayer? mp) => owner.OnSeekComplete(mp);
    }
}
