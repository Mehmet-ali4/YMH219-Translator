using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace YMH219Translator
{
    /// <summary>
    /// Ana form. Yalnızca arayüz ve olay bağlama işlerini yapar:
    /// çeviri <see cref="CeviriServisi"/>'ne, geçmiş <see cref="TranslationHistory"/>'ye,
    /// dosyaya yazma <see cref="HistoryFileWriter"/>'a devredilir.
    /// Form doğrudan HttpClient kullanmaz.
    /// </summary>
    public partial class Form1 : Form
    {
        private readonly CeviriServisi _translationService;
        private readonly TranslationHistory _history = new TranslationHistory();

        /// <summary>Devam eden isteği iptal etmek için (form kapanırken).</summary>
        private CancellationTokenSource? _cancellationSource;

        /// <summary>Şu anda bir çeviri isteği sürüyor mu?</summary>
        private bool _isTranslating;

        public Form1(CeviriServisi translationService)
        {
            InitializeComponent();

            _translationService = translationService ?? throw new ArgumentNullException(nameof(translationService));

            Text = AppConstants.AppTitle;
            lblPrivacy.Text = AppConstants.PrivacyNotice;

            LoadLanguageLists();
            SetStatus(AppConstants.StatusReady, AppConstants.ColorReady);
            UpdateControlStates();
        }

        // =====================================================================
        //  Başlangıç
        // =====================================================================

        /// <summary>Dil listelerini katalogdan doldurur ve varsayılanları seçer (tr → en).</summary>
        private void LoadLanguageLists()
        {
            cmbSource.Items.AddRange(LanguageCatalog.SourceLanguages.ToArray<object>());
            cmbTarget.Items.AddRange(LanguageCatalog.TargetLanguages.ToArray<object>());

            SelectLanguage(cmbSource, AppConstants.DefaultSourceCode);
            SelectLanguage(cmbTarget, AppConstants.DefaultTargetCode);
        }

        // =====================================================================
        //  Olay işleyicileri
        // =====================================================================

        /// <summary>
        /// Çevir butonu. async void yalnızca olay işleyicilerinde kullanılır ve
        /// tüm istisnalar içeride yakalanır; böylece uygulama asla kapanmaz.
        /// </summary>
        private async void btnTranslate_Click(object? sender, EventArgs e)
        {
            if (_isTranslating)
            {
                return;
            }

            if (cmbSource.SelectedItem is not Language from || cmbTarget.SelectedItem is not Language to)
            {
                return;
            }

            var cancellationSource = new CancellationTokenSource();
            _cancellationSource = cancellationSource;
            SetBusy(true);

            try
            {
                // await, isteği beklerken UI iş parçacığını SERBEST bırakır; mesaj döngüsü
                // çalışmaya devam eder, bu yüzden pencere sürüklenebilir ve ProgressBar oynar.
                TranslationResult result = await _translationService.TranslateAsync(
                    txtInput.Text, from, to, cancellationSource.Token);

                // await'ten sonra kod yeniden UI iş parçacığında devam eder
                // (WindowsFormsSynchronizationContext sayesinde). Bu yüzden kontrollere
                // doğrudan erişebiliriz; Invoke/BeginInvoke gerekmez.
                txtOutput.Text = result.TranslatedText;
                _history.Add(result);
                AddHistoryRow(result);
                SetStatus(AppConstants.StatusDone, AppConstants.ColorSuccess);
            }
            catch (OperationCanceledException) when (cancellationSource.IsCancellationRequested)
            {
                // Form kapanırken istek iptal edildi: kullanıcıya hata gösterilmez.
            }
            catch (TranslationException ex)
            {
                ShowError(ex.UserMessage, ex.Kind == TranslationErrorKind.InvalidInput);
            }
            catch (Exception ex)
            {
                // Beklenmeyen her şey: uygulama kapanmasın, kullanıcı bilgilendirilsin.
                Debug.WriteLine(ex);
                ShowError(AppConstants.ErrUnexpected, isWarning: false);
            }
            finally
            {
                if (ReferenceEquals(_cancellationSource, cancellationSource))
                {
                    _cancellationSource = null;
                }

                cancellationSource.Dispose();

                // Form kapandıysa kontrollere dokunma.
                if (!IsDisposed)
                {
                    SetBusy(false);
                }
            }
        }

        /// <summary>Ctrl+Enter ile çeviri.</summary>
        private void txtInput_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true; // Kutuya yeni satır eklenmesin.
                btnTranslate.PerformClick(); // Buton pasifse hiçbir şey yapmaz.
            }
        }

        private void txtInput_TextChanged(object? sender, EventArgs e) => UpdateControlStates();

        private void cmbSource_SelectedIndexChanged(object? sender, EventArgs e) => UpdateControlStates();

        /// <summary>Dilleri (ve varsa metinleri) yer değiştirir.</summary>
        private void btnSwap_Click(object? sender, EventArgs e)
        {
            if (cmbSource.SelectedItem is not Language from || cmbTarget.SelectedItem is not Language to || from.IsAutoDetect)
            {
                return;
            }

            SelectLanguage(cmbSource, to.Code);
            SelectLanguage(cmbTarget, from.Code);

            // Çeviri varsa sözlük gibi ters yönde kullanılabilsin diye metinleri de değiştir.
            if (txtOutput.TextLength > 0)
            {
                string previousOutput = txtOutput.Text;
                txtOutput.Text = txtInput.Text;
                txtInput.Text = previousOutput;
            }

            txtInput.Focus();
        }

        private void btnCopy_Click(object? sender, EventArgs e)
        {
            if (txtOutput.TextLength == 0)
            {
                SetStatus(AppConstants.StatusNothingToCopy, AppConstants.ColorReady);
                return;
            }

            try
            {
                Clipboard.SetText(txtOutput.Text);
                SetStatus(AppConstants.StatusCopied, AppConstants.ColorSuccess);
            }
            catch (ExternalException ex)
            {
                // Pano başka bir program tarafından kilitlenmiş olabilir.
                Debug.WriteLine(ex);
                ShowError(AppConstants.ErrClipboard, isWarning: true);
            }
        }

        private void btnClear_Click(object? sender, EventArgs e)
        {
            txtInput.Clear();
            txtOutput.Clear();
            SetStatus(AppConstants.StatusReady, AppConstants.ColorReady);
            txtInput.Focus();
        }

        /// <summary>Geçmişteki bir kayda çift tıklanınca metni ve dilleri forma geri yükler.</summary>
        private void lvHistory_DoubleClick(object? sender, EventArgs e) => LoadSelectedHistoryItem();

        private void lvHistory_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                LoadSelectedHistoryItem();
            }
        }

        private void btnSaveHistory_Click(object? sender, EventArgs e)
        {
            if (_history.Count == 0)
            {
                MessageBox.Show(this, AppConstants.MsgHistoryEmpty, AppConstants.MsgTitleWarning,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var dialog = new SaveFileDialog
            {
                Title = AppConstants.HistorySaveDialogTitle,
                Filter = AppConstants.HistoryFileFilter,
                DefaultExt = AppConstants.HistoryFileExtension,
                AddExtension = true,
                OverwritePrompt = true,
                FileName = string.Format(CultureInfo.InvariantCulture, AppConstants.HistoryFileNameFormat, DateTime.Now)
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            if (HistoryFileWriter.SaveToTxt(dialog.FileName, _history.Items))
            {
                SetStatus(AppConstants.StatusHistorySaved, AppConstants.ColorSuccess);
                MessageBox.Show(this,
                    string.Format(CultureInfo.CurrentCulture, AppConstants.MsgHistorySavedFormat, dialog.FileName),
                    AppConstants.MsgTitleInfo, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                ShowError(AppConstants.MsgHistorySaveFailed, isWarning: false);
            }
        }

        private void btnClearHistory_Click(object? sender, EventArgs e)
        {
            if (_history.Count == 0)
            {
                MessageBox.Show(this, AppConstants.MsgHistoryAlreadyEmpty, AppConstants.MsgTitleInfo,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult answer = MessageBox.Show(this,
                string.Format(CultureInfo.CurrentCulture, AppConstants.MsgConfirmClearHistoryFormat, _history.Count),
                AppConstants.MsgTitleConfirm, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);

            if (answer == DialogResult.Yes)
            {
                _history.Clear();
                lvHistory.Items.Clear();
                SetStatus(AppConstants.StatusHistoryCleared, AppConstants.ColorReady);
            }
        }

        /// <summary>Form kapanırken devam eden istek iptal edilir (hata mesajı gösterilmez).</summary>
        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            _cancellationSource?.Cancel();
        }

        /// <summary>Form kapandıktan sonra kalan iptal kaynağı serbest bırakılır.</summary>
        private void Form1_FormClosed(object? sender, FormClosedEventArgs e)
        {
            _cancellationSource?.Dispose();
            _cancellationSource = null;
        }

        // =====================================================================
        //  Yardımcı metotlar (yalnızca arayüz)
        // =====================================================================

        /// <summary>İstek sürerken kontrolleri kilitler, bitince eski hâline getirir.</summary>
        private void SetBusy(bool busy)
        {
            _isTranslating = busy;
            progressBar.Visible = busy; // Marquee animasyonu: arayüzün donmadığının görünür kanıtı.

            if (busy)
            {
                SetStatus(AppConstants.StatusTranslating, AppConstants.ColorBusy);
            }

            UpdateControlStates();
        }

        /// <summary>
        /// Bayt sayacını günceller ve tüm butonların/kontrollerin etkinliğini
        /// mevcut duruma (istek sürüyor mu, sınır aşıldı mı, otomatik algılama mı) göre ayarlar.
        /// </summary>
        private void UpdateControlStates()
        {
            int byteCount = CeviriServisi.GetByteCount(txtInput.Text);
            bool limitExceeded = byteCount > AppConstants.MaxTextBytes;

            string counterText = string.Format(CultureInfo.CurrentCulture,
                AppConstants.ByteCounterFormat, byteCount, AppConstants.MaxTextBytes);
            lblByteCount.Text = limitExceeded ? counterText + AppConstants.ByteCounterExceededSuffix : counterText;
            lblByteCount.ForeColor = limitExceeded ? AppConstants.ColorByteExceeded : AppConstants.ColorByteNormal;

            bool idle = !_isTranslating;
            bool isAutoDetect = cmbSource.SelectedItem is Language source && source.IsAutoDetect;

            btnTranslate.Enabled = idle && !limitExceeded;
            btnSwap.Enabled = idle && !isAutoDetect;
            cmbSource.Enabled = idle;
            cmbTarget.Enabled = idle;
            txtInput.ReadOnly = !idle;
            btnClear.Enabled = idle;
            btnCopy.Enabled = idle;
            lvHistory.Enabled = idle;
            btnSaveHistory.Enabled = idle;
            btnClearHistory.Enabled = idle;
        }

        /// <summary>Durum etiketini ve durum çubuğunu aynı metin/renkle günceller.</summary>
        private void SetStatus(string text, Color color)
        {
            lblStatus.Text = text;
            lblStatus.ForeColor = color;
            statusLabel.Text = text;
            statusLabel.ForeColor = color;
        }

        /// <summary>Hatayı durum çubuğunda (kırmızı) ve tek bir MessageBox'ta gösterir.</summary>
        private void ShowError(string message, bool isWarning)
        {
            if (IsDisposed)
            {
                return;
            }

            progressBar.Visible = false;
            SetStatus(AppConstants.StatusErrorPrefix + message, AppConstants.ColorError);
            MessageBox.Show(this, message,
                isWarning ? AppConstants.MsgTitleWarning : AppConstants.MsgTitleError,
                MessageBoxButtons.OK,
                isWarning ? MessageBoxIcon.Warning : MessageBoxIcon.Error);
        }

        /// <summary>Geçmiş listesine (en yeni en üstte) bir satır ekler.</summary>
        private void AddHistoryRow(TranslationResult result)
        {
            var item = new ListViewItem(result.Timestamp.ToString(AppConstants.HistoryListTimeFormat, CultureInfo.InvariantCulture))
            {
                Tag = result // Çift tıklamada kaydın tamamına erişmek için.
            };
            item.SubItems.Add(result.Direction);
            item.SubItems.Add(FormatSingleLine(result.SourceText));
            item.SubItems.Add(FormatSingleLine(result.TranslatedText));

            lvHistory.Items.Insert(0, item);
        }

        /// <summary>Tablo görünümünde satır sonlarını tek boşluğa indirir (Tag'deki asıl metin korunur).</summary>
        private static string FormatSingleLine(string text) =>
            text.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ');

        private void LoadSelectedHistoryItem()
        {
            if (_isTranslating || lvHistory.SelectedItems.Count == 0
                || lvHistory.SelectedItems[0].Tag is not TranslationResult result)
            {
                return;
            }

            // Algılanan dil listede yoksa "Dili otomatik algıla" seçilir.
            if (!SelectLanguage(cmbSource, result.SourceLang.Code))
            {
                SelectLanguage(cmbSource, AppConstants.AutoDetectCode);
            }

            SelectLanguage(cmbTarget, result.TargetLang.Code);
            txtInput.Text = result.SourceText;
            txtOutput.Text = result.TranslatedText;
            SetStatus(AppConstants.StatusLoadedFromHistory, AppConstants.ColorReady);
            txtInput.Focus();
        }

        /// <summary>ComboBox'ta verilen koda sahip dili seçer; bulursa true döner.</summary>
        private static bool SelectLanguage(ComboBox comboBox, string code)
        {
            for (int i = 0; i < comboBox.Items.Count; i++)
            {
                if (comboBox.Items[i] is Language language
                    && string.Equals(language.Code, code, StringComparison.OrdinalIgnoreCase))
                {
                    comboBox.SelectedIndex = i;
                    return true;
                }
            }

            return false;
        }
    }
}
