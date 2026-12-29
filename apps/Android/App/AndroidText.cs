using System.Collections.Generic;
using System.Globalization;
using Android.Content;
using AndroidX.AppCompat.App;
using AndroidX.Core.App;
using AndroidX.Core.OS;
using DeluxeMikroManager.Localization;

namespace DeluxeMikroManager.AndroidApp;
static class AndroidText
{
    public static UiText Current { get; private set; } = new UiText(
        UiPlatform.Android, UiLanguage.SystemDefault, new[] { CultureInfo.CurrentUICulture.Name });
    public static string Preference { get; private set; } = UiLanguage.SystemDefault;
    public static string SelectionTag => Preference == UiLanguage.SystemDefault
        ? UiLanguage.SystemDefault : Current.Language.ContentTag;

    public static void MigratePreference(Context context)
    {
        var preferences = context.GetSharedPreferences("app", FileCreationMode.Private);
        if (preferences.GetBoolean("language_framework_migrated", false))
            return;
        string previous = UiLanguage.NormalizePreference(preferences.GetString("ui_language", UiLanguage.SystemDefault));
        if (LocaleManagerCompat.GetApplicationLocales(context).IsEmpty && previous != UiLanguage.SystemDefault)
            Select(context, previous);
        preferences.Edit().PutBoolean("language_framework_migrated", true).Remove("ui_language").Commit();
    }

    public static void Initialize(Context context)
    {
        var applicationLocales = context is AppCompatActivity
            ? AppCompatDelegate.ApplicationLocales
            : LocaleManagerCompat.GetApplicationLocales(context);
        string requested = applicationLocales.ToLanguageTags();
        Preference = string.IsNullOrEmpty(requested) ? UiLanguage.SystemDefault : requested.Split(',')[0];
        var tags = new List<string>();
        var locales = LocaleManagerCompat.GetSystemLocales(context);
        for (int i = 0; i < locales.Size(); i++)
            tags.Add(locales.Get(i).ToLanguageTag());
        Current = new UiText(UiPlatform.Android, Preference, tags);
    }

    public static void Select(Context context, string preference)
    {
        preference = UiLanguage.NormalizePreference(preference);
        string tags = preference == UiLanguage.SystemDefault ? "" : preference;
        AppCompatDelegate.ApplicationLocales = LocaleListCompat.ForLanguageTags(tags);
        Initialize(context);
    }
}
