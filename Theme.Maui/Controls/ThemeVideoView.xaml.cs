namespace Theme.Maui.Controls;

/// <summary>
/// Native video surface with loop, mute and trim-range controls.
/// </summary>
public sealed partial class ThemeVideoView : View
{
    /// <summary>
    /// Initializes the native video surface.
    /// </summary>
    public ThemeVideoView() => InitializeComponent();

    /// <summary>
    /// Identifies the bindable property associated with Source.
    /// </summary>
    public static readonly BindableProperty SourceProperty = 
        BindableProperty.Create(nameof(Source), typeof(string), typeof(ThemeVideoView), null);
    
    /// <summary>
    /// Identifies the bindable property associated with IsMuted.
    /// </summary>
    public static readonly BindableProperty IsMutedProperty = 
        BindableProperty.Create(nameof(IsMuted), typeof(bool), typeof(ThemeVideoView), true);
    
    /// <summary>
    /// Identifies the bindable property associated with IsLooping.
    /// </summary>
    public static readonly BindableProperty IsLoopingProperty = 
        BindableProperty.Create(nameof(IsLooping), typeof(bool), typeof(ThemeVideoView), true);
    
    /// <summary>
    /// Identifies the bindable property associated with IsPlaying.
    /// </summary>
    public static readonly BindableProperty IsPlayingProperty = 
        BindableProperty.Create(nameof(IsPlaying), typeof(bool), typeof(ThemeVideoView), false);
    
    /// <summary>
    /// Identifies the bindable property associated with StartTimeSeconds.
    /// </summary>
    public static readonly BindableProperty StartTimeSecondsProperty = 
        BindableProperty.Create(nameof(StartTimeSeconds), typeof(float), typeof(ThemeVideoView), 0f);
    
    /// <summary>
    /// Identifies the bindable property associated with EndTimeSeconds.
    /// </summary>
    public static readonly BindableProperty EndTimeSecondsProperty = 
        BindableProperty.Create(nameof(EndTimeSeconds), typeof(float), typeof(ThemeVideoView), 0f);
    
    /// <summary>
    /// Identifies the bindable property associated with PositionSeconds.
    /// </summary>
    public static readonly BindableProperty PositionSecondsProperty = 
        BindableProperty.Create(nameof(PositionSeconds), typeof(float), typeof(ThemeVideoView), 0f);

    /// <summary>
    /// Gets the source value.
    /// </summary>
    public string? Source 
    { 
        get => (string?)GetValue(SourceProperty); 
        set => SetValue(SourceProperty, value); 
    }
    
    /// <summary>
    /// Gets the is muted value.
    /// </summary>
    public bool IsMuted 
    { 
        get => (bool)GetValue(IsMutedProperty); 
        set => SetValue(IsMutedProperty, value); 
    }
   
    /// <summary>
    /// Gets the is looping value.
    /// </summary>
    public bool IsLooping 
    { 
        get => (bool)GetValue(IsLoopingProperty); 
        set => SetValue(IsLoopingProperty, value); 
    }
    
    /// <summary>
    /// Gets the is playing value.
    /// </summary>
    public bool IsPlaying 
    { 
        get => (bool)GetValue(IsPlayingProperty); 
        set => SetValue(IsPlayingProperty, value); 
    }
    
    /// <summary>
    /// Gets the start time seconds value.
    /// </summary>
    public float StartTimeSeconds 
    { 
        get => (float)GetValue(StartTimeSecondsProperty); 
        set => SetValue(StartTimeSecondsProperty, value); 
    }
    
    /// <summary>
    /// Gets the end time seconds value.
    /// </summary>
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
