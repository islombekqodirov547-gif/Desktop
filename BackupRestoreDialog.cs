using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Microsoft.Win32;
using Newtonsoft.Json;

namespace StoreSystem.Desktop
{
    // ═══════════════════════════════════════════════════════════
    //  ZAXIRA / TIKLASH oynasi
    //  ─────────────────────────────────────────────────────────
    //  • Zaxira yaratish: butun baza bitta .jeskobackup fayliga saqlanadi
    //    (fleshka yoki D: diskка qo'yib qo'yiladi).
    //  • Zaxiradan tiklash: tanlangan fayldan butun baza to'liq tiklanadi.
    //    Muvaffaqiyatli tugagach ilova yopiladi — qayta ochilganda eski
    //    baza (xodimlar, mahsulotlar, mijozlar...) joyida bo'ladi.
    // ═══════════════════════════════════════════════════════════
    public class BackupRestoreDialog : Window
    {
        // Tiklash muvaffaqiyatli tugadimi? (MainWindow buni ko'rib ilovani yopadi)
        public bool RestoreCompleted { get; private set; }

        private readonly StackPanel _body;

        public BackupRestoreDialog()
        {
            _body = DialogKit.BuildShell(this, "💾", "Zaxira / Tiklash", 520);
            StepHome();
        }

        // ── Bosh ekran: ikki amal ───────────────────────────────
        private void StepHome()
        {
            var intro = Para(
                "Bu yerda butun do'kon bazasini (mahsulotlar, mijozlar, xodimlar, " +
                "buyurtmalar, qarzlar — hammasi) bitta faylga saqlab qo'yishingiz yoki " +
                "oldin saqlangan fayldan to'liq tiklashingiz mumkin.");


            // Zaxira yaratish kartochkasi (gold)
            var exportBtn = DialogKit.GoldButton("💾   Zaxira nusxa olish (saqlash)", 440, 56);
            exportBtn.HorizontalAlignment = HorizontalAlignment.Center;
            exportBtn.Margin = new Thickness(0, 18, 0, 0);
            exportBtn.Click += (_, _) => DoExport();

            var exportHint = Hint(
                "Butun bazani bitta faylga saqlaydi. Faylni fleshka yoki boshqa " +
                "diskka (masalan D:) ko'chirib qo'ying — shunda hech narsadan qo'rqmaysiz.");

            // Zaxiradan tiklash kartochkasi (blue)
            var restoreBtn = DialogKit.MakeButton("♻️   Zaxiradan tiklash (yuklash)",
                DialogKit.Blue, DialogKit.BlueHover, Brushes.White, 440, 56, 15);
            restoreBtn.HorizontalAlignment = HorizontalAlignment.Center;
            restoreBtn.Margin = new Thickness(0, 16, 0, 0);
            restoreBtn.Click += (_, _) => StepRestoreWarn();

            var restoreHint = Hint(
                "Diqqat: tiklash joriy bazaning o'rniga saqlangan faylni qo'yadi. " +
                "Yangi (bo'sh) bazaga eski ma'lumotlarni qaytarish uchun ishlatiladi.");

            SetBody(intro, exportBtn, exportHint,
                    DialogKit.Divider(), restoreBtn, restoreHint,
                    ButtonRowClose());
        }


        // ── ZAXIRA YARATISH (export) ─────────────────────────────
        private async void DoExport()
        {
            var dlg = new SaveFileDialog
            {
                Title = "Zaxira faylini saqlash",
                FileName = $"JESKO-baza-{DateTime.Now:yyyy-MM-dd-HHmm}.jeskobackup",
                Filter = "JESKO zaxira (*.jeskobackup)|*.jeskobackup|Barcha fayllar (*.*)|*.*",
                AddExtension = true,
                OverwritePrompt = true
            };
            if (dlg.ShowDialog(this) != true) return;

            ShowLoading("Zaxira tayyorlanmoqda, iltimos kuting...");

            byte[]? data = null;
            string? error = null;
            try { data = await ApiClient.DownloadBytesAsync("api/Backup/download"); }
            catch (Exception ex) { error = ex.Message; }

            await Task.Delay(700); // animatsiya ko'rinishi uchun

            if (data == null || data.Length == 0)
            {
                StepError("Zaxira yaratib bo'lmadi",
                    "Server bilan aloqa yo'q yoki javob bo'sh keldi. API ishlayotganini tekshirib qaytadan urinib ko'ring."
                    + (error != null ? "\n\nTexnik: " + error : ""));
                return;
            }

            try
            {
                await File.WriteAllBytesAsync(dlg.FileName, data);
            }
            catch (Exception ex)
            {
                StepError("Faylni saqlab bo'lmadi",
                    "Tanlangan joyga yozishda xatolik. Boshqa papka tanlab ko'ring.\n\nTexnik: " + ex.Message);
                return;
            }

            StepExportSuccess(dlg.FileName, data.Length);
        }


        private void StepExportSuccess(string path, long size)
        {
            var ok = DialogKit.GoldButton("Tushunarli", 170, 46);
            ok.Click += (_, _) => StepHome();

            var openFolder = DialogKit.MakeButton("📂 Papkani ochish", DialogKit.InputBg,
                DialogKit.InputBorder, DialogKit.TextSecond, 170, 46, 13);
            openFolder.Margin = new Thickness(0, 0, 10, 0);
            openFolder.Click += (_, _) =>
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments = $"/select,\"{path}\""
                    });
                }
                catch { }
            };

            SetBody(
                Emoji("✅"),
                Title2("Zaxira tayyor!"),
                Para("Butun baza muvaffaqiyatli saqlandi:"),
                PathBox(path),
                Hint($"Hajmi: {FormatSize(size)}. Ushbu faylni fleshka yoki boshqa diskka " +
                     "ko'chirib qo'ying — keyin kerak bo'lganda shu fayldan to'liq tiklaysiz."),
                Row(openFolder, ok));
        }


        // ── ZAXIRADAN TIKLASH: ogohlantirish + fayl tanlash ──────
        private void StepRestoreWarn()
        {
            var warnBox = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x2A, 0x18, 0x10)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x92, 0x40, 0x0E)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(0, 6, 0, 4),
                Child = new TextBlock
                {
                    Text = "Tiklash joriy bazaning o'rniga tanlangan fayldagi bazani qo'yadi. " +
                           "Joriy ma'lumotlar shu fayldagi ma'lumotlarga almashtiriladi.\n\n" +
                           "Xavfsizlik uchun tizim tiklashdan oldin joriy bazani avtomatik " +
                           "zaxiralab qo'yadi.",
                    Foreground = new SolidColorBrush(Color.FromRgb(0xFD, 0xBA, 0x74)),
                    FontSize = 13,
                    TextWrapping = TextWrapping.Wrap
                }
            };

            var pick = DialogKit.MakeButton("📁  Zaxira faylini tanlash", DialogKit.Blue,
                DialogKit.BlueHover, Brushes.White, 260, 50, 14);
            pick.Click += (_, _) => PickAndRestore();

            var back = DialogKit.MakeButton("◀ Orqaga", DialogKit.InputBg, DialogKit.InputBorder,
                DialogKit.TextSecond, 130, 50, 13);
            back.Margin = new Thickness(0, 0, 10, 0);
            back.Click += (_, _) => StepHome();

            SetBody(
                Emoji("♻️"),
                Title2("Zaxiradan tiklash"),
                warnBox,
                Hint("Davom etish uchun avval saqlangan .jeskobackup faylini tanlang."),
                Row(back, pick));
        }


        private async void PickAndRestore()
        {
            var dlg = new OpenFileDialog
            {
                Title = "Tiklash uchun zaxira faylini tanlang",
                Filter = "JESKO zaxira (*.jeskobackup)|*.jeskobackup|Baza fayli (*.db)|*.db|Barcha fayllar (*.*)|*.*",
                CheckFileExists = true,
                Multiselect = false
            };
            if (dlg.ShowDialog(this) != true) return;

            byte[] data;
            try { data = await File.ReadAllBytesAsync(dlg.FileName); }
            catch (Exception ex)
            {
                StepError("Faylni o'qib bo'lmadi", "Tanlangan faylni ochishda xatolik.\n\nTexnik: " + ex.Message);
                return;
            }

            if (data.Length == 0)
            {
                StepError("Fayl bo'sh", "Tanlangan fayl bo'sh. Boshqa fayl tanlang.");
                return;
            }

            ShowLoading("Baza tiklanmoqda, iltimos kuting...\nIltimos, ilovani yopmang.");

            (bool ok, string body) result;
            try { result = await ApiClient.UploadFileAsync("api/Backup/restore",
                                System.IO.Path.GetFileName(dlg.FileName), data); }
            catch (Exception ex) { result = (false, ex.Message); }

            await Task.Delay(900); // animatsiya ko'rinishi uchun

            if (result.ok) StepRestoreSuccess();
            else StepError("Tiklashda xatolik", FriendlyError(result.body));
        }


        // ── Tiklash muvaffaqiyatli — ilova yopiladi ──────────────
        private void StepRestoreSuccess()
        {
            var ok = DialogKit.GoldButton("Tushunarli — ilovani yopish", 280, 48);
            ok.Click += (_, _) =>
            {
                RestoreCompleted = true;
                DialogResult = true;
                Close();
            };

            SetBody(
                Emoji("✅"),
                Title2("Baza yangilandi!"),
                Para("Butun baza saqlangan zaxiradan to'liq tiklandi. " +
                     "Endi ilova yopiladi — qaytadan ochganingizda eski ma'lumotlaringiz " +
                     "(xodimlar, mahsulotlar, mijozlar, savdo tarixi) joyida bo'ladi."),
                Hint("Tugmani bosgach ilova yopiladi. So'ng uni qayta oching va eski " +
                     "login/parolingiz bilan kiring."),
                Row(ok));
        }

        // ── Umumiy xatolik ekrani ────────────────────────────────
        private void StepError(string title, string message)
        {
            var back = DialogKit.MakeButton("Bosh sahifa", DialogKit.InputBg, DialogKit.InputBorder,
                DialogKit.TextSecond, 150, 46, 13);
            back.Margin = new Thickness(0, 0, 10, 0);
            back.Click += (_, _) => StepHome();

            var close = DialogKit.MakeButton("Yopish", DialogKit.InputBg, DialogKit.InputBorder,
                DialogKit.TextSecond, 120, 46, 13);
            close.Click += (_, _) => { DialogResult = false; Close(); };

            SetBody(
                Emoji("❌"),
                Title2(title),
                Para(message),
                Row(back, close));
        }


        // ── Loading (aylanma spinner) ekrani ─────────────────────
        private void ShowLoading(string text)
        {
            var grid = new Grid { Width = 64, Height = 64, HorizontalAlignment = HorizontalAlignment.Center };
            grid.Children.Add(new Ellipse
            {
                Width = 64, Height = 64,
                Stroke = new SolidColorBrush(Color.FromRgb(0x23, 0x31, 0x4E)),
                StrokeThickness = 6
            });
            var rot = new RotateTransform(0);
            grid.Children.Add(new Ellipse
            {
                Width = 64, Height = 64,
                Stroke = DialogKit.Gold,
                StrokeThickness = 6,
                StrokeDashArray = new DoubleCollection(new double[] { 3, 1.2 }),
                StrokeDashCap = PenLineCap.Round,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = rot
            });

            var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 14, 0, 6) };
            sp.Children.Add(grid);
            sp.Children.Add(new TextBlock
            {
                Text = text,
                FontSize = 13,
                Foreground = DialogKit.TextSecond,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 18, 0, 0)
            });

            SetBody(Title2("Iltimos kuting..."), sp);
            rot.BeginAnimation(RotateTransform.AngleProperty,
                new DoubleAnimation(0, 360, new Duration(TimeSpan.FromSeconds(0.9)))
                { RepeatBehavior = RepeatBehavior.Forever });
        }


        // ── Yordamchi UI metodlari ───────────────────────────────
        private void SetBody(params UIElement[] items)
        {
            _body.Children.Clear();
            foreach (var it in items) _body.Children.Add(it);
        }

        private static TextBlock Para(string text) => new()
        {
            Text = text,
            FontSize = 13,
            Foreground = DialogKit.TextSecond,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 4)
        };

        private static TextBlock Hint(string text) => new()
        {
            Text = text,
            FontSize = 12,
            Foreground = DialogKit.TextMuted,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(2, 8, 0, 0)
        };

        private static TextBlock Title2(string text) => new()
        {
            Text = text,
            FontSize = 19,
            FontWeight = FontWeights.Bold,
            Foreground = DialogKit.TextPrimary,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 8)
        };

        private static TextBlock Emoji(string e) => new()
        {
            Text = e,
            FontSize = 54,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 2, 0, 10)
        };


        private static Border PathBox(string path) => new()
        {
            Background = new SolidColorBrush(Color.FromRgb(0x0D, 0x1F, 0x3A)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x1D, 0x4E, 0xD8)),
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(14, 10, 14, 10),
            Margin = new Thickness(0, 6, 0, 2),
            Child = new TextBox
            {
                Text = path,
                IsReadOnly = true,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = new SolidColorBrush(Color.FromRgb(0xFB, 0xBF, 0x24)),
                FontSize = 12.5,
                TextWrapping = TextWrapping.Wrap
            }
        };

        // Tugmalar qatori (o'ngga tekislangan)
        private static StackPanel Row(params UIElement[] buttons)
        {
            var sp = DialogKit.ButtonRow();
            foreach (var b in buttons) sp.Children.Add(b);
            return sp;
        }

        private StackPanel ButtonRowClose()
        {
            var close = DialogKit.MakeButton("Yopish", DialogKit.InputBg, DialogKit.InputBorder,
                DialogKit.TextSecond, 120, 44, 13);
            close.Click += (_, _) => { DialogResult = false; Close(); };
            return Row(close);
        }

        private static string FormatSize(long bytes)
        {
            if (bytes >= 1024 * 1024) return $"{bytes / (1024.0 * 1024.0):0.0} MB";
            if (bytes >= 1024) return $"{bytes / 1024.0:0.0} KB";
            return $"{bytes} bayt";
        }

        // Serverdan kelgan JSON xato xabarini odam o'qiydigan matnga aylantiradi
        private static string FriendlyError(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
                return "Server bilan aloqa yo'q. API ishlayotganini tekshirib qaytadan urinib ko'ring.";
            try
            {
                dynamic? obj = JsonConvert.DeserializeObject(body);
                string? msg = obj?.message;
                if (!string.IsNullOrWhiteSpace(msg)) return msg!;
            }
            catch { }
            return body.Length > 300 ? body.Substring(0, 300) : body;
        }
    }
}
