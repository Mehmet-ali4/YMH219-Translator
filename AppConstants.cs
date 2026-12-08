namespace YMH219Translator
{
    /// <summary>
    /// Uygulama genelinde kullanılan tüm sabitler tek yerde toplanır.
    /// Böylece kodda "magic number / magic string" kalmaz; bir değeri
    /// değiştirmek için yalnızca bu dosyayı düzenlemek yeterlidir.
    /// </summary>
    internal static class AppConstants
    {
        // ---------------- Uygulama ----------------
        public const string AppTitle = "Çok Dilli Sözlük ve Çeviri Uygulaması";

        // ---------------- API (MyMemory, anahtarsız) ----------------
        public const string ApiBaseUrl = "https://api.mymemory.translated.net/get";
        public const string ApiQueryTextParam = "q";
        public const string ApiQueryLangPairParam = "langpair";
        public const char LangPairSeparator = '|';

        /// <summary>İstek zaman aşımı (saniye).</summary>
        public const int RequestTimeoutSeconds = 10;

        /// <summary>MyMemory'nin istek başına kabul ettiği en fazla UTF-8 bayt sayısı.</summary>
        public const int MaxTextBytes = 500;

        /// <summary>MyMemory cevabındaki başarılı responseStatus değeri.</summary>
        public const int ApiSuccessStatus = 200;

        /// <summary>Kota dolduğunda translatedText bu ifadeyle başlayabilir.</summary>
        public const string QuotaWarningPrefix = "MYMEMORY WARNING";

        // ---------------- Diller ----------------
        public const string AutoDetectCode = "Autodetect";
        public const string AutoDetectDisplayName = "Dili otomatik algıla";
        public const string DefaultSourceCode = "tr";
        public const string DefaultTargetCode = "en";
        public const string DirectionArrow = "→";

        // ---------------- Durum metinleri ----------------
        public const string StatusReady = "Hazır";
        public const string StatusTranslating = "Çevriliyor...";
        public const string StatusDone = "Çeviri tamamlandı";
        public const string StatusErrorPrefix = "Hata: ";
        public const string StatusCopied = "Çeviri panoya kopyalandı";
        public const string StatusNothingToCopy = "Kopyalanacak çeviri yok";
        public const string StatusLoadedFromHistory = "Geçmişteki kayıt forma yüklendi";
        public const string StatusHistorySaved = "Geçmiş dosyaya kaydedildi";
        public const string StatusHistoryCleared = "Geçmiş temizlendi";

        // ---------------- Durum renkleri ----------------
        public static readonly Color ColorReady = Color.Gray;
        public static readonly Color ColorBusy = Color.RoyalBlue;
        public static readonly Color ColorSuccess = Color.ForestGreen;
        public static readonly Color ColorError = Color.Firebrick;
        public static readonly Color ColorByteNormal = SystemColors.ControlText;
        public static readonly Color ColorByteExceeded = Color.Red;

        // ---------------- Bayt sayacı ----------------
        public const string ByteCounterFormat = "Bayt: {0} / {1}";
        public const string ByteCounterExceededSuffix = "  — Sınır aşıldı, metni kısaltın (Çevir pasif)";

        // ---------------- Hata mesajları (kullanıcıya gösterilir) ----------------
        public const string ErrNoInternet = "İnternet bağlantısı kurulamadı. Bağlantınızı kontrol edip tekrar deneyin.";
        public const string ErrTimeout = "Çeviri servisi zamanında yanıt vermedi (zaman aşımı). Lütfen tekrar deneyin.";
        public const string ErrServiceFormat = "Çeviri servisi isteği işleyemedi (durum kodu: {0}).";
        public const string ErrServiceDetailFormat = " Servis açıklaması: {0}";
        public const string ApiDistinctLanguagesMarker = "DISTINCT LANGUAGES";
        public const string ErrAutoDetectSameLanguageHint = "Algılanan dil hedef dille aynı olabilir; farklı bir hedef dil seçin.";
        public const string ErrQuotaExceeded = "Günlük ücretsiz çeviri kotası doldu, yarın tekrar deneyin.";
        public const string ErrInvalidResponse = "Çeviri servisinden beklenmeyen veya bozuk bir yanıt alındı.";
        public const string ErrEmptyText = "Lütfen çevrilecek bir metin girin.";
        public const string ErrSameLanguage = "Kaynak ve hedef dil aynı olamaz. Lütfen farklı iki dil seçin.";
        public const string ErrAutoDetectTarget = "Hedef dil olarak otomatik algılama seçilemez.";
        public const string ErrTextTooLongFormat = "Metin en fazla {0} bayt olabilir (şu an {1} bayt). Lütfen metni kısaltın.";
        public const string ErrUnexpected = "Beklenmeyen bir hata oluştu. Uygulama çalışmaya devam ediyor.";
        public const string ErrClipboard = "Metin panoya kopyalanamadı. Lütfen tekrar deneyin.";

        // ---------------- Geçmiş ----------------
        public const string HistoryListTimeFormat = "HH:mm:ss";
        public const string HistoryFileDateFormat = "yyyy-MM-dd HH:mm:ss";
        public const string HistoryFileHeaderFormat = "Çeviri Geçmişi - {0} (oluşturulma: {1}, kayıt sayısı: {2})";
        public const string HistoryFileLineFormat = "{0} | {1} | {2} => {3}";
        public const string HistoryFileNameFormat = "ceviri_gecmisi_{0:yyyyMMdd_HHmmss}.txt";
        public const string HistoryFileFilter = "Metin dosyası (*.txt)|*.txt";
        public const string HistoryFileExtension = "txt";
        public const string HistorySaveDialogTitle = "Çeviri geçmişini kaydet";

        // ---------------- MessageBox metinleri ----------------
        public const string MsgTitleError = "Hata";
        public const string MsgTitleWarning = "Uyarı";
        public const string MsgTitleInfo = "Bilgi";
        public const string MsgTitleConfirm = "Onay";
        public const string MsgHistoryEmpty = "Kaydedilecek çeviri geçmişi yok. Önce en az bir çeviri yapın.";
        public const string MsgHistoryAlreadyEmpty = "Geçmiş zaten boş.";
        public const string MsgHistorySavedFormat = "Geçmiş başarıyla kaydedildi:\n{0}";
        public const string MsgHistorySaveFailed = "Geçmiş dosyaya kaydedilemedi. Klasörün yazılabilir olduğundan ve dosyanın başka bir programda açık olmadığından emin olun.";
        public const string MsgConfirmClearHistoryFormat = "{0} kayıtlık çeviri geçmişi silinsin mi?";

        // ---------------- Gizlilik bilgisi ----------------
        public const string PrivacyNotice = "Girilen metin çeviri için MyMemory servisine internet üzerinden gönderilir. Kişisel veya gizli bilgi girmeyin.";
    }
}
