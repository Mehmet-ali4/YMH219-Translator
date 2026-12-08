using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace YMH219Translator
{
    /// <summary>
    /// Ana form. Yalnızca arayüz ve olay bağlama işlerini yapar;
    /// çeviri <see cref="CeviriServisi"/>'ne devredilir ve form doğrudan HttpClient kullanmaz.
    /// </summary>
    public partial class Form1 : Form
    {
        private readonly CeviriServisi _translationService;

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

        private void LoadLanguageLists()
        {
            cmbSource.Items.AddRange(LanguageCatalog.SourceLanguages.ToArray<object>());
            cmbTarget.Items.AddRange(LanguageCatalog.TargetLanguages.ToArray<object>());

            SelectLanguage(cmbSource, AppConstants.DefaultSourceCode);
            SelectLanguage(cmbTarget, AppConstants.DefaultTargetCode);
        }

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
                // await, isteği beklerken UI iş parçacığını serbest bırakır.
                TranslationResult result = await _translationService.TranslateAsync(
                    txtInput.Text, from, to, cancellationSource.Token);

                // await sonrası UI iş parçacığına dönüldüğü için Invoke gerekmez.
                txtOutput.Text = result.TranslatedText;
                SetStatus(AppConstants.StatusDone, AppConstants.ColorSuccess);
            }
            catch (OperationCanceledException) when (cancellationSource.IsCancellationRequested)
            {
                // Form kapanırken iptal edildi; hata mesajı gösterilmez.
            }
            catch (TranslationException ex)
            {
                ShowError(ex.UserMessage, ex.Kind == TranslationErrorKind.InvalidInput);
            }
            catch (Exception ex)
            {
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

                if (!IsDisposed)
                {
                    SetBusy(false);
                }
            }
        }

        private void txtInput_TextChanged(object? sender, EventArgs e) => UpdateControlStates();

        private void cmbSource_SelectedIndexChanged(object? sender, EventArgs e) => UpdateControlStates();

        private void btnSwap_Click(object? sender, EventArgs e)
        {
            if (cmbSource.SelectedItem is not Language from || cmbTarget.SelectedItem is not Language to || from.IsAutoDetect)
            {
                return;
            }

            SelectLanguage(cmbSource, to.Code);
            SelectLanguage(cmbTarget, from.Code);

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

        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            _cancellationSource?.Cancel();
        }

        private void Form1_FormClosed(object? sender, FormClosedEventArgs e)
        {
            _cancellationSource?.Dispose();
            _cancellationSource = null;
        }

        private void SetBusy(bool busy)
        {
            _isTranslating = busy;
            progressBar.Visible = busy;

            if (busy)
            {
                SetStatus(AppConstants.StatusTranslating, AppConstants.ColorBusy);
            }

            UpdateControlStates();
        }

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
        }

        private void SetStatus(string text, Color color)
        {
            lblStatus.Text = text;
            lblStatus.ForeColor = color;
            statusLabel.Text = text;
            statusLabel.ForeColor = color;
        }

        private void ShowError(string message, bool isWarning)
        {
            if (IsDisposed)
            {
                return;
            }

            SetStatus(AppConstants.StatusErrorPrefix + message, AppConstants.ColorError);
            MessageBox.Show(this, message,
                isWarning ? AppConstants.MsgTitleWarning : AppConstants.MsgTitleError,
                MessageBoxButtons.OK,
                isWarning ? MessageBoxIcon.Warning : MessageBoxIcon.Error);
        }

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
