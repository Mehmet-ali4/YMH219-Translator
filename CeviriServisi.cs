using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace YMH219Translator
{
    /// <summary>
    /// MyMemory çeviri API'sine bağlanan servis sınıfı.
    /// HttpClient ile istek gönderir, System.Text.Json ile cevabı çözümler ve
    /// tüm teknik hataları <see cref="TranslationException"/>'a dönüştürür.
    /// Hiçbir arayüz (UI) sınıfına bağımlı değildir; bu yüzden başka bir
    /// uygulamada da aynen kullanılabilir.
    /// </summary>
    public sealed class CeviriServisi
    {
        // MyMemory JSON cevabındaki alan adları (yalnızca bu sınıfı ilgilendirir).
        private const string JsonResponseData = "responseData";
        private const string JsonTranslatedText = "translatedText";
        private const string JsonDetectedLanguage = "detectedLanguage";
        private const string JsonResponseStatus = "responseStatus";
        private const string JsonResponseDetails = "responseDetails";
        private const string JsonQuotaFinished = "quotaFinished";

        /// <summary>responseStatus okunamadığında kullanılan değer.</summary>
        private const int UnknownStatus = -1;

        private readonly HttpClient _httpClient;

        /// <summary>
        /// HttpClient dışarıdan verilir (uygulama boyunca TEK örnek).
        /// Her istekte yeni HttpClient oluşturmak soket tükenmesine yol açabilir.
        /// </summary>
        public CeviriServisi(HttpClient httpClient)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));

            // Zaman aşımı yalnızca ilk istekten önce ayarlanabilir; constructor bunun için doğru yer.
            _httpClient.Timeout = TimeSpan.FromSeconds(AppConstants.RequestTimeoutSeconds);
        }

        /// <summary>Metnin UTF-8 bayt sayısı (Türkçe karakterler 2 bayt sayılır).</summary>
        public static int GetByteCount(string? text) =>
            string.IsNullOrEmpty(text) ? 0 : Encoding.UTF8.GetByteCount(text);

        /// <summary>
        /// Metni asenkron olarak çevirir.
        /// </summary>
        /// <exception cref="TranslationException">Girdi, ağ, servis veya JSON hatasında.</exception>
        /// <exception cref="OperationCanceledException">İstek <paramref name="ct"/> ile iptal edilirse.</exception>
        public async Task<TranslationResult> TranslateAsync(
            string text, Language from, Language to, CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(from);
            ArgumentNullException.ThrowIfNull(to);

            ValidateInput(text, from, to);

            string sourceText = text.Trim();
            string requestUrl = BuildRequestUrl(sourceText, from, to);
            string json;

            try
            {
                // ConfigureAwait(false): servis UI'den bağımsızdır; devamın UI iş parçacığına
                // dönmesine gerek yok. Form tarafındaki await ise UI iş parçacığına geri döner.
                using HttpResponseMessage response =
                    await _httpClient.GetAsync(requestUrl, ct).ConfigureAwait(false);

                json = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

                if (!response.IsSuccessStatusCode)
                {
                    // Kota uyarısı HTTP hatasıyla da gelirse kota olarak bildir.
                    if (ContainsQuotaWarning(json))
                    {
                        throw new TranslationException(
                            TranslationErrorKind.QuotaExceeded, AppConstants.ErrQuotaExceeded);
                    }

                    throw new TranslationException(
                        TranslationErrorKind.ServiceError,
                        string.Format(CultureInfo.CurrentCulture, AppConstants.ErrServiceFormat, (int)response.StatusCode));
                }
            }
            catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
            {
                // Token iptal edilmediği hâlde TaskCanceledException => HttpClient.Timeout doldu.
                throw new TranslationException(TranslationErrorKind.Timeout, AppConstants.ErrTimeout, ex);
            }
            catch (HttpRequestException ex)
            {
                // DNS çözümlenemedi, bağlantı reddedildi, ağ kapalı vb.
                throw new TranslationException(TranslationErrorKind.NoInternet, AppConstants.ErrNoInternet, ex);
            }
            catch (SocketException ex)
            {
                throw new TranslationException(TranslationErrorKind.NoInternet, AppConstants.ErrNoInternet, ex);
            }
            // Not: ct iptal edildiyse OperationCanceledException olduğu gibi yukarı çıkar;
            // form bunu "kullanıcı/form iptali" olarak sessizce yok sayar.

            return ParseResponse(json, sourceText, from, to);
        }

        /// <summary>Girdi doğrulaması; hata varsa InvalidInput fırlatır.</summary>
        private static void ValidateInput(string? text, Language from, Language to)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new TranslationException(TranslationErrorKind.InvalidInput, AppConstants.ErrEmptyText);
            }

            if (to.IsAutoDetect)
            {
                throw new TranslationException(TranslationErrorKind.InvalidInput, AppConstants.ErrAutoDetectTarget);
            }

            if (from.HasSameCode(to))
            {
                throw new TranslationException(TranslationErrorKind.InvalidInput, AppConstants.ErrSameLanguage);
            }

            int byteCount = GetByteCount(text);
            if (byteCount > AppConstants.MaxTextBytes)
            {
                throw new TranslationException(
                    TranslationErrorKind.InvalidInput,
                    string.Format(CultureInfo.CurrentCulture, AppConstants.ErrTextTooLongFormat, AppConstants.MaxTextBytes, byteCount));
            }
        }

        /// <summary>
        /// İstek adresini oluşturur. Uri.EscapeDataString; boşluk, Türkçe karakter,
        /// '&amp;' ve '|' gibi karakterleri URL'de güvenli hâle getirir ('|' => %7C).
        /// </summary>
        private static string BuildRequestUrl(string text, Language from, Language to)
        {
            string langPair = from.Code + AppConstants.LangPairSeparator + to.Code;

            return AppConstants.ApiBaseUrl
                + "?" + AppConstants.ApiQueryTextParam + "=" + Uri.EscapeDataString(text)
                + "&" + AppConstants.ApiQueryLangPairParam + "=" + Uri.EscapeDataString(langPair);
        }

        /// <summary>
        /// JSON cevabını JsonDocument ile çözümler ve TranslationResult üretir.
        /// </summary>
        private static TranslationResult ParseResponse(string json, string sourceText, Language from, Language to)
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(json);
                JsonElement root = document.RootElement;

                if (root.ValueKind != JsonValueKind.Object)
                {
                    throw InvalidResponse();
                }

                int status = ReadStatus(root);
                string details = ReadString(root, JsonResponseDetails);
                bool quotaFinished = root.TryGetProperty(JsonQuotaFinished, out JsonElement quotaElement)
                                     && quotaElement.ValueKind == JsonValueKind.True;

                string translated = string.Empty;
                string detectedCode = string.Empty;
                if (root.TryGetProperty(JsonResponseData, out JsonElement data) && data.ValueKind == JsonValueKind.Object)
                {
                    translated = ReadString(data, JsonTranslatedText);
                    detectedCode = ReadString(data, JsonDetectedLanguage);
                }

                // 1) Kota: normal cevap içinde gelebilir; çeviri gibi gösterilmemeli.
                if (quotaFinished || ContainsQuotaWarning(translated) || ContainsQuotaWarning(details))
                {
                    throw new TranslationException(TranslationErrorKind.QuotaExceeded, AppConstants.ErrQuotaExceeded);
                }

                // 2) responseStatus hiç okunamadıysa cevap beklenen biçimde değildir.
                if (status == UnknownStatus)
                {
                    throw InvalidResponse();
                }

                // 3) Servis hatası (ör. "403" metin olarak gelir: aynı dil, geçersiz dil kodu...).
                if (status != AppConstants.ApiSuccessStatus)
                {
                    string message = string.Format(CultureInfo.CurrentCulture, AppConstants.ErrServiceFormat, status);
                    if (!string.IsNullOrWhiteSpace(details))
                    {
                        message += string.Format(CultureInfo.CurrentCulture, AppConstants.ErrServiceDetailFormat, details);
                    }

                    // Otomatik algılamada metin zaten hedef dildeyse servis "PLEASE SELECT TWO
                    // DISTINCT LANGUAGES" döndürür (gerçek çağrıyla gözlemlendi); Türkçe ipucu ekle.
                    if (from.IsAutoDetect
                        && details.Contains(AppConstants.ApiDistinctLanguagesMarker, StringComparison.OrdinalIgnoreCase))
                    {
                        message += " " + AppConstants.ErrAutoDetectSameLanguageHint;
                    }

                    throw new TranslationException(TranslationErrorKind.ServiceError, message);
                }

                // 4) Başarılı görünen ama çevirisi olmayan cevap.
                if (string.IsNullOrWhiteSpace(translated))
                {
                    throw InvalidResponse();
                }

                // HTML varlıklarını (&#39; &quot; &amp; ...) normal karakterlere çevir.
                string decoded = WebUtility.HtmlDecode(translated);

                return new TranslationResult(
                    sourceText,
                    decoded,
                    ResolveSourceLanguage(from, detectedCode),
                    to,
                    DateTime.Now);
            }
            catch (JsonException ex)
            {
                // Gelen metin geçerli bir JSON değil.
                throw new TranslationException(TranslationErrorKind.InvalidResponse, AppConstants.ErrInvalidResponse, ex);
            }
        }

        /// <summary>
        /// responseStatus bazen sayı (200), bazen metin ("403") olarak gelir.
        /// JsonElement.ValueKind ile iki durumu da güvenle okur.
        /// </summary>
        private static int ReadStatus(JsonElement root)
        {
            if (!root.TryGetProperty(JsonResponseStatus, out JsonElement element))
            {
                return UnknownStatus;
            }

            switch (element.ValueKind)
            {
                case JsonValueKind.Number:
                    return element.TryGetInt32(out int number) ? number : UnknownStatus;

                case JsonValueKind.String:
                    return int.TryParse(element.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
                        ? parsed
                        : UnknownStatus;

                default:
                    return UnknownStatus;
            }
        }

        /// <summary>Alan varsa ve metinse değerini, yoksa boş metin döndürür.</summary>
        private static string ReadString(JsonElement parent, string propertyName)
        {
            return parent.TryGetProperty(propertyName, out JsonElement element)
                   && element.ValueKind == JsonValueKind.String
                ? element.GetString() ?? string.Empty
                : string.Empty;
        }

        /// <summary>
        /// Otomatik algılamada servis "detectedLanguage" alanını döndürürse (gerçek çağrıyla
        /// doğrulandı, ör. "de") kaynak dil olarak onu kullanır; yoksa seçilen dili korur.
        /// </summary>
        private static Language ResolveSourceLanguage(Language from, string detectedCode)
        {
            if (!from.IsAutoDetect || string.IsNullOrWhiteSpace(detectedCode))
            {
                return from;
            }

            Language? exact = LanguageCatalog.FindByCode(detectedCode);
            if (exact is not null)
            {
                return exact;
            }

            // Servis "en-GB" gibi bölge alt kodlu dönerse iki harfli ana kodu da dene.
            int dashIndex = detectedCode.IndexOf('-');
            if (dashIndex > 0)
            {
                Language? byPrefix = LanguageCatalog.FindByCode(detectedCode[..dashIndex]);
                if (byPrefix is not null)
                {
                    return byPrefix;
                }
            }

            return new Language(detectedCode, detectedCode);
        }

        private static bool ContainsQuotaWarning(string? text) =>
            !string.IsNullOrEmpty(text)
            && text.Contains(AppConstants.QuotaWarningPrefix, StringComparison.OrdinalIgnoreCase);

        private static TranslationException InvalidResponse() =>
            new TranslationException(TranslationErrorKind.InvalidResponse, AppConstants.ErrInvalidResponse);
    }
}
