namespace YMH219Translator
{
    /// <summary>
    /// Başarılı bir çevirinin sonucunu tutan model sınıfı.
    /// Hem arayüzde gösterilir hem de çeviri geçmişine eklenir.
    /// </summary>
    public sealed class TranslationResult
    {
        public TranslationResult(
            string sourceText,
            string translatedText,
            Language sourceLang,
            Language targetLang,
            DateTime timestamp)
        {
            SourceText = sourceText ?? throw new ArgumentNullException(nameof(sourceText));
            TranslatedText = translatedText ?? throw new ArgumentNullException(nameof(translatedText));
            SourceLang = sourceLang ?? throw new ArgumentNullException(nameof(sourceLang));
            TargetLang = targetLang ?? throw new ArgumentNullException(nameof(targetLang));
            Timestamp = timestamp;
        }

        /// <summary>Kullanıcının girdiği (çevrilen) metin.</summary>
        public string SourceText { get; }

        /// <summary>Servisten gelen çeviri.</summary>
        public string TranslatedText { get; }

        /// <summary>
        /// Kaynak dil. Otomatik algılamada servis dili bildirirse algılanan dil yazılır.
        /// </summary>
        public Language SourceLang { get; }

        /// <summary>Hedef dil.</summary>
        public Language TargetLang { get; }

        /// <summary>Çevirinin yapıldığı an.</summary>
        public DateTime Timestamp { get; }

        /// <summary>Çeviri yönü, ör. "tr→en".</summary>
        public string Direction => SourceLang.Code + AppConstants.DirectionArrow + TargetLang.Code;
    }
}
