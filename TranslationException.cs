namespace YMH219Translator
{
    /// <summary>
    /// Çeviri servisinin fırlattığı özel istisna.
    /// Teknik istisnaları (HttpRequestException, JsonException...) kullanıcıya
    /// gösterilebilecek Türkçe bir mesaja ve bir hata türüne (Kind) dönüştürür.
    /// </summary>
    public sealed class TranslationException : Exception
    {
        public TranslationException(TranslationErrorKind kind, string userMessage)
            : base(userMessage)
        {
            Kind = kind;
        }

        public TranslationException(TranslationErrorKind kind, string userMessage, Exception innerException)
            : base(userMessage, innerException)
        {
            Kind = kind;
        }

        /// <summary>Hatanın türü.</summary>
        public TranslationErrorKind Kind { get; }

        /// <summary>Kullanıcıya gösterilecek Türkçe mesaj (Message ile aynıdır).</summary>
        public string UserMessage => Message;
    }
}
