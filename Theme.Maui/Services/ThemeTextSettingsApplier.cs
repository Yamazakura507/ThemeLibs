using System.Runtime.CompilerServices;
using Theme.Maui.Models;
using ThemeCoreLib.Models;

namespace Theme.Maui.Services;

/// <summary>
/// Applies typography settings to loaded application visual trees.
/// </summary>
internal static class ThemeTextSettingsApplier
{
    private static readonly ConditionalWeakTable<BindableObject, TextBaseline> Baselines = new();
    private static readonly ConditionalWeakTable<BindableObject, AppliedTextSettingsState> AppliedSettings = new();
    private static readonly ConditionalWeakTable<VisualElement, VisualTreeHookState> VisualTreeHooks = new();
    private static ThemeTextSettings? lastAppliedSettings;

    /// <summary>
    /// Maps a portable font-family selection to fonts installed by the current platform.
    /// </summary>
    internal static string ResolveFontFamily(this string? family)
    {
        bool android = OperatingSystem.IsAndroid();

        return family switch
        {
            "Serif" => android ? "serif" : "Georgia",
            "Monospace" => android ? "monospace" : "Consolas",
            _ => android ? "Roboto" : "Segoe UI"
        };
    }

    /// <summary>
    /// Applies typography to all currently loaded application windows.
    /// </summary>
    internal static void Apply(this ThemeTextSettings source)
    {
        Application? application = Application.Current;

        if (application is null) return;

        ThemeTextSettings settings = source.Normalize();
        lastAppliedSettings = settings;

        foreach (Window window in application.Windows)
        {
            if (window.Page is VisualElement root) root.ApplyToTree(settings);
        }
    }

    /// <summary>
    /// Applies typography to a visual tree created after the last global theme update.
    /// </summary>
    internal static void ApplyToTree(this VisualElement root, ThemeTextSettings source)
    {
        ArgumentNullException.ThrowIfNull(root);

        ThemeTextSettings settings = source.Normalize();
        lastAppliedSettings = settings;

        root.HookVisualTree();

        string fontFamily = settings.FontFamily.ResolveFontFamily();
        double scale = settings.FontSize / 14d;

        root.ApplyToElement(settings, fontFamily, scale);

        VisualElement[] descendants = root.GetVisualTreeDescendants().OfType<VisualElement>().ToArray();

        foreach (VisualElement element in descendants) element.ApplyToElement(settings, fontFamily, scale);
    }

    private static void HookVisualTree(this VisualElement root)
    {
        VisualTreeHooks.GetValue(root, element =>
        {
            VisualTreeHookState state = new();
            EventHandler<ElementEventArgs> handler = (_, args) =>
            {
                if (args.Element is not VisualElement added || lastAppliedSettings is not ThemeTextSettings currentSettings) return;

                Application.Current?.Dispatcher.Dispatch(() => added.ApplyToTree(currentSettings));
            };

            state.DescendantAddedHandler = handler;
            element.DescendantAdded += handler;

            return state;
        });
    }

    /// <summary>
    /// Applies typography to a preview label using the same baseline as other labels.
    /// </summary>
    internal static void ApplyToLabel(this Label label, ThemeTextSettings source)
    {
        ArgumentNullException.ThrowIfNull(label);

        ThemeTextSettings settings = source.Normalize();

        if (!label.MarkSettingsApplied(settings)) return;

        TextBaseline baseline = label.GetBaseline(label.FontSize, label.FontAttributes, label.TextDecorations);
        double scale = settings.FontSize / 14d;

        label.FontSize = Math.Clamp(baseline.FontSize * scale, 8d, 30d);
        label.FontFamily = settings.FontFamily.ResolveFontFamily();
        label.FontAttributes = baseline.Attributes.AddEmphasis(settings);
        label.TextDecorations = baseline.Decorations
            | (settings.IsUnderlined ? TextDecorations.Underline : TextDecorations.None)
            | (settings.IsStrikethrough ? TextDecorations.Strikethrough : TextDecorations.None);
    }

    private static void ApplyToElement(this VisualElement element, ThemeTextSettings settings, string fontFamily, double scale)
    {
        switch (element)
        {
            case Label label:
                label.ApplyToLabel(settings);
                break;
            case Button button:
                if (!button.MarkSettingsApplied(settings)) break;

                TextBaseline buttonBaseline = button.GetBaseline(button.FontSize, button.FontAttributes);
                button.FontSize = Math.Clamp(buttonBaseline.FontSize * scale, 8d, 28d);
                button.FontFamily = fontFamily;
                button.FontAttributes = buttonBaseline.Attributes.AddEmphasis(settings);
                break;
            case Entry entry:
                if (!entry.MarkSettingsApplied(settings)) break;

                TextBaseline entryBaseline = entry.GetBaseline(entry.FontSize, entry.FontAttributes);
                entry.FontSize = Math.Clamp(entryBaseline.FontSize * scale, 8d, 28d);
                entry.FontFamily = fontFamily;
                entry.FontAttributes = entryBaseline.Attributes.AddEmphasis(settings);
                break;
            case Editor editor:
                if (!editor.MarkSettingsApplied(settings)) break;

                TextBaseline editorBaseline = editor.GetBaseline(editor.FontSize, editor.FontAttributes);
                editor.FontSize = Math.Clamp(editorBaseline.FontSize * scale, 8d, 28d);
                editor.FontFamily = fontFamily;
                editor.FontAttributes = editorBaseline.Attributes.AddEmphasis(settings);
                break;
            case Picker picker:
                if (!picker.MarkSettingsApplied(settings)) break;

                TextBaseline pickerBaseline = picker.GetBaseline(picker.FontSize, picker.FontAttributes);
                picker.FontSize = Math.Clamp(pickerBaseline.FontSize * scale, 8d, 28d);
                picker.FontFamily = fontFamily;
                picker.FontAttributes = pickerBaseline.Attributes.AddEmphasis(settings);
                break;
            case SearchBar searchBar:
                if (!searchBar.MarkSettingsApplied(settings)) break;

                TextBaseline searchBaseline = searchBar.GetBaseline(searchBar.FontSize, searchBar.FontAttributes);
                searchBar.FontSize = Math.Clamp(searchBaseline.FontSize * scale, 8d, 28d);
                searchBar.FontFamily = fontFamily;
                searchBar.FontAttributes = searchBaseline.Attributes.AddEmphasis(settings);
                break;
            case RadioButton radioButton:
                if (!radioButton.MarkSettingsApplied(settings)) break;

                TextBaseline radioBaseline = radioButton.GetBaseline(radioButton.FontSize, radioButton.FontAttributes);
                radioButton.FontSize = Math.Clamp(radioBaseline.FontSize * scale, 8d, 28d);
                radioButton.FontFamily = fontFamily;
                radioButton.FontAttributes = radioBaseline.Attributes.AddEmphasis(settings);
                break;
            case DatePicker datePicker:
                if (!datePicker.MarkSettingsApplied(settings)) break;

                TextBaseline dateBaseline = datePicker.GetBaseline(datePicker.FontSize, datePicker.FontAttributes);
                datePicker.FontSize = Math.Clamp(dateBaseline.FontSize * scale, 8d, 28d);
                datePicker.FontFamily = fontFamily;
                datePicker.FontAttributes = dateBaseline.Attributes.AddEmphasis(settings);
                break;
            case TimePicker timePicker:
                if (!timePicker.MarkSettingsApplied(settings)) break;

                TextBaseline timeBaseline = timePicker.GetBaseline(timePicker.FontSize, timePicker.FontAttributes);
                timePicker.FontSize = Math.Clamp(timeBaseline.FontSize * scale, 8d, 28d);
                timePicker.FontFamily = fontFamily;
                timePicker.FontAttributes = timeBaseline.Attributes.AddEmphasis(settings);
                break;
        }
    }

    private static bool MarkSettingsApplied(this BindableObject target, ThemeTextSettings settings)
    {
        AppliedTextSettingsState state = AppliedSettings.GetValue(target, _ => new AppliedTextSettingsState());

        if (state.Settings == settings) return false;

        state.Settings = settings;

        return true;
    }

    private static TextBaseline GetBaseline(
        this BindableObject target,
        double fontSize,
        FontAttributes attributes,
        TextDecorations decorations = TextDecorations.None) =>
            Baselines.GetValue(target, _ => new TextBaseline(double.IsFinite(fontSize) && fontSize > 0 ? fontSize : 14d, attributes, decorations));

    private static FontAttributes AddEmphasis(this FontAttributes baseline, ThemeTextSettings settings) =>
        baseline
        | (settings.IsBold ? FontAttributes.Bold : FontAttributes.None)
        | (settings.IsItalic ? FontAttributes.Italic : FontAttributes.None);
}
