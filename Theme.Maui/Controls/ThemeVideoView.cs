namespace Theme.Maui.Controls;

/// <summary>
/// Native video surface with loop, mute and trim-range controls.
/// </summary>
public sealed class ThemeVideoView : View
{
    public static readonly BindableProperty SourceProperty = 
        BindableProperty.Create(nameof(Source), typeof(string), typeof(ThemeVideoView), null);
    
    public static readonly BindableProperty IsMutedProperty = 
        BindableProperty.Create(nameof(IsMuted), typeof(bool), typeof(ThemeVideoView), true);
    
    public static readonly BindableProperty IsLoopingProperty = 
        BindableProperty.Create(nameof(IsLooping), typeof(bool), typeof(ThemeVideoView), true);
    
    public static readonly BindableProperty IsPlayingProperty = 
        BindableProperty.Create(nameof(IsPlaying), typeof(bool), typeof(ThemeVideoView), false);
    
    public static readonly BindableProperty StartTimeSecondsProperty = 
        BindableProperty.Create(nameof(StartTimeSeconds), typeof(float), typeof(ThemeVideoView), 0f);
    
    public static readonly BindableProperty EndTimeSecondsProperty = 
        BindableProperty.Create(nameof(EndTimeSeconds), typeof(float), typeof(ThemeVideoView), 0f);
    
    public static readonly BindableProperty PositionSecondsProperty = 
        BindableProperty.Create(nameof(PositionSeconds), typeof(float), typeof(ThemeVideoView), 0f);

    public string? Source 
    { 
        get => (string?)GetValue(SourceProperty); 
        set => SetValue(SourceProperty, value); 
    }
    
    public bool IsMuted 
    { 
        get => (bool)GetValue(IsMutedProperty); 
        set => SetValue(IsMutedProperty, value); 
    }
   
    public bool IsLooping 
    { 
        get => (bool)GetValue(IsLoopingProperty); 
        set => SetValue(IsLoopingProperty, value); 
    }
    
    public bool IsPlaying 
    { 
        get => (bool)GetValue(IsPlayingProperty); 
        set => SetValue(IsPlayingProperty, value); 
    }
    
    public float StartTimeSeconds 
    { 
        get => (float)GetValue(StartTimeSecondsProperty); 
        set => SetValue(StartTimeSecondsProperty, value); 
    }
    
    public float EndTimeSeconds 
    { 
        get => (float)GetValue(EndTimeSecondsProperty); 
        set => SetValue(EndTimeSecondsProperty, value); 
    }

    /// <summary>
    /// Current native playback position in seconds, updated by the platform handler.
    /// </summary>
    public float PositionSeconds 
    { 
        get => (float)GetValue(PositionSecondsProperty); 
        set => SetValue(PositionSecondsProperty, value); 
    }
}