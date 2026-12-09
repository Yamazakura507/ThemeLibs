using Theme.Maui.Controls;
using Theme.Maui.Platforms.Android;
using Android.Media;

namespace Theme.Maui.Platforms.Android.Models
{
    internal sealed class SeekCompleteListener(ThemeVideoViewHandler owner) : Java.Lang.Object, MediaPlayer.IOnSeekCompleteListener
    {
        public void OnSeekComplete(MediaPlayer? mp) => owner.OnSeekComplete(mp);
    }
}
