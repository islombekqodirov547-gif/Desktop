using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace StoreSystem.Desktop
{
    // ═══════════════════════════════════════════════════════════
    //  CHEGIRMA (SKIDKA) DIALOGI
    //  Kassir kutilayotgan buyurtmani ochib, mahsulotlarga chegirma beradi.
    //  Har bir mahsulot uchun asl narx ko'rsatiladi (1 dona va 1 blok hisobida).
    //  Kassir yangi narxni kiritadi — chegirma foizi va jami AVTOMATIK hisoblanadi.
    //  Blokli mahsulot uchun "dona / blok" tugmasi bilan yangi narxni DONA yoki
    //  BLOK bo'yicha kiritish mumkin (kassir o'zi tanlaydi).
    //  Saqlangach, natija (ItemId -> yangi DONA narxi) serverga yuboriladi.
    // ═══════════════════════════════════════════════════════════
    public class DiscountDialog : Window
    {
        // Saqlangach to'ldiriladi: har bir qator uchun ItemId va yangi (dona) narx.
        public List<DiscountResultItem> Result { get; } = new();

        private readonly OrderDto _order;
        private readonly List<Row> _rows = new();

        // Footer ko'rsatkichlari
        private TextBlock _txtOrigTotal = null!;
        private TextBlock _txtDiscount = null!;
        private TextBlock _txtNewTotal = null!;

        // Qatorga oid vidjetlar va holat
        private class Row
        {
            public OrderItemDto Item = null!;
            public TextBox NewPriceBox = null!;
            public TextBlock PercentText = null!;
            public TextBlock LineTotalText = null!;
            public TextBlock BlockInfoText = null!;
            public Button? ModeBtn;           // faqat blokli mahsulotda — dona/blok almashtirish
            public bool BlockMode;            // true => yangi narx BLOK bo'yicha kiritiladi
            public double NewUnitPrice;       // joriy (dona) narx — serverga yuboriladi
            public bool Updating;             // formatlashda rekursiyani oldini olish

            public int Qib => Item.IsBlockProduct ? (Item.Product?.QuantityInBlock ?? 1) : 1;
        }

        public DiscountDialog(OrderDto order)
        {
            _order = order;

            var body = DialogKit.BuildShell(this, "🏷", $"Chegirma (skidka) — Buyurtma #{order.Id}", 780);

            // ── Yuqori ma'lumot ──
            body.Children.Add(new TextBlock
            {
                Text = $"👤 {order.ClientName}    🛍 {order.SellerName}",
                FontSize = 13,
                Foreground = DialogKit.TextSecond,
                Margin = new Thickness(2, 0, 0, 6)
            });
            body.Children.Add(new TextBlock
            {
                Text = "Chegirma qilmoqchi bo'lgan mahsulotning «Yangi narx» maydoniga narxni kiriting — " +
                       "chegirma foizi va jami summa avtomatik hisoblanadi.  Blokli mahsulotda «dona / blok» " +
                       "tugmasi orqali narxni dona yoki blok bo'yicha kiritishingiz mumkin.",
                FontSize = 12,
                Foreground = DialogKit.TextMuted,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(2, 0, 0, 12)
            });

            // ── Ustun sarlavhalari ──
            body.Children.Add(BuildHeaderRow());

            // ── Mahsulot qatorlari ──
            foreach (var item in order.Items)
                body.Children.Add(BuildItemRow(item));

            // ── Footer: jamilar ──
            body.Children.Add(BuildFooter());

            // ── Tugmalar ──
            var btnRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 20, 0, 0)
            };
            var btnReset = DialogKit.MakeButton("↺  Chegirmani bekor qilish",
                DialogKit.InputBg, DialogKit.InputBorder, DialogKit.TextSecond, 210, 46, 13);
            btnReset.Click += (_, _) => ResetAll();
            var btnCancel = DialogKit.MakeButton("Yopish",
                DialogKit.InputBg, DialogKit.InputBorder, DialogKit.TextPrimary, 110, 46, 14);
            btnCancel.Margin = new Thickness(10, 0, 10, 0);
            btnCancel.Click += (_, _) => { DialogResult = false; Close(); };
            var btnSave = DialogKit.MakeButton("💾  Saqlash",
                DialogKit.Green, DialogKit.GreenHover, Brushes.White, 150, 46, 15);
            btnSave.Click += (_, _) => Save();

            btnRow.Children.Add(btnReset);
            btnRow.Children.Add(btnCancel);
            btnRow.Children.Add(btnSave);
            body.Children.Add(btnRow);

            Recalc();
        }

        // ── Ustun sarlavhalar qatori ──
        private UIElement BuildHeaderRow()
        {
            var g = NewRowGrid();
            g.Margin = new Thickness(6, 0, 6, 4);
            AddCell(g, 0, HeaderText("MAHSULOT"));
            AddCell(g, 1, HeaderText("ASL NARX"));
            AddCell(g, 2, HeaderText("YANGI NARX"));
            AddCell(g, 3, HeaderText("CHEGIRMA"));
            AddCell(g, 4, HeaderText("JAMI"));
            return g;
        }

        private static TextBlock HeaderText(string t) => new TextBlock
        {
            Text = t,
            FontSize = 10.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = DialogKit.TextMuted,
            VerticalAlignment = VerticalAlignment.Center
        };

        // ── Bitta mahsulot qatori ──
        private UIElement BuildItemRow(OrderItemDto item)
        {
            var row = new Row { Item = item, NewUnitPrice = item.Price };

            var card = new Border
            {
                Background = DialogKit.InputBg,
                BorderBrush = DialogKit.Border2,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(0, 0, 0, 8)
            };

            var g = NewRowGrid();

            // 0: nomi + miqdor
            var nameSp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            nameSp.Children.Add(new TextBlock
            {
                Text = item.Product?.Name ?? $"#{item.ProductId}",
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = DialogKit.TextPrimary,
                TextWrapping = TextWrapping.Wrap
            });
            nameSp.Children.Add(new TextBlock
            {
                Text = $"🔢 {item.QtyDisplay}",
                FontSize = 11.5,
                Foreground = DialogKit.TextMuted,
                Margin = new Thickness(0, 2, 0, 0)
            });
            AddCell(g, 0, nameSp);

            // 1: asl narx (1 dona) + (1 blok)
            var origSp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            origSp.Children.Add(new TextBlock
            {
                Text = $"{item.EffectiveOriginalPrice:N0}",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = DialogKit.TextSecond
            });
            origSp.Children.Add(new TextBlock
            {
                Text = item.IsBlockProduct
                    ? $"1 blok: {item.OriginalBlockPrice:N0}"
                    : "1 dona",
                FontSize = 10.5,
                Foreground = DialogKit.TextMuted,
                Margin = new Thickness(0, 1, 0, 0)
            });
            AddCell(g, 1, origSp);

            // 2: yangi narx (tahrirlanadi) + dona/blok tugmasi
            var newSp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var (bd, box) = DialogKit.TextField(SpaceFormat(item.Price), 40);
            box.FontSize = 15;
            box.FontWeight = FontWeights.Bold;
            box.TextChanged += (_, _) => OnPriceChanged(row);
            row.NewPriceBox = box;
            newSp.Children.Add(bd);

            // Dona / blok almashtirish tugmasi (faqat blokli mahsulotda).
            // PlainButton — hover handler yo'q, shuning uchun tanlangan (gold) holat saqlanadi.
            if (item.IsBlockProduct)
            {
                var modeBtn = DialogKit.PlainButton("🔢 Dona narx", 28, 11);
                modeBtn.Width = 130;
                modeBtn.Background = DialogKit.InputBg;
                modeBtn.Foreground = DialogKit.TextSecond;
                modeBtn.HorizontalAlignment = HorizontalAlignment.Left;
                modeBtn.Margin = new Thickness(2, 5, 0, 0);
                modeBtn.Click += (_, _) => ToggleMode(row);
                row.ModeBtn = modeBtn;
                newSp.Children.Add(modeBtn);
            }

            row.BlockInfoText = new TextBlock
            {
                FontSize = 10.5,
                Foreground = DialogKit.Gold,
                Margin = new Thickness(2, 4, 0, 0)
            };
            newSp.Children.Add(row.BlockInfoText);
            AddCell(g, 2, newSp);

            // 3: chegirma %
            row.PercentText = new TextBlock
            {
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = DialogKit.TextMuted,
                VerticalAlignment = VerticalAlignment.Center
            };
            AddCell(g, 3, row.PercentText);

            // 4: jami (chegirmadan keyin)
            row.LineTotalText = new TextBlock
            {
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = DialogKit.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            };
            AddCell(g, 4, row.LineTotalText);

            card.Child = g;
            _rows.Add(row);
            UpdateRow(row);
            return card;
        }

        // ── Footer (jamilar) ──
        private UIElement BuildFooter()
        {
            var border = new Border
            {
                Background = DialogKit.InfoBg,
                BorderBrush = DialogKit.Border2,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16, 12, 16, 12),
                Margin = new Thickness(0, 14, 0, 0)
            };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition());

            _txtOrigTotal = FooterValue(DialogKit.TextSecond);
            _txtDiscount = FooterValue(DialogKit.Gold);
            _txtNewTotal = FooterValue(DialogKit.GreenHover);
            _txtNewTotal.FontSize = 20;

            AddFooterCol(g, 0, "ASL JAMI", _txtOrigTotal);
            AddFooterCol(g, 1, "CHEGIRMA", _txtDiscount);
            AddFooterCol(g, 2, "YANGI JAMI (to'lov)", _txtNewTotal);

            border.Child = g;
            return border;
        }

        private static TextBlock FooterValue(Brush color) => new TextBlock
        {
            Text = "0 so'm",
            FontSize = 17,
            FontWeight = FontWeights.Bold,
            Foreground = color
        };

        private static void AddFooterCol(Grid g, int col, string label, TextBlock val)
        {
            var sp = new StackPanel { Margin = new Thickness(2, 0, 8, 0) };
            sp.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = DialogKit.TextMuted,
                Margin = new Thickness(0, 0, 0, 4)
            });
            sp.Children.Add(val);
            Grid.SetColumn(sp, col);
            g.Children.Add(sp);
        }

        // ── Dona / blok rejimini almashtirish ──
        private void ToggleMode(Row row)
        {
            if (!row.Item.IsBlockProduct || row.ModeBtn == null) return;
            int qib = row.Qib;
            row.BlockMode = !row.BlockMode;

            row.Updating = true;
            double shown = row.BlockMode ? Math.Round(row.NewUnitPrice * qib) : Math.Round(row.NewUnitPrice);
            row.NewPriceBox.Text = SpaceFormat(shown);
            row.Updating = false;

            if (row.BlockMode)
            {
                row.ModeBtn.Content = "📦 Blok narx";
                row.ModeBtn.Background = DialogKit.Gold;
                row.ModeBtn.Foreground = DialogKit.Dark0F;
            }
            else
            {
                row.ModeBtn.Content = "🔢 Dona narx";
                row.ModeBtn.Background = DialogKit.InputBg;
                row.ModeBtn.Foreground = DialogKit.TextSecond;
            }

            UpdateRow(row);
            Recalc();
        }

        // ── Hisob-kitob ──
        private void OnPriceChanged(Row row)
        {
            if (row.Updating) return;
            row.Updating = true;
            FormatBoxWithSpaces(row.NewPriceBox);

            double orig = row.Item.EffectiveOriginalPrice;     // dona asl narx
            int qib = row.Qib;
            double boxVal = ParseBox(row.NewPriceBox);
            double piece = (row.BlockMode && qib > 1) ? boxVal / qib : boxVal;

            // Chegirma narxi asl narxdan oshmasligi kerak.
            if (piece > orig)
            {
                piece = orig;
                double back = (row.BlockMode && qib > 1) ? Math.Round(piece * qib) : Math.Round(piece);
                row.NewPriceBox.Text = SpaceFormat(back);
            }

            row.NewUnitPrice = piece;
            row.Updating = false;
            UpdateRow(row);
            Recalc();
        }

        private void UpdateRow(Row row)
        {
            double orig = row.Item.EffectiveOriginalPrice;
            double price = row.NewUnitPrice;
            double pct = orig > 0.5 ? (orig - price) / orig * 100.0 : 0;
            bool disc = (orig - price) > 0.5;

            row.PercentText.Text = disc ? $"−{pct:0.#}%" : "—";
            row.PercentText.Foreground = disc ? DialogKit.Gold : DialogKit.TextMuted;

            double lineTotal = price * row.Item.Quantity;
            row.LineTotalText.Text = $"{lineTotal:N0}";

            // Blokli mahsulotda — joriy rejimga qarab "boshqa" birlik narxini ko'rsatamiz.
            if (row.Item.IsBlockProduct)
            {
                int qib = row.Qib;
                row.BlockInfoText.Text = row.BlockMode
                    ? $"1 dona: {price:N0}"
                    : $"1 blok: {Math.Round(price * qib):N0}";
            }
            else
            {
                row.BlockInfoText.Text = "";
            }
        }

        private void Recalc()
        {
            double origTotal = _rows.Sum(r => r.Item.EffectiveOriginalPrice * r.Item.Quantity);
            double newTotal = _rows.Sum(r => r.NewUnitPrice * r.Item.Quantity);
            double discount = Math.Max(0, origTotal - newTotal);
            double pct = origTotal > 0.5 ? discount / origTotal * 100.0 : 0;

            _txtOrigTotal.Text = $"{origTotal:N0} so'm";
            _txtDiscount.Text = discount > 0.5 ? $"{discount:N0} so'm ({pct:0.#}%)" : "0 so'm";
            _txtNewTotal.Text = $"{newTotal:N0} so'm";
        }

        private void ResetAll()
        {
            foreach (var r in _rows)
            {
                r.Updating = true;
                r.BlockMode = false;
                r.NewUnitPrice = r.Item.EffectiveOriginalPrice;
                r.NewPriceBox.Text = SpaceFormat(Math.Round(r.NewUnitPrice));
                if (r.ModeBtn != null)
                {
                    r.ModeBtn.Content = "🔢 Dona narx";
                    r.ModeBtn.Background = DialogKit.InputBg;
                    r.ModeBtn.Foreground = DialogKit.TextSecond;
                }
                r.Updating = false;
                UpdateRow(r);
            }
            Recalc();
        }

        private void Save()
        {
            Result.Clear();
            foreach (var r in _rows)
            {
                Result.Add(new DiscountResultItem
                {
                    ItemId = r.Item.Id,
                    NewPrice = Math.Round(r.NewUnitPrice)
                });
            }
            DialogResult = true;
            Close();
        }

        // ── Grid yordamchilari ──
        private static Grid NewRowGrid()
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(125) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(165) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(95) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
            return g;
        }

        private static void AddCell(Grid g, int col, UIElement el)
        {
            if (el is FrameworkElement fe) fe.Margin = new Thickness(4, 0, 4, 0);
            Grid.SetColumn(el, col);
            g.Children.Add(el);
        }

        // ── Raqam formatlash (1 200 000) ──
        private static double ParseBox(TextBox b)
        {
            var raw = (b.Text ?? "").Replace(" ", "").Replace(",", "");
            return double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out double v) ? v : 0;
        }

        private static string SpaceFormat(double val) =>
            val.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", " ");

        private static void FormatBoxWithSpaces(TextBox box)
        {
            string raw = box.Text ?? "";
            string digits = new string(raw.Where(char.IsDigit).ToArray());
            if (digits.Length == 0) return;
            if (!double.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out double val)) return;
            string formatted = SpaceFormat(val);
            if (formatted == raw) return;

            int caret = box.CaretIndex;
            int digitsBeforeCaret = raw.Take(Math.Min(caret, raw.Length)).Count(char.IsDigit);
            box.Text = formatted;
            int newCaret = 0, seen = 0;
            while (newCaret < formatted.Length && seen < digitsBeforeCaret)
            {
                if (char.IsDigit(formatted[newCaret])) seen++;
                newCaret++;
            }
            box.CaretIndex = newCaret;
        }
    }

    // Chegirma natijasi — serverga yuboriladigan bitta qator.
    public class DiscountResultItem
    {
        public int ItemId { get; set; }
        public double NewPrice { get; set; }
    }
}