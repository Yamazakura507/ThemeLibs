using Theme.Maui.Controls;
using Theme.Maui.Platforms.Android;
using Android.Media;

namespace Theme.Maui.Platforms.Android.Models
{
    internal sealed class PreparedListener(ThemeVideoViewHandler owner) : Java.Lang.Object, MediaPlayer.IOnPreparedListener
    {
        public void OnPrepared(MediaPlayer? mp) => owner.OnPrepared(mp);
    }
}
