using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace StoreSystem.Desktop
{
    /// <summary>Ilova mavzusi (rang rejimi).</summary>
    public enum ThemeMode
    {
        /// <summary>Tungi (qora) rejim — eski ko'rinish.</summary>
        Dark,
        /// <summary>Kunduzgi (oq) rejim — quyoshda ham yaxshi ko'rinadi.</summary>
        Light
    }

    /// <summary>
    /// Ilova bo'ylab tungi (Dark) va kunduzgi (Light) rejimni boshqaradi.
    ///
    /// Ishlash printsipi: barcha oynalar va dialoglar ranglarni nomli "brush"lar
    /// orqali oladi. Bu klass o'sha brushlarning rangini JOYIDA (in-place) o'zgartiradi —
    /// shu sabab {StaticResource ...} orqali bog'langan har bir element (hatto ochiq
    /// turgan oynalar ham) avtomatik ravishda yangi rangga o'tadi. Hech narsani qayta
    /// ochish shart emas.
    /// </summary>
    public static class ThemeManager
    {
        /// <summary>Joriy faol rejim.</summary>
        public static ThemeMode Current { get; private set; } = ThemeMode.Dark;

        /// <summary>Hozir kunduzgi rejimdami?</summary>
        public static bool IsLight => Current == ThemeMode.Light;

        /// <summary>Rejim o'zgarganda chaqiriladi (masalan, tugma ikonkasini yangilash uchun).</summary>
        public static event Action? ThemeChanged;

        // ── Bitta rangli brushlar: kalit -> (tungi rang, kunduzgi rang) ──
        // Tungi qiymatlar mavjud XAML bilan bir xil — shuning uchun tungi rejim
        // ko'rinishi o'zgarmaydi. Kunduzgi qiymatlar oq fonda yaxshi o'qiladigan
        // qilib tanlangan.
        private static readonly Dictionary<string, (string dark, string light)> Solids = new()
        {
            // ── Fonlar ──
            ["BgDarkBrush"] = ("#0B1120", "#EAEEF5"), // oyna asosiy foni
            ["BgCardBrush"] = ("#131C27", "#FFFFFF"), // App.xaml karta varianti
            ["BgPanelBrush"] = ("#0F172A", "#FFFFFF"), // yuqori panel / sidebar
            ["CardBgBrush"] = ("#131D33", "#FFFFFF"), // kartalar
            ["FormBgBrush"] = ("#0F172A", "#FFFFFF"), // login forma paneli
            ["InputBgBrush"] = ("#1E293B", "#F1F5F9"), // kiritish maydonlari
            ["InputBorderBrush"] = ("#334155", "#CBD5E1"),
            ["BorderBrush2"] = ("#1F2A44", "#E2E8F0"),
            ["ChipBgBrush"] = ("#1A2840", "#E8EEF7"), // foydalanuvchi chip / logo fon
            ["InsetBgBrush"] = ("#0B1322", "#E4EAF3"), // ichki o'yiq (view toggle)
            ["PopupBgBrush"] = ("#1A2438", "#FFFFFF"), // ochiluvchi ro'yxat foni
            ["NavHoverBrush"] = ("#22314E", "#E2E8F0"), // sidebar tugma hover
            ["RowHoverBrush"] = ("#1B2940", "#EEF3FA"), // jadval qator hover
            ["RowSelectedBrush"] = ("#243B5C", "#D7E6FB"), // jadval tanlangan qator
            ["ScrollThumbBrush"] = ("#3A4A66", "#BFCAD9"), // scroll dastagi
            ["ItemHoverBrush"] = ("#27324B", "#E2E8F0"), // ro'yxat element hover
            ["ItemSelectedBrush"] = ("#33415580", "#D7E6FB"),
            ["DebtRowBgBrush"] = ("#3A1414", "#FDE5E5"), // qarzdor mijoz qatori
            ["DebtRowHoverBrush"] = ("#4A1A1A", "#FBD0D0"),
            ["DebtRowTextBrush"] = ("#FCA5A5", "#B91C1C"),

            // ── Matn ranglari ──
            ["TextPrimaryBrush"] = ("#F8FAFC", "#0F172A"),
            ["TextSecondaryBrush"] = ("#94A3B8", "#475569"),
            ["TextMutedBrush"] = ("#64748B", "#64748B"), // #8A98AC kunduzgi oq fonda juda oqarib ketardi, endi yaxshi o'qiladi

            // ── Urg'u (accent) ranglar — kunduzda oq fonda o'qilishi uchun quyuqroq ──
            ["AccentGoldBrush"] = ("#F59E0B", "#C67C00"),
            ["AccentGoldLightBrush"] = ("#FCD34D", "#B45309"),
            ["AccentGreenBrush"] = ("#34D399", "#15803D"),
            ["AccentBlueBrush"] = ("#38BDF8", "#2563EB"),
            ["AccentRedBrush"] = ("#F87171", "#DC2626"),
            ["BadgeTextBrush"] = ("#0F172A", "#FFFFFF"), // Tungi rejimda to'q ko'k, kunduzgi rejimda oq (tillarang fonda yaxshi ko'rinadi)
            ["AccentPurpleBrush"] = ("#A78BFA", "#7C3AED"), // "Plastik" summasi matni
            ["GoldSolidBrush"] = ("#F59E0B", "#C67C00"),
            ["ErrorBrush"] = ("#F87171", "#DC2626"),

            // ── Admin dashboard KPI kartalari ramkalari ──
            ["StatRevenueBorderBrush"] = ("#2A3A1A", "#EAD9A0"),
            ["StatProfitBorderBrush"] = ("#13321F", "#A7E0BE"),
            ["StatMoneyBorderBrush"] = ("#16273F", "#AFC9E8"),
            ["StatDebtBorderBrush"] = ("#3A1818", "#F1B6B6"),

            // ── Status beyjlari (✅ qarzsiz / ⚠️ qarzdor va h.k.) ──
            // Tungida quyuq tusli, kunduzda oq fonda nozik rangli — yaxshi o'qiladi.
            ["OkBgBrush"] = ("#0D2A1A", "#DCFCE7"), // yashil beyj foni
            ["OkTextBrush"] = ("#22C55E", "#15803D"), // yashil beyj matni
            ["DangerBgBrush"] = ("#3A1414", "#FEE2E2"), // qizil beyj foni
            ["DangerTextBrush"] = ("#F87171", "#DC2626"), // qizil beyj matni
            ["DangerSolidBrush"] = ("#7F1D1D", "#DC2626"), // to'q qizil pill (hisoblagich)

            // ── Ogohlantirish banneri (qarz muddati eslatmasi) ──
            ["WarnBgBrush"] = ("#3A2A0E", "#FEF3C7"),
            ["WarnBorderBrush"] = ("#7A4B12", "#F59E0B"),

            // ── Tugma "hover" qoplamasi: tungida nozik oq, kunduzda nozik quyuq ──
            // (shaffof — shu sabab oq va quyuq fonlarda ham ko'rinadi)
            ["HoverOverlayBrush"] = ("#14FFFFFF", "#0F0F172A"),
        };

        // ── Gradientli brushlar: kalit -> (tungi stoplar, kunduzgi stoplar) ──
        private static readonly Dictionary<string, (string[] dark, string[] light)> Gradients = new()
        {
            ["SidebarGradientBrush"] = (new[] { "#111827", "#0B1322" }, new[] { "#FFFFFF", "#F2F5FA" }),

            // ── Login chap "brend" paneli — tungida quyuq ko'k, kunduzda yumshoq och
            //    kulrang (o'ng tomondagi oq forma bilan uyg'unlashadi) ──
            ["BrandGradientBrush"] = (
                new[] { "#111827", "#1E293B", "#0B1120" },
                new[] { "#F1F5F9", "#E7ECF3", "#DCE3EC" }),

            // ── Admin dashboard KPI kartalari foni (tungida quyuq tusli, kunduzda
            //    oq fonda nozik rangli — quyoshda ham yaxshi o'qiladi) ──
            ["StatRevenueBgBrush"] = (new[] { "#1E2A12", "#131D33" }, new[] { "#FBF3DF", "#FFFFFF" }),
            ["StatProfitBgBrush"] = (new[] { "#0D2A1A", "#131D33" }, new[] { "#E6F7EE", "#FFFFFF" }),
            ["StatMoneyBgBrush"] = (new[] { "#0F2236", "#131D33" }, new[] { "#E6F0FB", "#FFFFFF" }),
            ["StatDebtBgBrush"] = (new[] { "#2A1010", "#131D33" }, new[] { "#FCEAEA", "#FFFFFF" }),
        };

        private static string FilePath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "StoreSystem", "theme.txt");

        /// <summary>Saqlangan rejimni o'qiydi (ilova ochilganda bir marta chaqiriladi).</summary>
        public static void Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var s = File.ReadAllText(FilePath).Trim();
                    Current = s.Equals("Light", StringComparison.OrdinalIgnoreCase)
                        ? ThemeMode.Light
                        : ThemeMode.Dark;
                }
            }
            catch { Current = ThemeMode.Dark; }
        }

        private static void Save()
        {
            try
            {
                var dir = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(FilePath, Current == ThemeMode.Light ? "Light" : "Dark");
            }
            catch { /* saqlab bo'lmasa ham ilova ishlayveradi */ }
        }

        /// <summary>Tungi <-> kunduzgi rejimni almashtiradi.</summary>
        public static void Toggle()
            => Set(Current == ThemeMode.Dark ? ThemeMode.Light : ThemeMode.Dark);

        /// <summary>Rejimni o'rnatadi, hamma joyga qo'llaydi va saqlaydi.</summary>
        public static void Set(ThemeMode mode)
        {
            Current = mode;
            ApplyAll();
            Save();
            try { ThemeChanged?.Invoke(); } catch { /* tinglovchi xatosi ilovani buzmasin */ }
        }

        /// <summary>Joriy mavzuni App resurslariga, barcha ochiq oynalarga va dialoglarga qo'llaydi.</summary>
        public static void ApplyAll()
        {
            bool light = IsLight;
            var app = Application.Current;
            if (app != null)
            {
                ApplyToDictionary(app.Resources, light);
                foreach (Window w in app.Windows)
                {
                    try { ApplyToDictionary(w.Resources, light); } catch { }
                }
            }
            DialogKit.ApplyTheme(light);
        }

        /// <summary>Bitta oynaga joriy mavzuni qo'llaydi — oyna konstruktorida chaqiriladi.</summary>
        public static void ApplyToWindow(Window w)
        {
            if (w == null) return;
            try { ApplyToDictionary(w.Resources, IsLight); } catch { }
        }

        private static void ApplyToDictionary(ResourceDictionary rd, bool light)
        {
            if (rd == null) return;

            foreach (var kv in Solids)
            {
                if (rd.Contains(kv.Key) && rd[kv.Key] is SolidColorBrush b)
                {
                    var yangiRang = Parse(light ? kv.Value.light : kv.Value.dark);
                    if (!b.IsFrozen)
                    {
                        b.Color = yangiRang; // Joyida o'zgartirish
                    }
                    else
                    {
                        rd[kv.Key] = new SolidColorBrush(yangiRang); // Muzlagan bo'lsa yangisiga almashtirish
                    }
                }
            }

            foreach (var kv in Gradients)
            {
                if (rd.Contains(kv.Key) && rd[kv.Key] is LinearGradientBrush g)
                {
                    var cols = light ? kv.Value.light : kv.Value.dark;
                    if (!g.IsFrozen)
                    {
                        for (int i = 0; i < g.GradientStops.Count && i < cols.Length; i++)
                            g.GradientStops[i].Color = Parse(cols[i]);
                    }
                    else
                    {
                        // Muzlagan bo'lsa, xuddi shu o'lchamlarda yangi gradient yaratib almashtiramiz
                        var yangiGradient = new LinearGradientBrush
                        {
                            StartPoint = g.StartPoint,
                            EndPoint = g.EndPoint
                        };
                        for (int i = 0; i < g.GradientStops.Count && i < cols.Length; i++)
                        {
                            yangiGradient.GradientStops.Add(new GradientStop(Parse(cols[i]), g.GradientStops[i].Offset));
                        }
                        rd[kv.Key] = yangiGradient;
                    }
                }
            }
        }

        /// <summary>"#RRGGBB" yoki "#AARRGGBB" formatdagi rangni o'qiydi.</summary>
        public static Color Parse(string hex)
        {
            try { return (Color)ColorConverter.ConvertFromString(hex)!; }
            catch { return Colors.Magenta; }
        }

        /// <summary>
        /// Tugmani tungi/kunduzgi almashtirgich sifatida ulaydi: ikonkani o'rnatadi,
        /// bosilganda rejimni almashtiradi va rejim o'zgarganda ikonkani yangilaydi.
        /// </summary>
        public static void HookToggleButton(System.Windows.Controls.Button? btn)
        {
            if (btn == null) return;
            UpdateGlyph(btn);
            btn.Click += (_, _) => Toggle();

            // Rejim o'zgarganda ikonkani yangilaymiz.
            Action handler = () => UpdateGlyph(btn);
            ThemeChanged += handler;

            // Oyna yopilganda tinglovchini olib tashlaymiz (xotira oqib ketmasligi uchun).
            btn.Loaded += (_, _) =>
            {
                var w = Window.GetWindow(btn);
                if (w != null) w.Closed += (_, _) => ThemeChanged -= handler;
            };
        }

        private static void UpdateGlyph(System.Windows.Controls.Button btn)
        {
            // Tungi rejimda — quyosh (kunduzga o'tish), kunduzda — oy (tunga o'tish).
            btn.Content = IsLight ? "🌙" : "☀";
            btn.ToolTip = IsLight ? "Tungi rejimga o'tish" : "Kunduzgi rejimga o'tish";
        }
    }
}