using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace StoreSystem.Desktop
{
    // ═══════════════════════════════════════════════════════════
    //  OLUV (KIRIM) MODULI DIALOGLARI
    //  DialogKit (Dialogs.cs) uslubidan foydalanadi.
    // ═══════════════════════════════════════════════════════════

    // Firma qo'shish / tahrirlash.
    //  • Nom + telefon (ixtiyoriy) + izoh (ixtiyoriy).
    //  • SWITCH: "Boshlang'ich qarz" — ilovagacha (eski) firma qarzini kiritish.
    //    Yoqilsa: jami qarz summasi + eslatish sanasi (ixtiyoriy) maydonlari ochiladi.
    public class SupplierDialog : Window
    {
        private readonly TextBox _name, _phone, _note;
        private readonly SupplierDto? _existing;

        // Boshlang'ich qarz bloki (switch bilan ochiladi)
        private readonly IosSwitch _debtSwitch;
        private readonly Border _debtPanel;
        private readonly TextBox _debtAmount;
        private readonly DatePicker _debtDue;
        private bool _debtOn;
        private bool _formatting;

        // Yangi yaratilgan firma (inline "＋" tugma uchun) — saqlangach to'ldiriladi.
        public SupplierDto? Created { get; private set; }

        public SupplierDialog(SupplierDto? s = null)
        {
            _existing = s;
            bool isNew = s == null;

            var body = DialogKit.BuildShell(this,
                isNew ? "🏭" : "✏️",
                isNew ? "Yangi firma qo'shish" : "Firmani tahrirlash", 460);

            body.Children.Add(DialogKit.Label("FIRMA NOMI"));
            var f1 = DialogKit.TextField(s?.Name ?? "");
            _name = f1.box;
            _name.Focus();
            body.Children.Add(f1.border);

            body.Children.Add(DialogKit.Label("TELEFON RAQAMI (ixtiyoriy)"));
            var f2 = DialogKit.TextField(s?.Phone ?? "");
            _phone = f2.box;
            body.Children.Add(f2.border);

            body.Children.Add(DialogKit.Label("IZOH (ixtiyoriy)"));
            var f3 = DialogKit.TextField(s?.Note ?? "");
            _note = f3.box;
            body.Children.Add(f3.border);

            // ── SWITCH: boshlang'ich (ilovagacha bo'lgan) qarz ──────────
            body.Children.Add(DialogKit.Divider());

            var switchRow = new Grid { Margin = new Thickness(0, 0, 0, 2) };
            switchRow.ColumnDefinitions.Add(new ColumnDefinition());
            switchRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var switchLabel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            switchLabel.Children.Add(new TextBlock
            {
                Text = "💳  Boshlang'ich qarz",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = DialogKit.TextPrimary
            });
            switchLabel.Children.Add(new TextBlock
            {
                Text = "Ilovagacha shu firmadan qolgan eski qarz bo'lsa — yoqing.",
                FontSize = 11,
                Foreground = DialogKit.TextMuted,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 8, 0)
            });
            Grid.SetColumn(switchLabel, 0);
            switchRow.Children.Add(switchLabel);

            _debtSwitch = new IosSwitch(false);
            _debtSwitch.Toggled += (_, _) => { _debtOn = _debtSwitch.IsOn; UpdateDebtPanel(); };
            Grid.SetColumn(_debtSwitch, 1);
            switchRow.Children.Add(_debtSwitch);
            body.Children.Add(switchRow);

            // Ochiladigan panel (qarz summasi + eslatish sanasi)
            var debtSp = new StackPanel();

            debtSp.Children.Add(DialogKit.LabelCompact(isNew
                ? "FIRMADAN JAMI QARZINGIZ (so'm)"
                : "JORIY QARZ (to'lov/kirim orqali o'zgaradi)"));
            var fa = DialogKit.TextField(isNew ? "" : ((long)Math.Round(s!.DebtBalance)).ToString("#,0",
                System.Globalization.CultureInfo.InvariantCulture).Replace(",", " "), 44);
            _debtAmount = fa.box;
            if (!isNew) _debtAmount.IsReadOnly = true;   // tahrirlashda qarz bevosita o'zgartirilmaydi
            else _debtAmount.TextChanged += DebtAmount_Changed;
            debtSp.Children.Add(fa.border);

            debtSp.Children.Add(DialogKit.LabelCompact("QARZNI ESLATISH SANASI (ixtiyoriy)"));
            _debtDue = new DatePicker { Height = 44, FontSize = 14, SelectedDate = s?.DebtDueDate };
            debtSp.Children.Add(_debtDue);

            debtSp.Children.Add(new TextBlock
            {
                Text = isNew
                    ? "💡 Bu summa firma qarzi sifatida yoziladi. Sana tanlasangiz — o'sha kuni eslatma chiqadi."
                    : "💡 Sana tanlasangiz — o'sha kuni to'lov eslatmasi chiqadi.",
                FontSize = 11,
                Foreground = DialogKit.TextMuted,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(2, 8, 0, 2)
            });

            _debtPanel = new Border { Child = debtSp, Margin = new Thickness(0, 6, 0, 0) };
            body.Children.Add(_debtPanel);

            // Boshlang'ich holat: mavjud firmada qarz yoki sana bo'lsa — yoqilgan
            _debtOn = !isNew && (s!.HasDebt || s.DebtDueDate.HasValue);
            _debtSwitch.SetOn(_debtOn, raise: false, animate: false);
            UpdateDebtPanel();

            var row = DialogKit.ButtonRow();
            row.Children.Add(DialogKit.CancelButton(this));
            var save = DialogKit.GoldButton(isNew ? "➕  Saqlash" : "💾  Yangilash", 150, 44);
            save.Click += Save_Click;
            row.Children.Add(save);
            body.Children.Add(row);
        }

        private void UpdateDebtPanel()
        {
            _debtPanel.Visibility = _debtOn ? Visibility.Visible : Visibility.Collapsed;
        }

        private void DebtAmount_Changed(object sender, TextChangedEventArgs e)
        {
            if (_formatting) return;
            _formatting = true;
            string digits = new string((_debtAmount.Text ?? "").Where(char.IsDigit).ToArray());
            if (digits.Length > 0 && double.TryParse(digits, NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out double val))
            {
                string formatted = val.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", " ");
                if (formatted != _debtAmount.Text)
                {
                    _debtAmount.Text = formatted;
                    _debtAmount.CaretIndex = formatted.Length;
                }
            }
            else if (digits.Length == 0 && (_debtAmount.Text?.Length ?? 0) != 0)
            {
                _debtAmount.Text = "";
            }
            _formatting = false;
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_name.Text))
            { MessageBox.Show("Firma nomini kiriting!", "Diqqat", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            // Boshlang'ich qarz (faqat yangi firmada va switch yoqilgan bo'lsa)
            double openingDebt = (_debtOn && _existing == null)
                ? FirmPaymentPanel.ParseNum(_debtAmount.Text)
                : 0;
            if (openingDebt < 0) openingDebt = 0;
            DateTime? due = _debtOn ? _debtDue.SelectedDate : null;

            if (_existing == null)
            {
                var data = new
                {
                    Name = _name.Text.Trim(),
                    Phone = _phone.Text.Trim(),
                    Note = _note.Text.Trim(),
                    DebtBalance = openingDebt,
                    DebtDueDate = openingDebt > 0.5 ? due : null
                };
                var created = await ApiClient.PostAsync<SupplierDto>("api/Suppliers", data);
                if (created != null)
                {
                    Created = created;
                    DialogResult = true; Close();
                }
                else MessageBox.Show("Xatolik!", "Xato", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            else
            {
                var data = new
                {
                    Name = _name.Text.Trim(),
                    Phone = _phone.Text.Trim(),
                    Note = _note.Text.Trim(),
                    // Qarzning o'zi to'lov/kirim orqali boshqariladi — bu yerda faqat
                    // eslatish sanasini yangilaymiz (qarz bo'lsa).
                    DebtDueDate = (_debtOn && _existing.HasDebt) ? due : (DateTime?)null
                };
                bool ok = await ApiClient.PutAsync<object>($"api/Suppliers/{_existing.Id}", data) != null;
                if (ok) { DialogResult = true; Close(); }
                else MessageBox.Show("Xatolik!", "Xato", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }



    // Firmaga qarz to'lash + to'lovlar tarixi (ClientDebtDialog naqshi)
    public class SupplierDebtDialog : Window
    {
        public bool PaymentMade { get; private set; }

        private readonly SupplierDto _supplier;
        private readonly TextBox _amount;
        private readonly TextBlock _debtNow;
        private readonly TextBlock _remainPreview;
        private readonly StackPanel _historyPanel;
        private readonly Button _payBtn;
        private bool _formatting;
        private double _currentDebt;

        public SupplierDebtDialog(SupplierDto supplier)
        {
            _supplier = supplier;
            _currentDebt = supplier.DebtBalance;

            var body = DialogKit.BuildShell(this, "💵", $"Firmaga to'lash — {supplier.Name}", 460);

            var debtCard = new Border
            {
                Background = DialogKit.InfoBg,
                BorderBrush = DialogKit.Border2,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18, 14, 18, 14),
                Margin = new Thickness(0, 4, 0, 6)
            };
            var debtSp = new StackPanel();
            debtSp.Children.Add(new TextBlock
            {
                Text = "BIZNING QARZIMIZ",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = DialogKit.TextMuted
            });
            _debtNow = new TextBlock
            {
                Text = $"{_currentDebt:N0} so'm",
                FontSize = 30,
                FontWeight = FontWeights.Black,
                Foreground = DialogKit.Red
            };
            debtSp.Children.Add(_debtNow);
            debtCard.Child = debtSp;
            body.Children.Add(debtCard);

            body.Children.Add(DialogKit.Label("TO'LANAYOTGAN SUMMA"));
            var f = DialogKit.TextField("");
            _amount = f.box;
            _amount.TextChanged += Amount_Changed;
            body.Children.Add(f.border);

            var quickRow = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            var payAllBtn = DialogKit.MakeButton("Hammasini to'lash", DialogKit.InputBg, DialogKit.InputBorder,
                DialogKit.TextPrimary, 150, 36, 12);
            payAllBtn.HorizontalAlignment = HorizontalAlignment.Left;
            payAllBtn.Click += (_, _) => _amount.Text = ((long)Math.Round(_currentDebt)).ToString();
            quickRow.Children.Add(payAllBtn);

            _remainPreview = new TextBlock
            {
                Text = $"Qoladi: {_currentDebt:N0} so'm",
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = DialogKit.TextSecond,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            quickRow.Children.Add(_remainPreview);
            body.Children.Add(quickRow);

            body.Children.Add(DialogKit.Label("TO'LOVLAR TARIXI"));
            _historyPanel = new StackPanel();
            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                MaxHeight = 200,
                Content = _historyPanel
            };
            _historyPanel.Children.Add(new TextBlock
            {
                Text = "Yuklanmoqda...",
                FontSize = 12,
                Foreground = DialogKit.TextMuted,
                Margin = new Thickness(2, 4, 0, 0)
            });
            body.Children.Add(scroll);

            var row = DialogKit.ButtonRow();
            row.Children.Add(DialogKit.CancelButton(this));
            _payBtn = DialogKit.GoldButton("💵  To'lash", 150, 44);
            _payBtn.Click += Pay_Click;
            row.Children.Add(_payBtn);
            body.Children.Add(row);

            Loaded += async (_, _) => await LoadHistoryAsync();
        }

        private double ParseAmount()
        {
            var raw = (_amount.Text ?? "").Replace(" ", "").Replace(",", "");
            return double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out double v) ? v : 0;
        }

        private void Amount_Changed(object sender, TextChangedEventArgs e)
        {
            if (!_formatting)
            {
                _formatting = true;
                string digits = new string((_amount.Text ?? "").Where(char.IsDigit).ToArray());
                if (digits.Length > 0 && double.TryParse(digits, NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out double val))
                {
                    string formatted = val.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", " ");
                    if (formatted != _amount.Text)
                    {
                        _amount.Text = formatted;
                        _amount.CaretIndex = formatted.Length;
                    }
                }
                else if (digits.Length == 0 && _amount.Text?.Length != 0)
                {
                    _amount.Text = "";
                }
                _formatting = false;
            }

            double amt = Math.Min(ParseAmount(), _currentDebt);
            double remain = _currentDebt - amt;
            _remainPreview.Text = $"Qoladi: {remain:N0} so'm";
            _remainPreview.Foreground = remain > 0.01 ? DialogKit.Red : DialogKit.GreenHover;
        }

        private async Task LoadHistoryAsync()
        {
            var list = await ApiClient.GetAsync<List<SupplierPaymentDto>>(
                $"api/Suppliers/{_supplier.Id}/payments") ?? new();

            _historyPanel.Children.Clear();
            if (list.Count == 0)
            {
                _historyPanel.Children.Add(new TextBlock
                {
                    Text = "Hozircha to'lovlar yo'q.",
                    FontSize = 12,
                    Foreground = DialogKit.TextMuted,
                    Margin = new Thickness(2, 4, 0, 0)
                });
                return;
            }

            foreach (var p in list)
            {
                var rowBd = new Border
                {
                    Background = DialogKit.Dark0F,
                    BorderBrush = DialogKit.Border2,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(12, 8, 12, 8),
                    Margin = new Thickness(0, 0, 0, 6)
                };
                var g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition());
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var left = new StackPanel();
                left.Children.Add(new TextBlock
                {
                    Text = $"- {p.AmountDisplay}",
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    Foreground = DialogKit.GreenHover
                });
                left.Children.Add(new TextBlock
                {
                    Text = p.DateDisplay,
                    FontSize = 11,
                    Foreground = DialogKit.TextMuted
                });
                if (p.HasNote)
                {
                    left.Children.Add(new TextBlock
                    {
                        Text = "📝 " + p.NoteDisplay,
                        FontSize = 11,
                        Foreground = DialogKit.TextSecond,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 2, 8, 0)
                    });
                }
                Grid.SetColumn(left, 0);
                g.Children.Add(left);

                var right = new TextBlock
                {
                    Text = $"Qoldiq: {p.RemainingDisplay}",
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = p.RemainingAfter > 0.01 ? DialogKit.Red : DialogKit.TextMuted,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(right, 1);
                g.Children.Add(right);

                rowBd.Child = g;
                _historyPanel.Children.Add(rowBd);
            }
        }

        private async void Pay_Click(object sender, RoutedEventArgs e)
        {
            double amount = ParseAmount();
            if (amount <= 0)
            {
                MessageBox.Show("To'lov summasini kiriting!", "Diqqat",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (_currentDebt <= 0.01)
            {
                MessageBox.Show("Bu firmaga qarzimiz yo'q.", "Diqqat",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            _payBtn.IsEnabled = false;
            var (ok, _, bodyText) = await ApiClient.PostDetailedAsync(
                $"api/Suppliers/{_supplier.Id}/payments", new { Amount = amount });

            if (ok)
            {
                double applied = Math.Min(amount, _currentDebt);
                _currentDebt = Math.Round(_currentDebt - applied, 2);
                _supplier.DebtBalance = _currentDebt;
                _debtNow.Text = $"{_currentDebt:N0} so'm";
                _amount.Text = "";
                await LoadHistoryAsync();

                MessageBox.Show(
                    $"To'lov qabul qilindi: {applied:N0} so'm\nQolgan qarz: {_currentDebt:N0} so'm",
                    "✅ Bajarildi", MessageBoxButton.OK, MessageBoxImage.Information);

                PaymentMade = true;
            }
            else
            {
                string msg = string.IsNullOrWhiteSpace(bodyText) ? "To'lovda xatolik." : bodyText;
                MessageBox.Show(msg, "Xato", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            _payBtn.IsEnabled = true;
        }
    }


    // Firma tarixi: kirimlar (xaridlar) va to'lovlar — faqat ko'rish
    public class SupplierHistoryDialog : Window
    {
        public SupplierHistoryDialog(SupplierDto s, List<PurchaseDto> purchases, List<SupplierPaymentDto> payments)
        {
            var body = DialogKit.BuildShell(this, "📜", $"Tarix — {s.Name}", 560);

            // Joriy qarz
            body.Children.Add(DialogKit.InfoCard("💰", "BIZNING QARZIMIZ",
                $"{s.DebtBalance:N0} so'm", s.DebtBalance > 0.5 ? DialogKit.Red : DialogKit.GreenHover));

            // ── KIRIMLAR ──
            body.Children.Add(DialogKit.Label("KIRIMLAR (xaridlar) — tafsilot uchun ustiga bosing"));
            var purPanel = new StackPanel();
            if (purchases.Count == 0)
                purPanel.Children.Add(MutedLine("Kirimlar yo'q."));
            else
                foreach (var p in purchases)
                {
                    var rowB = HistoryRow(
                        $"#{p.Id} • {p.CreatedDisplay}",
                        $"Jami: {p.TotalDisplay}  •  To'langan: {p.PaidDisplay}",
                        p.HasDebt ? $"Qarz: {p.DebtDisplay}" : "✅ To'langan",
                        p.HasDebt ? DialogKit.Red : DialogKit.GreenHover);
                    rowB.Cursor = System.Windows.Input.Cursors.Hand;
                    var captured = p;
                    rowB.MouseLeftButtonDown += (_, _) =>
                        new PurchaseDetailsDialog(captured) { Owner = this }.ShowDialog();
                    purPanel.Children.Add(rowB);
                }
            body.Children.Add(new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                MaxHeight = 200,
                Content = purPanel
            });

            // ── TO'LOVLAR ──
            body.Children.Add(DialogKit.Label("FIRMAGA TO'LOVLAR"));
            var payPanel = new StackPanel();
            if (payments.Count == 0)
                payPanel.Children.Add(MutedLine("To'lovlar yo'q."));
            else
                foreach (var p in payments)
                    payPanel.Children.Add(HistoryRow(
                        p.DateDisplay,
                        $"- {p.AmountDisplay}",
                        $"Qoldiq: {p.RemainingDisplay}",
                        p.RemainingAfter > 0.5 ? DialogKit.Red : DialogKit.TextMuted));
            body.Children.Add(new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                MaxHeight = 160,
                Content = payPanel
            });

            var row = DialogKit.ButtonRow();
            var ok = DialogKit.GoldButton("Yopish", 130, 44);
            ok.Click += (_, _) => { DialogResult = true; Close(); };
            row.Children.Add(ok);
            body.Children.Add(row);
        }

        private static TextBlock MutedLine(string text) => new()
        {
            Text = text,
            FontSize = 12,
            Foreground = DialogKit.TextMuted,
            Margin = new Thickness(2, 4, 0, 0)
        };

        private static Border HistoryRow(string title, string mid, string right, Brush rightColor)
        {
            var bd = new Border
            {
                Background = DialogKit.Dark0F,
                BorderBrush = DialogKit.Border2,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(0, 0, 0, 6)
            };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel();
            left.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = DialogKit.TextPrimary
            });
            left.Children.Add(new TextBlock
            {
                Text = mid,
                FontSize = 11,
                Foreground = DialogKit.TextSecond,
                Margin = new Thickness(0, 2, 8, 0)
            });
            Grid.SetColumn(left, 0);
            g.Children.Add(left);

            var r = new TextBlock
            {
                Text = right,
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = rightColor,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(r, 1);
            g.Children.Add(r);

            bd.Child = g;
            return bd;
        }
    }

    // Kirim tafsilotlari — qaysi mahsulotlar, qancha, qanchadan (faqat ko'rish)
    public class PurchaseDetailsDialog : Window
    {
        public PurchaseDetailsDialog(PurchaseDto p)
        {
            var body = DialogKit.BuildShell(this, "📋", $"Kirim #{p.Id} — {p.SupplierName}", 540);

            // Umumiy ma'lumot
            var info = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
            info.Children.Add(WrapCard(DialogKit.InfoCard("📅", "SANA", p.CreatedDisplay, DialogKit.TextPrimary)));
            info.Children.Add(WrapCard(DialogKit.InfoCard("💰", "JAMI", p.TotalDisplay, DialogKit.GoldHover)));
            info.Children.Add(WrapCard(DialogKit.InfoCard("✅", "TO'LANGAN", p.PaidDisplay, DialogKit.GreenHover)));
            info.Children.Add(WrapCard(DialogKit.InfoCard("🔴", "QARZ", p.DebtDisplay,
                p.HasDebt ? DialogKit.Red : DialogKit.TextMuted)));
            if (p.DueDate.HasValue)
                info.Children.Add(WrapCard(DialogKit.InfoCard("⏰", "TO'LASH MUDDATI", p.DueDisplay, DialogKit.GoldHover)));
            body.Children.Add(info);

            if (!string.IsNullOrWhiteSpace(p.Note))
                body.Children.Add(new TextBlock
                {
                    Text = "📝 " + p.NoteDisplay,
                    FontSize = 12,
                    Foreground = DialogKit.TextSecond,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(2, 6, 0, 0)
                });

            body.Children.Add(DialogKit.Label("MAHSULOTLAR"));
            var list = new StackPanel();
            foreach (var it in p.Items)
            {
                var bd = new Border
                {
                    Background = DialogKit.Dark0F,
                    BorderBrush = DialogKit.Border2,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(12, 8, 12, 8),
                    Margin = new Thickness(0, 0, 0, 6)
                };
                var g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition());
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var left = new StackPanel();
                left.Children.Add(new TextBlock
                {
                    Text = it.ProductName,
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = DialogKit.TextPrimary
                });
                left.Children.Add(new TextBlock
                {
                    Text = $"{it.QtyDisplay}  ×  {it.UnitCostDisplay}",
                    FontSize = 11,
                    Foreground = DialogKit.TextMuted,
                    Margin = new Thickness(0, 2, 8, 0)
                });
                Grid.SetColumn(left, 0);
                g.Children.Add(left);
                var r = new TextBlock
                {
                    Text = it.LineTotalDisplay,
                    FontSize = 13,
                    FontWeight = FontWeights.Bold,
                    Foreground = DialogKit.GoldHover,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(r, 1);
                g.Children.Add(r);
                bd.Child = g;
                list.Children.Add(bd);
            }
            body.Children.Add(new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                MaxHeight = 260,
                Content = list
            });

            var row = DialogKit.ButtonRow();
            var ok = DialogKit.GoldButton("Yopish", 130, 44);
            ok.Click += (_, _) => { DialogResult = true; Close(); };
            row.Children.Add(ok);
            body.Children.Add(row);
        }

        private static Border WrapCard(Border card)
        {
            card.Margin = new Thickness(0, 0, 8, 8);
            card.MinWidth = 150;
            return card;
        }
    }


    // ═══════════════════════════════════════════════════════════
    //  QARZ MUDDATI ESLATMA OYNASI
    //  To'lash muddati kelgan (yoki o'tib ketgan) firma qarzlari ro'yxati.
    //  Har bir kirim uchun: qachon olingan, qaysi mahsulotlar, jami/qarz.
    //    • "Tushunarli" — eslatmani yopadi (banner qaytib chiqmaydi).
    //    • "To'landi"   — firmaga to'lov oynasi ochiladi; to'langach qarz
    //      kamayadi va eslatma ham yopiladi.
    // ═══════════════════════════════════════════════════════════
    public class DueRemindersDialog : Window
    {
        public bool Changed { get; private set; }

        private readonly List<PurchaseDto> _items;
        private readonly List<SupplierDto> _supplierItems;
        private readonly List<ClientDto> _clientItems;
        private readonly StackPanel _listPanel;
        private readonly TextBlock _emptyText;

        // Eski (faqat kirim) chaqiruvlar uchun moslik
        public DueRemindersDialog(List<PurchaseDto> due)
            : this(due, new List<SupplierDto>(), new List<ClientDto>()) { }

        public DueRemindersDialog(List<PurchaseDto> due, List<SupplierDto> supplierDue)
            : this(due, supplierDue, new List<ClientDto>()) { }

        public DueRemindersDialog(List<PurchaseDto> due, List<SupplierDto> supplierDue, List<ClientDto> clientDue)
        {
            _items = due ?? new();
            _supplierItems = supplierDue ?? new();
            _clientItems = clientDue ?? new();
            var body = DialogKit.BuildShell(this, "🔔", "To'lov muddati kelgan qarzlar", 620);

            int totalCount = _items.Count + _supplierItems.Count + _clientItems.Count;
            double totalDebt = _items.Sum(p => p.Debt) + _supplierItems.Sum(s => s.DebtBalance)
                               + _clientItems.Sum(c => c.DebtBalance);
            body.Children.Add(DialogKit.InfoCard("⏰", "BUGUN / MUDDATI O'TGAN QARZLAR",
                $"{totalCount} ta • jami {totalDebt:N0} so'm",
                totalCount > 0 ? DialogKit.Red : DialogKit.GreenHover));

            _emptyText = new TextBlock
            {
                Text = "✅ Hammasi ko'rib chiqildi.",
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = DialogKit.GreenHover,
                Margin = new Thickness(2, 10, 0, 0),
                Visibility = Visibility.Collapsed
            };
            body.Children.Add(_emptyText);

            _listPanel = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
            body.Children.Add(new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                MaxHeight = 420,
                Content = _listPanel
            });

            RenderList();

            var row = DialogKit.ButtonRow();
            var ok = DialogKit.GoldButton("Yopish", 130, 44);
            ok.Click += (_, _) => { DialogResult = true; Close(); };
            row.Children.Add(ok);
            body.Children.Add(row);
        }

        private void RenderList()
        {
            _listPanel.Children.Clear();
            if (_items.Count == 0 && _supplierItems.Count == 0 && _clientItems.Count == 0)
            {
                _emptyText.Visibility = Visibility.Visible;
                return;
            }
            _emptyText.Visibility = Visibility.Collapsed;

            // Kirim (xarid) qarzlari
            foreach (var p in _items.ToList())
                _listPanel.Children.Add(BuildCard(p));

            // Firmaning boshlang'ich (ilovagacha bo'lgan) qarzlari
            foreach (var s in _supplierItems.ToList())
                _listPanel.Children.Add(BuildSupplierCard(s));

            // Mijozning boshlang'ich (ilovagacha bo'lgan) qarzlari
            foreach (var c in _clientItems.ToList())
                _listPanel.Children.Add(BuildClientCard(c));
        }

        // ── Firma boshlang'ich qarz kartochkasi ──
        private Border BuildSupplierCard(SupplierDto s)
        {
            var card = new Border
            {
                Background = DialogKit.Dark0F,
                BorderBrush = DialogKit.Red,
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 10)
            };
            var sp = new StackPanel();

            var head = new Grid();
            head.ColumnDefinitions.Add(new ColumnDefinition());
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.Children.Add(new TextBlock
            {
                Text = "🏭 " + s.Name,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = DialogKit.TextPrimary
            });
            var dueBadge = new TextBlock
            {
                Text = "⏰ Muddat: " + s.DueDisplay,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = DialogKit.GoldHover,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(dueBadge, 1);
            head.Children.Add(dueBadge);
            sp.Children.Add(head);

            sp.Children.Add(new TextBlock
            {
                Text = "💳 Boshlang'ich (ilovagacha bo'lgan) qarz",
                FontSize = 11,
                Foreground = DialogKit.TextMuted,
                Margin = new Thickness(0, 4, 0, 0)
            });
            if (!string.IsNullOrWhiteSpace(s.Phone))
                sp.Children.Add(new TextBlock
                {
                    Text = "📞 " + s.Phone,
                    FontSize = 11,
                    Foreground = DialogKit.TextSecond,
                    Margin = new Thickness(0, 2, 0, 0)
                });

            sp.Children.Add(new TextBlock
            {
                Text = $"Bizning qarzimiz: {s.DebtBalance:N0} so'm",
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = DialogKit.Red,
                Margin = new Thickness(0, 6, 0, 0)
            });

            var btnRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 10, 0, 0)
            };
            var ackBtn = DialogKit.MakeButton("✅ Tushunarli", DialogKit.InputBg, DialogKit.InputBorder,
                DialogKit.TextPrimary, 150, 38, 13);
            ackBtn.Margin = new Thickness(0, 0, 10, 0);
            ackBtn.Click += async (_, _) => await AckSupplierAsync(s, card);
            btnRow.Children.Add(ackBtn);

            var payBtn = DialogKit.MakeButton("💵 To'landi", DialogKit.Green, DialogKit.GreenHover,
                Brushes.White, 150, 38, 13);
            payBtn.Click += async (_, _) => await PaySupplierAsync(s, card);
            btnRow.Children.Add(payBtn);

            sp.Children.Add(btnRow);
            card.Child = sp;
            return card;
        }

        private async Task AckSupplierAsync(SupplierDto s, Border card)
        {
            var ok = await ApiClient.PostVoidAsync($"api/Suppliers/{s.Id}/ack");
            if (!ok)
            {
                MessageBox.Show("Eslatmani yopib bo'lmadi.", "Xato",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            Changed = true;
            RemoveSupplierCard(s, card);
        }

        private async Task PaySupplierAsync(SupplierDto s, Border card)
        {
            var dlg = new SupplierDebtDialog(s) { Owner = this };
            dlg.ShowDialog();

            if (dlg.PaymentMade)
            {
                Changed = true;
                // To'lov qilingach eslatmani ham yopamiz (banner qaytmasin)
                await ApiClient.PostVoidAsync($"api/Suppliers/{s.Id}/ack");
                RemoveSupplierCard(s, card);
            }
        }

        private void RemoveSupplierCard(SupplierDto s, Border card)
        {
            _supplierItems.Remove(s);
            _listPanel.Children.Remove(card);
            if (_items.Count == 0 && _supplierItems.Count == 0 && _clientItems.Count == 0)
                _emptyText.Visibility = Visibility.Visible;
        }

        // ── Mijoz boshlang'ich qarz kartochkasi ──
        private Border BuildClientCard(ClientDto c)
        {
            var card = new Border
            {
                Background = DialogKit.Dark0F,
                BorderBrush = DialogKit.Red,
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 10)
            };
            var sp = new StackPanel();

            var head = new Grid();
            head.ColumnDefinitions.Add(new ColumnDefinition());
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.Children.Add(new TextBlock
            {
                Text = "👤 " + c.Name,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = DialogKit.TextPrimary
            });
            var dueBadge = new TextBlock
            {
                Text = "⏰ Muddat: " + c.DueDisplay,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = DialogKit.GoldHover,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(dueBadge, 1);
            head.Children.Add(dueBadge);
            sp.Children.Add(head);

            sp.Children.Add(new TextBlock
            {
                Text = "💳 Boshlang'ich (ilovagacha bo'lgan) qarz",
                FontSize = 11,
                Foreground = DialogKit.TextMuted,
                Margin = new Thickness(0, 4, 0, 0)
            });
            if (!string.IsNullOrWhiteSpace(c.Phone))
                sp.Children.Add(new TextBlock
                {
                    Text = "📞 " + c.Phone,
                    FontSize = 11,
                    Foreground = DialogKit.TextSecond,
                    Margin = new Thickness(0, 2, 0, 0)
                });

            sp.Children.Add(new TextBlock
            {
                Text = $"Mijoz qarzi: {c.DebtBalance:N0} so'm",
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = DialogKit.Red,
                Margin = new Thickness(0, 6, 0, 0)
            });

            var btnRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 10, 0, 0)
            };
            var ackBtn = DialogKit.MakeButton("✅ Tushunarli", DialogKit.InputBg, DialogKit.InputBorder,
                DialogKit.TextPrimary, 150, 38, 13);
            ackBtn.Margin = new Thickness(0, 0, 10, 0);
            ackBtn.Click += async (_, _) => await AckClientAsync(c, card);
            btnRow.Children.Add(ackBtn);

            var payBtn = DialogKit.MakeButton("💵 To'landi", DialogKit.Green, DialogKit.GreenHover,
                Brushes.White, 150, 38, 13);
            payBtn.Click += async (_, _) => await PayClientAsync(c, card);
            btnRow.Children.Add(payBtn);

            sp.Children.Add(btnRow);
            card.Child = sp;
            return card;
        }

        private async Task AckClientAsync(ClientDto c, Border card)
        {
            var ok = await ApiClient.PostVoidAsync($"api/Clients/{c.Id}/ack");
            if (!ok)
            {
                MessageBox.Show("Eslatmani yopib bo'lmadi.", "Xato",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            Changed = true;
            RemoveClientCard(c, card);
        }

        private async Task PayClientAsync(ClientDto c, Border card)
        {
            var dlg = new ClientDebtDialog(c) { Owner = this };
            dlg.ShowDialog();

            if (dlg.PaymentMade)
            {
                Changed = true;
                // To'lov qilingach eslatmani ham yopamiz (banner qaytmasin)
                await ApiClient.PostVoidAsync($"api/Clients/{c.Id}/ack");
                RemoveClientCard(c, card);
            }
        }

        private void RemoveClientCard(ClientDto c, Border card)
        {
            _clientItems.Remove(c);
            _listPanel.Children.Remove(card);
            if (_items.Count == 0 && _supplierItems.Count == 0 && _clientItems.Count == 0)
                _emptyText.Visibility = Visibility.Visible;
        }

        private Border BuildCard(PurchaseDto p)
        {
            var card = new Border
            {
                Background = DialogKit.Dark0F,
                BorderBrush = DialogKit.Red,
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 10)
            };
            var sp = new StackPanel();

            // Sarlavha: firma + muddat
            var head = new Grid();
            head.ColumnDefinitions.Add(new ColumnDefinition());
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.Children.Add(new TextBlock
            {
                Text = "🏭 " + p.SupplierName,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = DialogKit.TextPrimary
            });
            var dueBadge = new TextBlock
            {
                Text = "⏰ Muddat: " + p.DueDisplay,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = DialogKit.GoldHover,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(dueBadge, 1);
            head.Children.Add(dueBadge);
            sp.Children.Add(head);

            sp.Children.Add(new TextBlock
            {
                Text = $"📅 Olingan: {p.CreatedDisplay}",
                FontSize = 11,
                Foreground = DialogKit.TextMuted,
                Margin = new Thickness(0, 4, 0, 0)
            });

            // Mahsulotlar
            if (p.Items != null && p.Items.Count > 0)
            {
                string prods = string.Join(", ",
                    p.Items.Select(i => $"{i.ProductName} ({i.QtyDisplay})"));
                sp.Children.Add(new TextBlock
                {
                    Text = "📦 " + prods,
                    FontSize = 12,
                    Foreground = DialogKit.TextSecond,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 4, 0, 0)
                });
            }

            // Summalar
            sp.Children.Add(new TextBlock
            {
                Text = $"Jami: {p.TotalDisplay}   •   To'langan: {p.PaidDisplay}   •   Qarz: {p.DebtDisplay}",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = DialogKit.TextPrimary,
                Margin = new Thickness(0, 6, 0, 0)
            });

            // Tugmalar
            var btnRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 10, 0, 0)
            };
            var ackBtn = DialogKit.MakeButton("✅ Tushunarli", DialogKit.InputBg, DialogKit.InputBorder,
                DialogKit.TextPrimary, 150, 38, 13);
            ackBtn.Margin = new Thickness(0, 0, 10, 0);
            ackBtn.Click += async (_, _) => await AckAsync(p, card);
            btnRow.Children.Add(ackBtn);

            var payBtn = DialogKit.MakeButton("💵 To'landi", DialogKit.Green, DialogKit.GreenHover,
                Brushes.White, 150, 38, 13);
            payBtn.Click += async (_, _) => await PayAsync(p, card);
            btnRow.Children.Add(payBtn);

            sp.Children.Add(btnRow);
            card.Child = sp;
            return card;
        }

        private async Task AckAsync(PurchaseDto p, Border card)
        {
            var ok = await ApiClient.PostVoidAsync($"api/Purchases/{p.Id}/ack");
            if (!ok)
            {
                MessageBox.Show("Eslatmani yopib bo'lmadi.", "Xato",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            Changed = true;
            RemoveCard(p, card);
        }

        private async Task PayAsync(PurchaseDto p, Border card)
        {
            if (p.Supplier == null)
            {
                MessageBox.Show("Firma topilmadi.", "Xato",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var dlg = new SupplierDebtDialog(p.Supplier) { Owner = this };
            dlg.ShowDialog();

            if (dlg.PaymentMade)
            {
                Changed = true;
                // To'lov qilingach eslatmani ham yopamiz (banner qaytmasin)
                await ApiClient.PostVoidAsync($"api/Purchases/{p.Id}/ack");
                RemoveCard(p, card);
            }
        }

        private void RemoveCard(PurchaseDto p, Border card)
        {
            _items.Remove(p);
            _listPanel.Children.Remove(card);
            if (_items.Count == 0 && _supplierItems.Count == 0)
                _emptyText.Visibility = Visibility.Visible;
        }
    }


    // Yangi kirim (xarid) yaratish: firma + mahsulot qatorlari + to'lov
    public class PurchaseDialog : Window
    {
        private class PurchaseLine
        {
            public ProductDto Product { get; set; } = null!;
            public int Quantity { get; set; }
            public double UnitCost { get; set; }
            public double LineTotal => Quantity * UnitCost;
        }

        private List<ProductDto> _products = new();
        private readonly List<PurchaseLine> _lines = new();

        private readonly ComboBox _productCombo;
        private readonly TextBox _qtyBox, _costBox, _noteBox;
        private readonly StackPanel _itemsPanel;
        private readonly TextBlock _totalText;
        private readonly FirmPaymentPanel _firmPay;

        public PurchaseDialog()
        {
            var body = DialogKit.BuildShell(this, "📥", "Yangi kirim (oluv)", 640);

            // MAHSULOT QO'SHISH qatori
            body.Children.Add(DialogKit.Label("MAHSULOT QO'SHISH (miqdor = blok; dona mahsulotda = dona)"));
            var addGrid = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            addGrid.ColumnDefinitions.Add(new ColumnDefinition());
            addGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            addGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
            addGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _productCombo = DialogKit.MakeComboBox(44, "Mahsulot tanlang...");
            _productCombo.Margin = new Thickness(0, 0, 8, 0);
            Grid.SetColumn(_productCombo, 0);
            addGrid.Children.Add(_productCombo);

            _qtyBox = MakeMini("Soni");
            Grid.SetColumn(_qtyBox, 1);
            addGrid.Children.Add(_qtyBox);

            _costBox = MakeMini("Narx");
            _costBox.Margin = new Thickness(8, 0, 8, 0);
            Grid.SetColumn(_costBox, 2);
            addGrid.Children.Add(_costBox);

            var addBtn = DialogKit.MakeButton("➕", DialogKit.Blue, DialogKit.BlueHover, Brushes.White, 46, 44, 16);
            addBtn.Click += AddLine_Click;
            Grid.SetColumn(addBtn, 3);
            addGrid.Children.Add(addBtn);
            body.Children.Add(addGrid);

            // QATORLAR
            _itemsPanel = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
            body.Children.Add(new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                MaxHeight = 220,
                Content = _itemsPanel
            });

            // JAMI (mahsulotlar yig'indisi)
            _totalText = new TextBlock
            {
                Text = "Mahsulotlar jami: 0 so'm",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = DialogKit.GoldHover,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 10, 2, 0)
            };
            body.Children.Add(_totalText);

            // FIRMA + TO'LOV (naqt/qarz/muddat) — yagona blok
            body.Children.Add(DialogKit.Divider());
            _firmPay = new FirmPaymentPanel(this);
            body.Children.Add(_firmPay.Root);

            // IZOH
            body.Children.Add(DialogKit.Label("IZOH (ixtiyoriy)"));
            var nf = DialogKit.TextField("");
            _noteBox = nf.box;
            body.Children.Add(nf.border);

            // TUGMALAR
            var row = DialogKit.ButtonRow();
            row.Children.Add(DialogKit.CancelButton(this));
            var save = DialogKit.MakeButton("📥  Kirimni saqlash", DialogKit.Green, DialogKit.GreenHover,
                Brushes.White, 190, 46, 14);
            save.Click += Save_Click;
            row.Children.Add(save);
            body.Children.Add(row);

            Loaded += async (_, _) => await LoadDataAsync();
        }

        private static TextBox MakeMini(string tag)
        {
            return new TextBox
            {
                Height = 44,
                FontSize = 14,
                Background = DialogKit.InputBg,
                Foreground = DialogKit.TextPrimary,
                BorderBrush = DialogKit.InputBorder,
                BorderThickness = new Thickness(1.5),
                VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(10, 0, 6, 0),
                Tag = tag
            };
        }

        private async Task LoadDataAsync()
        {
            _products = await ApiClient.GetAsync<List<ProductDto>>("api/Products") ?? new();
            _productCombo.ItemsSource = _products;
            await _firmPay.LoadSuppliersAsync();

            if (_firmPay.SupplierCount == 0)
                MessageBox.Show("Hali firma yo'q. Pastdagi ＋ tugma orqali yangi firma qo'shing.",
                    "Diqqat", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private static double ParseNum(string? s)
        {
            var raw = (s ?? "").Replace(" ", "").Replace(",", "");
            return double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out double v) ? v : 0;
        }

        private void AddLine_Click(object sender, RoutedEventArgs e)
        {
            var product = _productCombo.SelectedItem as ProductDto;
            if (product == null)
            {
                MessageBox.Show("Mahsulotni ro'yxatdan tanlang!", "Diqqat",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int qty = (int)Math.Round(ParseNum(_qtyBox.Text));
            if (qty <= 0)
            {
                MessageBox.Show("Miqdorni to'g'ri kiriting!", "Diqqat",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            double cost = ParseNum(_costBox.Text);
            if (cost <= 0) cost = product.BuyPriceBlock; // bo'sh bo'lsa mahsulotning xarid narxi

            // Shu mahsulot allaqachon qatorda bo'lsa — birlashtiramiz
            var existing = _lines.FirstOrDefault(l => l.Product.Id == product.Id);
            if (existing != null)
            {
                existing.Quantity += qty;
                existing.UnitCost = cost;
            }
            else
            {
                _lines.Add(new PurchaseLine { Product = product, Quantity = qty, UnitCost = cost });
            }

            _qtyBox.Text = "";
            _costBox.Text = "";
            _productCombo.SelectedIndex = -1;
            RenderLines();
        }

        private void RenderLines()
        {
            _itemsPanel.Children.Clear();
            foreach (var line in _lines.ToList())
            {
                var bd = new Border
                {
                    Background = DialogKit.Dark0F,
                    BorderBrush = DialogKit.Border2,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(12, 8, 10, 8),
                    Margin = new Thickness(0, 0, 0, 6)
                };
                var g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition());
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var left = new StackPanel();
                left.Children.Add(new TextBlock
                {
                    Text = line.Product.Name,
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = DialogKit.TextPrimary
                });
                int ppb = line.Product.QuantityInBlock <= 0 ? 1 : line.Product.QuantityInBlock;
                string qtyInfo = ppb > 1
                    ? $"{line.Quantity} blok ({line.Quantity * ppb} dona) × {line.UnitCost:N0}"
                    : $"{line.Quantity} dona × {line.UnitCost:N0}";
                left.Children.Add(new TextBlock
                {
                    Text = qtyInfo,
                    FontSize = 11,
                    Foreground = DialogKit.TextMuted,
                    Margin = new Thickness(0, 2, 8, 0)
                });
                Grid.SetColumn(left, 0);
                g.Children.Add(left);

                var total = new TextBlock
                {
                    Text = $"{line.LineTotal:N0}",
                    FontSize = 13,
                    FontWeight = FontWeights.Bold,
                    Foreground = DialogKit.GoldHover,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 10, 0)
                };
                Grid.SetColumn(total, 1);
                g.Children.Add(total);

                var del = DialogKit.MakeButton("🗑", DialogKit.RedDim, DialogKit.Red, Brushes.White, 34, 30, 13);
                del.VerticalAlignment = VerticalAlignment.Center;
                var captured = line;
                del.Click += (_, _) => { _lines.Remove(captured); RenderLines(); };
                Grid.SetColumn(del, 2);
                g.Children.Add(del);

                bd.Child = g;
                _itemsPanel.Children.Add(bd);
            }
            UpdateTotals();
        }

        private void UpdateTotals()
        {
            double total = _lines.Sum(l => l.LineTotal);
            _totalText.Text = $"Mahsulotlar jami: {total:N0} so'm";
            _firmPay.SetTotal(total);
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!_firmPay.ValidateSupplier()) return;
            if (_lines.Count == 0)
            {
                MessageBox.Show("Kamida bitta mahsulot qo'shing!", "Diqqat",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var req = new
            {
                SupplierId = _firmPay.SupplierId,
                PaidSum = _firmPay.PaidSum,
                DueDate = _firmPay.DueDate,
                Note = _noteBox.Text.Trim(),
                Items = _lines.Select(l => new
                {
                    ProductId = l.Product.Id,
                    Quantity = l.Quantity,
                    UnitCost = l.UnitCost,
                    UpdateBuyPrice = true
                }).ToList()
            };

            var (ok, _, bodyText) = await ApiClient.PostDetailedAsync("api/Purchases", req);
            if (ok) { DialogResult = true; Close(); }
            else
            {
                string msg = string.IsNullOrWhiteSpace(bodyText) ? "Kirimni saqlashda xatolik." : bodyText;
                MessageBox.Show(msg, "Xato", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
