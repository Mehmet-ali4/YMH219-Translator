namespace YMH219Translator
{
    /// <summary>
    /// Bir dili temsil eden model sınıfı: API'ye gönderilen kod (ör. "tr")
    /// ve arayüzde görünen ad (ör. "Türkçe").
    /// </summary>
    public sealed class Language
    {
        public Language(string code, string displayName)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("Dil kodu boş olamaz.", nameof(code));
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("Dil adı boş olamaz.", nameof(displayName));
            }

            Code = code;
            DisplayName = displayName;
        }

        /// <summary>API'ye gönderilen ISO/RFC3066 dil kodu (ör. "tr", "zh-CN").</summary>
        public string Code { get; }

        /// <summary>Arayüzde gösterilen Türkçe dil adı.</summary>
        public string DisplayName { get; }

        /// <summary>Bu öğe "Dili otomatik algıla" seçeneği mi?</summary>
        public bool IsAutoDetect =>
            string.Equals(Code, AppConstants.AutoDetectCode, StringComparison.OrdinalIgnoreCase);

        /// <summary>İki dilin kodu aynı mı? (Büyük/küçük harf duyarsız.)</summary>
        public bool HasSameCode(Language other) =>
            other is not null && string.Equals(Code, other.Code, StringComparison.OrdinalIgnoreCase);

        /// <summary>ComboBox öğeyi listelerken bu metni gösterir.</summary>
        public override string ToString() => DisplayName;
    }
}
