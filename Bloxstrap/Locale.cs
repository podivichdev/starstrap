using System.Windows;

namespace Bloxstrap
{
    internal static class Locale
    {
        public static CultureInfo CurrentCulture { get; private set; } = CultureInfo.InvariantCulture;

        public static string CurrentIdentifier { get; private set; } = "nil";

        public static bool RightToLeft { get; private set; } = false;

        public const string DefaultFont = "Segoe UI";

        public static string CurrentFontIdentifier { get; private set; } = DefaultFont;

        private static CultureInfo _systemCulture = CultureInfo.CurrentUICulture;

        private static readonly System.Windows.Media.FontFamily _interFont = new(new Uri("pack://application:,,,/Resources/Fonts/"), "./#Inter");

        private static readonly System.Windows.Media.FontFamily _rubikFont = new(new Uri("pack://application:,,,/Resources/Fonts/"), "./#Rubik Light");

        private static readonly System.Windows.Media.FontFamily _thaiFont = new(new Uri("pack://application:,,,/Resources/Fonts/"), "./#Noto Sans Thai");

        private static readonly System.Windows.Media.FontFamily _segoeUiFont = new("Segoe UI");

        private static readonly System.Windows.Media.FontFamily _arialFont = new("Arial");

        public static Dictionary<string, System.Windows.Media.FontFamily> SupportedFonts { get; } = new()
        {
            { "Segoe UI", _segoeUiFont },
            { "Inter", _interFont },
            { "Rubik", _rubikFont },
            { "Noto Sans Thai", _thaiFont },
            { "Arial", _arialFont }
        };

        private static readonly List<string> _rtlLocales = new() { "ar", "he", "fa" };

        public static readonly Dictionary<string, string> SupportedLocales = new()
        {
            { "nil", Strings.Common_SystemDefault },
            { "en", "English" },
            { "en-US", "English (United States)" },
#if QA_BUILD
            { "sq", "Albanian" }, // Albanian (TODO: translate string)
#endif
            { "ar", "العربية" }, // Arabic
            { "bg", "Български" }, // Bulgarian
#if QA_BUILD
            { "bn", "বাংলা" }, // Bengali
            { "bs", "Bosanski" }, // Bosnian
#endif
            { "cs", "Čeština" }, // Czech
            { "de", "Deutsch" }, // German
            { "da", "Dansk" }, // Danish
            { "es-ES", "Español" }, // Spanish
#if QA_BUILD
            { "el", "Ελληνικά" }, // Greek
#endif
            { "fa", "فارسی" }, // Persian
            { "fi", "Suomi" }, // Finnish
            { "fil", "Filipino" }, // Filipino
            { "fr", "Français" }, // French
#if QA_BUILD
            { "he", "עברית‎" }, // Hebrew
#endif
            { "hi", "Hindi (Latin)" }, // Hindi
            { "hr", "Hrvatski" }, // Croatian
#if QA_BUILD
            { "hu", "Magyar" }, // Hungarian
            { "is", "Íslenska" }, // Icelandic
#endif
            { "id", "Bahasa Indonesia" }, // Indonesian
            { "it", "Italiano" }, // Italian
            { "ja", "日本語" }, // Japanese
            { "ko", "한국어" }, // Korean
            { "lv", "Latviešu" }, // Latvian
            { "lt", "Lietuvių" }, // Lithuanian
#if QA_BUILD
            { "ms", "Malay" }, // Malay
#endif
            { "nl", "Nederlands" }, // Dutch
#if QA_BUILD
            { "et", "Eesti Keel" }, // Estonian
            { "no", "Bokmål" }, // Norwegian
#endif
            { "pl", "Polski" }, // Polish
#if QA_BUILD
            { "pt-PT", "Portugese (European)" }, // Portuguese (TODO: translate)
#endif
            { "pt-BR", "Português (Brasil)" }, // Portuguese, Brazilian
            { "ro", "Română" }, // Romanian
            { "ru", "Русский" }, // Russian
#if QA_BUILD
            { "sr-CS", "Serbian (Latin)" }, // Serbian (TODO: translate)
#endif
            { "sv-SE", "Svenska" }, // Swedish
            { "th", "ภาษาไทย" }, // Thai
            { "tr", "Türkçe" }, // Turkish
#if QA_BUILD
            { "uk", "Українська" }, // Ukrainian
#endif
            { "vi", "Tiếng Việt" }, // Vietnamese
            { "zh-Hans-CN", "中文 (简体)" }, // Chinese Simplified
            { "zh-Hant-HK", "中文 (香港)" }, // Chinese Traditional, Hong Kong
            { "zh-Hant-TW", "中文 (繁體)" } // Chinese Traditional
        };

        public static string GetIdentifierFromName(string language) => SupportedLocales.FirstOrDefault(x => x.Value == language).Key ?? "nil";

        public static List<string> GetLanguages()
        {
            var languages = new List<string>();
            
            SupportedLocales["nil"] = Strings.Common_SystemDefault;

            languages.AddRange(SupportedLocales.Values.Take(3));
            languages.AddRange(SupportedLocales.Values.Where(x => !languages.Contains(x)).OrderBy(x => x));
            languages[0] = Strings.Common_SystemDefault; // set again for any locale changes

            return languages;
        }

        public static void Set(string identifier)
        {
            if (!SupportedLocales.ContainsKey(identifier))
                identifier = "nil";

            if (identifier == "nil")
                CurrentCulture = _systemCulture;
            else
                CurrentCulture = new CultureInfo(identifier);

            CultureInfo.DefaultThreadCurrentUICulture = CurrentCulture;
            Thread.CurrentThread.CurrentUICulture = CurrentCulture;

            CurrentIdentifier = identifier;
            SupportedLocales["nil"] = Strings.Common_SystemDefault;
            RightToLeft = _rtlLocales.Any(CurrentCulture.Name.StartsWith);
        }

        public static List<string> GetFonts() => SupportedFonts.Keys.ToList();

        public static void SetFont(string? identifier)
        {
            if (identifier is null || !SupportedFonts.ContainsKey(identifier))
                identifier = DefaultFont;

            CurrentFontIdentifier = identifier;
        }

        public static void ApplyFont(Window window)
        {
            if (CurrentCulture.Name.StartsWith("th"))
            {
                window.FontFamily = _thaiFont;
                return;
            }

            if (!SupportedFonts.TryGetValue(CurrentFontIdentifier, out var font))
                font = _interFont;

            window.FontFamily = font;
        }

        public static void Initialize()
        {
            _systemCulture = CultureInfo.CurrentUICulture;
            Set("nil");

            // https://supportcenter.devexpress.com/ticket/details/t905790/is-there-a-way-to-set-right-to-left-mode-in-wpf-for-the-whole-application
            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((sender, _) =>
            {
                var window = (Window)sender;

                if (RightToLeft)
                {
                    window.FlowDirection = FlowDirection.RightToLeft;

                    if (window.ContextMenu is not null)
                        window.ContextMenu.FlowDirection = FlowDirection.RightToLeft;
                }

                ApplyFont(window);

#if QA_BUILD
                window.BorderBrush = System.Windows.Media.Brushes.Red;
                window.BorderThickness = new Thickness(4);
#endif
            }));
        }
    }
}
