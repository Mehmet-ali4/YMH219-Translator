namespace YMH219Translator
{
    /// <summary>
    /// Çeviri sırasında oluşabilecek hata türleri.
    /// Form, hatanın türüne göre uygun ikon/mesajı seçebilir.
    /// </summary>
    public enum TranslationErrorKind
    {
        /// <summary>İnternet bağlantısı yok veya sunucuya ulaşılamadı.</summary>
        NoInternet,

        /// <summary>Servis belirlenen süre içinde yanıt vermedi.</summary>
        Timeout,

        /// <summary>HTTP 4xx/5xx veya responseStatus 200 dışında bir değer döndü.</summary>
        ServiceError,

        /// <summary>Günlük ücretsiz kota doldu.</summary>
        QuotaExceeded,

        /// <summary>Gelen JSON bozuk veya beklenen alanlar yok.</summary>
        InvalidResponse,

        /// <summary>Kullanıcı girdisi geçersiz (boş metin, aynı dil, 500 bayt sınırı).</summary>
        InvalidInput
    }
}
