using System.Diagnostics;
using System.Globalization;
using System.Security;
using System.Text;

namespace YMH219Translator
{
    /// <summary>
    /// Çeviri geçmişini UTF-8 kodlu bir .txt dosyasına yazar.
    /// Dosya hataları burada yakalanır; uygulama çökmez, sonuç bool olarak bildirilir.
    /// </summary>
    public static class HistoryFileWriter
    {
        /// <summary>
        /// Geçmişi dosyaya kaydeder. Biçim:
        /// başlık satırı, ardından her kayıt için
        /// "yyyy-MM-dd HH:mm:ss | tr→en | metin => çeviri".
        /// </summary>
        /// <returns>Kayıt başarılıysa true, dosya hatasında false.</returns>
        public static bool SaveToTxt(string path, IEnumerable<TranslationResult> items)
        {
            if (string.IsNullOrWhiteSpace(path) || items is null)
            {
                return false;
            }

            List<TranslationResult> records = items.ToList();

            try
            {
                // UTF8Encoding(true): BOM yazılır; Türkçe karakterler ve "→" her editörde doğru görünür.
                using var writer = new StreamWriter(path, append: false, encoding: new UTF8Encoding(true));

                writer.WriteLine(string.Format(
                    CultureInfo.CurrentCulture,
                    AppConstants.HistoryFileHeaderFormat,
                    AppConstants.AppTitle,
                    DateTime.Now.ToString(AppConstants.HistoryFileDateFormat, CultureInfo.InvariantCulture),
                    records.Count));

                foreach (TranslationResult record in records)
                {
                    writer.WriteLine(string.Format(
                        CultureInfo.CurrentCulture,
                        AppConstants.HistoryFileLineFormat,
                        record.Timestamp.ToString(AppConstants.HistoryFileDateFormat, CultureInfo.InvariantCulture),
                        record.Direction,
                        ToSingleLine(record.SourceText),
                        ToSingleLine(record.TranslatedText)));
                }

                return true;
            }
            catch (Exception ex) when (ex is IOException
                                          or UnauthorizedAccessException
                                          or SecurityException
                                          or ArgumentException
                                          or NotSupportedException)
            {
                // Dosya kilitli, klasör yazılamaz, geçersiz yol vb. Ayrıntı yalnızca hata ayıklama çıktısına yazılır.
                Debug.WriteLine(ex);
                return false;
            }
        }

        /// <summary>Çok satırlı metni tek satıra indirir (her kayıt tek satır kalsın).</summary>
        private static string ToSingleLine(string text) =>
            text.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ');
    }
}
