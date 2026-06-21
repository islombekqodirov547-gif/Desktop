using System;
using System.Windows;
using System.Windows.Media;

namespace StoreSystem.Desktop
{
    // ═══════════════════════════════════════════════════════════
    //  ScreenFit — oynani har qanday monitor o'lchamiga moslaydi
    //  ─────────────────────────────────────────────────────────
    //  Oyna HECH QACHON ekrandan (taskbar'siz ish maydonidan) katta
    //  bo'lmaydi. Agar dizayn o'lchami kichik monitorga sig'masa, oyna
    //  avtomatik kichrayadi va markazga joylashadi — shunda hech bir
    //  qism (tugmalar, pastki panel) ekran chetidan chiqib ketmaydi.
    //
    //  Faqat oddiy (Normal) holatdagi oynalarga ta'sir qiladi; to'liq
    //  ekran (Maximized) oynalarga tegmaydi.
    // ═══════════════════════════════════════════════════════════
    internal static class ScreenFit
    {
        public static void Apply(Window w)
        {
            // SourceInitialized — birinchi chizishdan oldin (eng to'g'ri payt)
            w.SourceInitialized += (_, _) => Fit(w);
            // Loaded — SizeToContent (o'lchami kontentga qarab) oynalar uchun qayta hisob
            w.Loaded += (_, _) => Fit(w);
        }

        private static void Fit(Window w)
        {
            if (w.WindowState != WindowState.Normal) return; // maximized/minimized oynalarga tegmaymiz

            var wa = SystemParameters.WorkArea; // DIP birligida, taskbar hisobga olingan

            // 1) Minimal cheklovlar ekran o'lchamidan oshib ketmasin
            if (!double.IsNaN(w.MinWidth) && w.MinWidth > wa.Width) w.MinWidth = wa.Width;
            if (!double.IsNaN(w.MinHeight) && w.MinHeight > wa.Height) w.MinHeight = wa.Height;

            // 2) Maksimal o'lcham = ish maydoni (shu sabab oyna ekrandan oshmaydi)
            w.MaxWidth = wa.Width;
            w.MaxHeight = wa.Height;

            // 3) Joriy o'lchamni cheklaymiz
            double curW = double.IsNaN(w.Width) ? w.ActualWidth : w.Width;
            double curH = double.IsNaN(w.Height) ? w.ActualHeight : w.Height;
            if (curW > wa.Width) w.Width = wa.Width;
            if (curH > wa.Height) w.Height = wa.Height;

            // 4) Ish maydoni ichida markazlashtiramiz
            double finalW = double.IsNaN(w.Width) ? w.ActualWidth : w.Width;
            double finalH = double.IsNaN(w.Height) ? w.ActualHeight : w.Height;
            if (finalW > 0) w.Left = wa.Left + Math.Max(0, (wa.Width - finalW) / 2);
            if (finalH > 0) w.Top = wa.Top + Math.Max(0, (wa.Height - finalH) / 2);
        }

        // ═══════════════════════════════════════════════════════════
        //  AvtoMasshtab — kontentni har qanday monitorga moslaydi
        //  ─────────────────────────────────────────────────────────
        //  Oyna o'lchami dizayn o'lchamidan (designW × designH) kichik
        //  bo'lsa — butun kontent proporsional ravishda kichrayadi
        //  (LayoutTransform orqali), shunda HECH NARSA kesilmaydi va
        //  scroll qilish shart bo'lmaydi. Katta monitorda 1.0 dan
        //  oshmaydi (matn xunuk cho'zilib ketmasligi uchun) — kenglik
        //  esa "*" ustun orqali baribir to'liq egallanadi.
        // ═══════════════════════════════════════════════════════════
        public static void ApplyAutoScale(Window w, ScaleTransform scale,
                                          double designW, double designH,
                                          double minScale = 0.55, double maxScale = 1.0)
        {
            void Recompute()
            {
                double availW = w.ActualWidth;
                double availH = w.ActualHeight;
                if (availW <= 0 || availH <= 0) return;

                // Ekranga sig'adigan eng katta masshtab (hech narsa kesilmaydi).
                double fit = Math.Min(availW / designW, availH / designH);

                double s;
                if (DisplaySettings.Manual)
                {
                    // Foydalanuvchi tanlagan masshtab — lekin "fit" dan oshmaydi
                    // (shunda hech qachon ekrandan chiqib/kesilib ketmaydi).
                    s = Math.Min(DisplaySettings.Scale, fit);
                    if (s < 0.40) s = 0.40;
                    if (s > 1.50) s = 1.50;
                }
                else
                {
                    // Avtomatik: sig'dirib, lekin kattada 1.0 dan oshirmaymiz.
                    s = fit;
                    if (s < minScale) s = minScale;
                    if (s > maxScale) s = maxScale;
                }

                if (Math.Abs(scale.ScaleX - s) > 0.001)
                {
                    scale.ScaleX = s;
                    scale.ScaleY = s;
                }
            }

            w.SizeChanged += (_, _) => Recompute();
            w.Loaded += (_, _) => Recompute();
            w.StateChanged += (_, _) => Recompute();
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  EKRAN (DISPLAY) SOZLAMASI — keshlangan o'qish
    //  ─────────────────────────────────────────────────────────
    //  ClientConfig'dagi DisplayMode/UiScalePercent qiymatlarini xotirada
    //  saqlaydi (har bir oyna o'lchamida diskdan o'qimaslik uchun). Login
    //  oynasida sozlama o'zgarsa — Reload() chaqiriladi.
    // ═══════════════════════════════════════════════════════════
    internal static class DisplaySettings
    {
        /// <summary>true bo'lsa — foydalanuvchi qo'lda masshtab tanlagan.</summary>
        public static bool Manual { get; private set; }

        /// <summary>Qo'lda tanlangan masshtab (1.0 = 100%).</summary>
        public static double Scale { get; private set; } = 1.0;

        /// <summary>Joriy foiz (UI da ko'rsatish uchun).</summary>
        public static int Percent { get; private set; } = 100;

        static DisplaySettings() => Reload();

        public static void Reload()
        {
            var c = ClientConfig.Load();
            Manual = string.Equals(c.DisplayMode, "Manual", StringComparison.OrdinalIgnoreCase);
            int p = c.UiScalePercent;
            if (p < 40) p = 40;
            if (p > 150) p = 150;
            Percent = p;
            Scale = p / 100.0;
        }
    }
}
