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

                double s = Math.Min(availW / designW, availH / designH);
                if (s < minScale) s = minScale;
                if (s > maxScale) s = maxScale;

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
}
