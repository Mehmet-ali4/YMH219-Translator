namespace YMH219Translator
{
    /// <summary>
    /// Oturum boyunca yapılan başarılı çevirilerin listesini tutar.
    /// Liste dışarıya salt okunur verilir; değişiklik yalnızca Add/Clear ile yapılır (kapsülleme).
    /// </summary>
    public sealed class TranslationHistory
    {
        private readonly List<TranslationResult> _items = new List<TranslationResult>();

        /// <summary>Kayıtlar (eskiden yeniye doğru), salt okunur.</summary>
        public IReadOnlyList<TranslationResult> Items => _items.AsReadOnly();

        /// <summary>Kayıt sayısı.</summary>
        public int Count => _items.Count;

        /// <summary>Geçmişe yeni bir çeviri ekler.</summary>
        public void Add(TranslationResult result)
        {
            ArgumentNullException.ThrowIfNull(result);
            _items.Add(result);
        }

        /// <summary>Tüm geçmişi siler.</summary>
        public void Clear() => _items.Clear();
    }
}
