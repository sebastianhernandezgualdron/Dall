using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;

namespace Dall.App.Services;

public class LocalizationService
{
    private const string Spanish = "es";
    private const string English = "en";

    public string CurrentLanguage { get; private set; } = Spanish;

    public string ResolveLanguage(string? configuredLanguage)
    {
        if (IsSupported(configuredLanguage))
            return configuredLanguage!;

        var systemLanguage = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return IsSupported(systemLanguage) ? systemLanguage : English;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026:Members annotated with 'RequiresUnreferencedCodeAttribute' require dynamic access.", Justification = "Resource files are bundled as AvaloniaResources and loaded dynamically by design.")]
    public void ApplyLanguage(string language)
    {
        var resolvedLanguage = ResolveLanguage(language);
        var app = Application.Current;
        if (app?.Resources is null)
            return;

        var dictionaries = app.Resources.MergedDictionaries;
        for (var i = dictionaries.Count - 1; i >= 0; i--)
        {
            if (dictionaries[i] is ResourceInclude include &&
                include.Source?.OriginalString.Contains("/Resources/Strings.", StringComparison.OrdinalIgnoreCase) == true)
            {
                dictionaries.RemoveAt(i);
            }
        }

        dictionaries.Add(new ResourceInclude(new Uri("avares://Dall.App/Resources/"))
        {
            Source = new Uri($"avares://Dall.App/Resources/Strings.{resolvedLanguage}.axaml")
        });

        CurrentLanguage = resolvedLanguage;
    }

    public static string GetString(string key, string fallback)
    {
        if (Application.Current?.Resources.TryGetResource(key, null, out var value) == true &&
            value is string text)
        {
            return text;
        }

        return fallback;
    }

    private static bool IsSupported(string? language) => language is Spanish or English;
}
