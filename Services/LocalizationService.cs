using System.Windows;

namespace TwitchCategorySwitcher.Services;

public sealed class LocalizationService
{
    private const string DictionaryPrefix = "Localization/Strings.";

    public string CurrentLanguage { get; private set; } = "de";

    public event EventHandler? LanguageChanged;

    public string Get(string key) => System.Windows.Application.Current.TryFindResource(key)?.ToString() ?? key;

    public void SetLanguage(string language)
    {
        if (language is not ("de" or "en"))
        {
            throw new ArgumentOutOfRangeException(nameof(language));
        }

        if (CurrentLanguage == language)
        {
            return;
        }

        var dictionaries = System.Windows.Application.Current.Resources.MergedDictionaries;
        var oldDictionary = dictionaries.FirstOrDefault(dictionary =>
            dictionary.Source?.OriginalString.Contains(DictionaryPrefix, StringComparison.OrdinalIgnoreCase) == true);
        var replacement = new ResourceDictionary
        {
            Source = new Uri($"Localization/Strings.{language}.xaml", UriKind.Relative)
        };

        if (oldDictionary is null)
        {
            dictionaries.Add(replacement);
        }
        else
        {
            var index = dictionaries.IndexOf(oldDictionary);
            dictionaries[index] = replacement;
        }

        CurrentLanguage = language;
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }
}
