namespace YMH219Translator
{
    /// <summary>
    /// Uygulamada kullanılabilen hazır dil listesi (statik katalog).
    /// Kaynak listesi "Dili otomatik algıla" seçeneğini içerir, hedef listesi içermez.
    /// </summary>
    public static class LanguageCatalog
    {
        /// <summary>Kaynak dil için "Dili otomatik algıla" seçeneği (API'ye "Autodetect" gider).</summary>
        public static readonly Language AutoDetect =
            new Language(AppConstants.AutoDetectCode, AppConstants.AutoDetectDisplayName);

        // Yeni dil eklemek için bu diziye bir satır eklemek yeterlidir.
        private static readonly Language[] Languages =
        {
            new Language("tr", "Türkçe"),
            new Language("en", "İngilizce"),
            new Language("de", "Almanca"),
            new Language("fr", "Fransızca"),
            new Language("es", "İspanyolca"),
            new Language("it", "İtalyanca"),
            new Language("pt", "Portekizce"),
            new Language("ru", "Rusça"),
            new Language("ar", "Arapça"),
            new Language("ja", "Japonca"),
            new Language("zh-CN", "Çince"),
            new Language("ko", "Korece"),
        };

        /// <summary>Kaynak dil listesi: önce "Dili otomatik algıla", ardından tüm diller.</summary>
        public static IReadOnlyList<Language> SourceLanguages { get; } =
            new[] { AutoDetect }.Concat(Languages).ToArray();

        /// <summary>Hedef dil listesi: otomatik algılama olmadan tüm diller.</summary>
        public static IReadOnlyList<Language> TargetLanguages { get; } = Languages.ToArray();

        /// <summary>
        /// Koda göre dili bulur (Autodetect dahil). Bulunamazsa null döner.
        /// </summary>
        public static Language? FindByCode(string? code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return null;
            }

            return SourceLanguages.FirstOrDefault(
                l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase));
        }
    }
}
