using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Threading;

namespace StoreSystem.Desktop
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Saqlangan rang rejimini (tungi/kunduzgi) o'qib, ilovaga qo'llaymiz.
            ThemeManager.Load();
            ThemeManager.ApplyAll();

            // Tutib qolinmagan barcha xatolarni to'liq (InnerException bilan) ko'rsatamiz.
            // Bu XamlParseException kabi "WrapException" xatolarining ASL sababini ochib beradi.
            DispatcherUnhandledException += (_, args) =>
            {
                Report(args.Exception, "UI");
                args.Handled = true; // ilova birdan yopilib ketmasin
            };

            AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            {
                if (args.ExceptionObject is Exception ex) Report(ex, "AppDomain");
            };
        }

        private static void Report(Exception ex, string source)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"[{source}] {ex.GetType().Name}");
            sb.AppendLine(ex.Message);

            // Eng muhimi — ichki (Inner) xatolar zanjiri
            var inner = ex.InnerException;
            int depth = 1;
            while (inner != null && depth <= 8)
            {
                sb.AppendLine();
                sb.AppendLine($"--- Inner #{depth}: {inner.GetType().Name} ---");
                sb.AppendLine(inner.Message);
                inner = inner.InnerException;
                depth++;
            }

            sb.AppendLine();
            sb.AppendLine("================ TO'LIQ (stack trace) ================");
            sb.AppendLine(ex.ToString());

            // Desktopga jesko_error.txt sifatida saqlaymiz
            try
            {
                var path = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    "jesko_error.txt");
                File.WriteAllText(path, sb.ToString());
            }
            catch { /* yozib bo'lmasa ham, MessageBox ko'rsatamiz */ }

            MessageBox.Show(
                sb.ToString(),
                "JESKO — Xatolik tafsiloti (Desktopdagi jesko_error.txt ga saqlandi)",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}