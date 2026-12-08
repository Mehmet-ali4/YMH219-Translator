using System.Diagnostics;

namespace YMH219Translator
{
    internal static class Program
    {
        /// <summary>
        /// Uygulamanın giriş noktası.
        /// </summary>
        [STAThread]
        private static void Main()
        {
            // Yakalanmayan UI istisnaları uygulamayı kapatmasın; ThreadException olayına yönlendirilsin.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

            ApplicationConfiguration.Initialize();

            // Uygulama boyunca TEK HttpClient örneği: servis bunu kullanır, form HttpClient'ı hiç görmez.
            // using: uygulama kapanınca HttpClient Dispose edilir.
            using var httpClient = new HttpClient();
            var translationService = new CeviriServisi(httpClient);

            Application.Run(new Form1(translationService));
        }

        /// <summary>UI iş parçacığında yakalanmamış bir istisna olursa kullanıcıyı bilgilendirir; uygulama açık kalır.</summary>
        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            Debug.WriteLine(e.Exception);
            MessageBox.Show(AppConstants.ErrUnexpected, AppConstants.MsgTitleError,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        /// <summary>Gözlemlenmemiş Task istisnalarını "gözlemlendi" olarak işaretler.</summary>
        private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            Debug.WriteLine(e.Exception);
            e.SetObserved();
        }
    }
}
