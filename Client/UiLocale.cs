using System;
using EFT;

namespace MasteryCamo.Client
{
    public enum UiLanguageMode
    {
        Auto,
        English,
        Russian
    }

    public static class UiLocale
    {
        private static Func<UiLanguageMode> _modeProvider;

        public static void SetLanguageProvider(Func<UiLanguageMode> provider)
        {
            _modeProvider = provider;
        }

        public static bool IsRussian
        {
            get
            {
                UiLanguageMode mode = _modeProvider != null ? _modeProvider() : UiLanguageMode.Auto;
                if (mode == UiLanguageMode.Russian)
                    return true;
                if (mode == UiLanguageMode.English)
                    return false;

                try
                {
                    string culture = LocalizationManager.Instance?.Culture;
                    return string.Equals(culture, LocalizationManager.RUSSIAN_LOCALIZATION, StringComparison.OrdinalIgnoreCase);
                }
                catch
                {
                    return false;
                }
            }
        }

        public static string T(string en, string ru) => IsRussian ? ru : en;

        public static string F(string enFormat, string ruFormat, params object[] args)
        {
            return string.Format(IsRussian ? ruFormat : enFormat, args);
        }
    }
}
