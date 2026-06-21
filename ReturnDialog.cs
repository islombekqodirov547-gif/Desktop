using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace StoreSystem.Desktop
{
    // ═══════════════════════════════════════════════════════════
    //  VOZVRAT (QAYTARISH) DIALOGI
    //  Kassir "Mening sotuvlarim" dan chekni topib "Vozvrat" tugmasini
    //  bosadi -> shu oyna ochiladi. Chekdagi mahsulotlar ko'rinadi,
    //  kassir qaysi mahsulotni nechta qaytarayotganini tanlaydi.
    //  Tizim avtomatik hisoblaydi: jami qaytariladigan summa, qarzga
    //  bo'lgan chek bo'lsa qarzdan ayiriladigan qism va mijozga naqd/
    //  plastik qaytariladigan qism. Tasdiqlangach serverga yuboriladi:
    //  mahsulot omborga qaytadi, pul qaytadi/qarz kamayadi.
    // ═══════════════════════════════════════════════════════════
    public class ReturnDialog : Window
    {
        private readonly OrderDto _order;
        private readonly UserDto _cashier;

        // Muvaffaqiyatli qaytarish natijasi (chek chiqarish uchun) — null bo'lsa bekor qilingan
        public ReturnDto? CreatedReturn { get; private set; }

        private ReturnableOrderDto? _data;
        private readonly List<LineRow> _rows = new();
        private string _refundType = "Cash";   // naqd/plastik qaytariladigan qism uchun

        private StackPanel _body = null!;
        private StackPanel _linesPanel = null!;
        private TextBlock _sumTotal = null!;
        private TextBlock _sumDebt = null!;
        private TextBlock _sumCash = null!;
        private TextBlock _sumCashLabel = null!;
        private Button _confirmBtn = null!;
        private Button _btnCash = null!;
        private Button _btnCard = null!;
        private Border _debtRow = null!;
        private TextBox _reasonBox = null!;
        private TextBlock _statusText = null!;

        public ReturnDialog(OrderDto order, UserDto cashier)
        {
            _order = order;
            _cashier = cashier;
            _refundType = string.Equals(order.PaymentType, "Card", StringComparison.OrdinalIgnoreCase)
                ? "Card" : "Cash";

            _body = DialogKit.BuildShell(this, "↩️", $"Vozvrat — Chek #{order.Id}", 540);

            BuildUi();
            Loaded += async (_, _) => await LoadAsync();
        }

        private void BuildUi()
        {
            // Yuklanmoqda / holat matni
            _statusText = new TextBlock
            {
                Text = "Yuklanmoqda...",
                FontSize = 13,
                Foreground = DialogKit.TextMuted,
                Margin = new Thickness(2, 2, 0, 6)
            };
            _body.Children.Add(_statusText);

            // Mahsulotlar ro'yxati (qaytarish mumkin bo'lganlar)
            _body.Children.Add(DialogKit.Label("QAYTARILADIGAN MAHSULOTLAR"));
            _linesPanel = new StackPanel();
            _body.Children.Add(_linesPanel);

            // To'lov turi (naqd/plastik qaytariladigan qism uchun)
            _body.Children.Add(DialogKit.Label("PULNI QANDAY QAYTARAMIZ"));
            var typeRow = new StackPanel { Orientation = Orientation.Horizontal };
            _btnCash = DialogKit.PlainButton("💵  Naqd", 44, 13);
            _btnCash.Width = 150;
            _btnCash.Margin = new Thickness(0, 0, 10, 0);
            _btnCash.Click += (_, _) => { _refundType = "Cash"; UpdateRefundTypeUi(); };
            _btnCard = DialogKit.PlainButton("💳  Plastik", 44, 13);
            _btnCard.Width = 150;
            _btnCard.Click += (_, _) => { _refundType = "Card"; UpdateRefundTypeUi(); };
            typeRow.Children.Add(_btnCash);
            typeRow.Children.Add(_btnCard);
            _body.Children.Add(typeRow);

            // Sabab (ixtiyoriy)
            _body.Children.Add(DialogKit.Label("SABAB (ixtiyoriy)"));
            var f = DialogKit.TextField("");
            _reasonBox = f.box;
            _body.Children.Add(f.border);

            // ── Hisob-kitob xulosasi ──
            _body.Children.Add(DialogKit.Divider());

            _sumTotal = AddSummaryRow("Jami qaytariladi:", DialogKit.TextPrimary, bold: true, big: true);

            _debtRow = new Border { Margin = new Thickness(0, 2, 0, 0) };
            var debtGrid = new Grid();
            debtGrid.ColumnDefinitions.Add(new ColumnDefinition());
            debtGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            debtGrid.Children.Add(new TextBlock
            {
                Text = "Qarzdan ayiriladi:",
                FontSize = 14,
                Foreground = DialogKit.TextSecond,
                VerticalAlignment = VerticalAlignment.Center
            });
            _sumDebt = new TextBlock
            {
                Text = "0 so'm",
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = DialogKit.Gold,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            Grid.SetColumn(_sumDebt, 1);
            debtGrid.Children.Add(_sumDebt);
            _debtRow.Child = debtGrid;
            _body.Children.Add(_debtRow);

            var cashGrid = new Grid { Margin = new Thickness(0, 4, 0, 0) };
            cashGrid.ColumnDefinitions.Add(new ColumnDefinition());
            cashGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _sumCashLabel = new TextBlock
            {
                Text = "Mijozga naqd qaytariladi:",
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = DialogKit.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            };
            cashGrid.Children.Add(_sumCashLabel);
            _sumCash = new TextBlock
            {
                Text = "0 so'm",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = DialogKit.GreenHover,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            Grid.SetColumn(_sumCash, 1);
            cashGrid.Children.Add(_sumCash);
            _body.Children.Add(cashGrid);

            // Tugmalar
            var row = DialogKit.ButtonRow();
            row.Children.Add(DialogKit.CancelButton(this));
            _confirmBtn = DialogKit.GoldButton("↩️  Qaytarish va saqlash", 220, 44);
            _confirmBtn.IsEnabled = false;
            _confirmBtn.Click += Confirm_Click;
            row.Children.Add(_confirmBtn);
            _body.Children.Add(row);

            UpdateRefundTypeUi();
        }

        private TextBlock AddSummaryRow(string label, Brush color, bool bold, bool big)
        {
            var g = new Grid { Margin = new Thickness(0, 2, 0, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = big ? 15 : 14,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                Foreground = DialogKit.TextSecond,
                VerticalAlignment = VerticalAlignment.Center
            });
            var val = new TextBlock
            {
                Text = "0 so'm",
                FontSize = big ? 18 : 14,
                FontWeight = bold ? FontWeights.Bold : FontWeights.SemiBold,
                Foreground = color,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            Grid.SetColumn(val, 1);
            g.Children.Add(val);
            _body.Children.Add(g);
            return val;
        }

        private async Task LoadAsync()
        {
            var (ok, _, value) = await ApiClient.GetDetailedAsync<ReturnableOrderDto>(
                $"api/Returns/order/{_order.Id}");

            if (!ok || value == null)
            {
                _statusText.Text = "❌ Chek ma'lumotini yuklab bo'lmadi. Server eski versiyada bo'lishi mumkin.";
                _statusText.Foreground = DialogKit.Red;
                return;
            }

            _data = value;
            _linesPanel.Children.Clear();
            _rows.Clear();

            var returnable = _data.Lines.Where(l => l.Returnable > 0).ToList();
            if (returnable.Count == 0)
            {
                _statusText.Text = "Bu chekdagi barcha mahsulotlar allaqachon qaytarilgan.";
                _statusText.Foreground = DialogKit.TextMuted;
                return;
            }

            _statusText.Visibility = Visibility.Collapsed;

            foreach (var line in returnable)
            {
                var rowObj = new LineRow { Line = line, Qty = 0 };
                _linesPanel.Children.Add(BuildLineCard(rowObj));
                _rows.Add(rowObj);
            }

            UpdateSummary();
        }

        private Border BuildLineCard(LineRow row)
        {
            var bd = new Border
            {
                Background = DialogKit.Dark0F,
                BorderBrush = DialogKit.Border2,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 10, 14, 10),
                Margin = new Thickness(0, 0, 0, 8)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition());                                 // info
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });       // stepper

            // Chap: mahsulot nomi + ma'lumot
            var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            info.Children.Add(new TextBlock
            {
                Text = row.Line.ProductName,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = DialogKit.TextPrimary,
                TextWrapping = TextWrapping.Wrap
            });
            string already = row.Line.AlreadyReturned > 0 ? $"  •  qaytarilgan: {row.Line.AlreadyReturned}" : "";
            info.Children.Add(new TextBlock
            {
                Text = $"{row.Line.Price:N0} so'm  •  olingan: {row.Line.Purchased}{already}  •  mumkin: {row.Line.Returnable}",
                FontSize = 11.5,
                Foreground = DialogKit.TextMuted,
                Margin = new Thickness(0, 3, 0, 0)
            });
            grid.Children.Add(info);

            // O'ng: miqdor tanlagich  [−] [n] [+]  + "Barchasi"
            var stepper = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            var minus = StepButton("−");
            var qtyText = new TextBlock
            {
                Text = "0",
                Width = 38,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = DialogKit.TextPrimary,
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var plus = StepButton("+");
            var allBtn = DialogKit.MakeButton("Barchasi", DialogKit.InputBg, DialogKit.InputBorder,
                DialogKit.TextSecond, 78, 32, 11);
            allBtn.Margin = new Thickness(10, 0, 0, 0);

            row.QtyText = qtyText;

            minus.Click += (_, _) =>
            {
                if (row.Qty > 0) { row.Qty--; qtyText.Text = row.Qty.ToString(); UpdateSummary(); }
            };
            plus.Click += (_, _) =>
            {
                if (row.Qty < row.Line.Returnable) { row.Qty++; qtyText.Text = row.Qty.ToString(); UpdateSummary(); }
            };
            allBtn.Click += (_, _) =>
            {
                row.Qty = row.Line.Returnable;
                qtyText.Text = row.Qty.ToString();
                UpdateSummary();
            };

            stepper.Children.Add(minus);
            stepper.Children.Add(qtyText);
            stepper.Children.Add(plus);
            stepper.Children.Add(allBtn);
            Grid.SetColumn(stepper, 1);
            grid.Children.Add(stepper);

            bd.Child = grid;
            return bd;
        }

        private Button StepButton(string text)
        {
            var b = DialogKit.MakeButton(text, DialogKit.InputBg, DialogKit.InputBorder,
                DialogKit.TextPrimary, 34, 34, 18, 8);
            return b;
        }

        // Naqd/plastik tanlash tugmalarini joriy holatga moslaydi
        private void UpdateRefundTypeUi()
        {
            bool cash = _refundType == "Cash";
            _btnCash.Background = cash ? DialogKit.Green : DialogKit.InputBg;
            _btnCash.Foreground = cash ? DialogKit.TextPrimary : DialogKit.TextSecond;
            _btnCard.Background = !cash ? DialogKit.Blue : DialogKit.InputBg;
            _btnCard.Foreground = !cash ? DialogKit.TextPrimary : DialogKit.TextSecond;
            _sumCashLabel.Text = cash ? "Mijozga naqd qaytariladi:" : "Mijozga plastik qaytariladi:";
            _sumCash.Foreground = cash ? DialogKit.GreenHover : DialogKit.BlueHover;
        }

        // Tanlangan miqdorlarga qarab hisob-kitobni yangilaydi
        private void UpdateSummary()
        {
            double total = _rows.Sum(r => r.Qty * r.Line.Price);
            total = Math.Round(total);

            double debtReduce = 0;
            if (_data != null && _data.ClientId.HasValue && _data.OrderDebtRemaining > 0.5)
            {
                debtReduce = Math.Min(total, Math.Min(_data.OrderDebtRemaining, _data.ClientDebt));
                debtReduce = Math.Round(Math.Max(0, debtReduce));
            }
            double cashRefund = Math.Round(Math.Max(0, total - debtReduce));

            _sumTotal.Text = $"{total:N0} so'm";
            _sumDebt.Text = $"{debtReduce:N0} so'm";
            _sumCash.Text = $"{cashRefund:N0} so'm";

            // Qarz qatori faqat qarzga bo'lgan chekda ko'rinadi
            _debtRow.Visibility = (_data != null && _data.ClientId.HasValue && _data.OrderDebtRemaining > 0.5)
                ? Visibility.Visible : Visibility.Collapsed;

            _confirmBtn.IsEnabled = total > 0.5;
        }

        private async void Confirm_Click(object sender, RoutedEventArgs e)
        {
            var items = _rows.Where(r => r.Qty > 0)
                .Select(r => new { OrderItemId = r.Line.OrderItemId, Quantity = r.Qty })
                .ToList();

            if (items.Count == 0)
            {
                MessageBox.Show("Kamida bitta mahsulotdan qaytarish miqdorini tanlang.",
                    "Diqqat", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            double total = _rows.Sum(r => r.Qty * r.Line.Price);
            var confirm = MessageBox.Show(
                $"Qaytariladigan jami: {total:N0} so'm\n\n" +
                "Qaytarishni tasdiqlaysizmi? Mahsulot omborga qaytariladi.",
                "Vozvratni tasdiqlash", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            _confirmBtn.IsEnabled = false;
            _confirmBtn.Content = "⏳  Saqlanmoqda...";

            try
            {
                var bodyReq = new
                {
                    OrderId = _order.Id,
                    CashierId = _cashier.Id,
                    RefundType = _refundType,
                    Reason = string.IsNullOrWhiteSpace(_reasonBox.Text) ? null : _reasonBox.Text.Trim(),
                    Items = items
                };

                var (ok, _, respBody) = await ApiClient.PostDetailedAsync("api/Returns", bodyReq);
                if (ok)
                {
                    CreatedReturn = Newtonsoft.Json.JsonConvert.DeserializeObject<ReturnDto>(respBody);
                    DialogResult = true;
                    Close();
                }
                else
                {
                    string msg = string.IsNullOrWhiteSpace(respBody) ? "Qaytarishda xatolik." : respBody;
                    MessageBox.Show(msg, "Xato", MessageBoxButton.OK, MessageBoxImage.Error);
                    _confirmBtn.IsEnabled = true;
                    _confirmBtn.Content = "↩️  Qaytarish va saqlash";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Server xatosi: {ex.Message}", "Xato",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                _confirmBtn.IsEnabled = true;
                _confirmBtn.Content = "↩️  Qaytarish va saqlash";
            }
        }

        // Bitta mahsulot qatori holati (tanlangan miqdor)
        private class LineRow
        {
            public ReturnableLineDto Line { get; set; } = null!;
            public int Qty { get; set; }
            public TextBlock? QtyText { get; set; }
        }
    }
}