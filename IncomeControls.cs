using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace StoreSystem.Desktop
{
    // ═══════════════════════════════════════════════════════════
    //  FIRMA + TO'LOV BLOKI (qayta ishlatiladigan, ixcham)
    //  ───────────────────────────────────────────────────────────
    //  Mahsulot qo'shish (ProductDialog), kirim qo'shish (StockDialog)
    //  va ko'p mahsulotli kirim (PurchaseDialog) oynalarida bir xil
    //  qulay ko'rinishda ishlatiladi:
    //    • Firma dropdown (qorong'i, oq matn, yozib qidirish) + "＋".
    //    • Naqt / Qarz. Naqt -> to'langan = jami (qisman bo'lsa qarz).
    //      Qarz -> to'langan = 0, hammasi qarz; muddat (ixtiyoriy).
    //    • Jami / Qarz — bitta ixcham qatorda jonli ko'rsatkich.
    //  Jami summani host oyna SetTotal(...) orqali yangilab turadi.
    // ═══════════════════════════════════════════════════════════
    public class FirmPaymentPanel
    {
        public StackPanel Root { get; }

        private readonly Window _owner;
        private List<SupplierDto> _suppliers = new();

        private readonly ComboBox _supplierCombo;
        private Button _cashChip = null!;
        private Button _debtChip = null!;
        private readonly TextBox _paidBox;
        private readonly DatePicker _dueDate;
        private readonly TextBlock _summaryText, _paidInfo;

        private bool _isCash = true;
        private double _total;
        private bool _paidManual;
        private bool _settingPaid;     // dasturiy o'rnatishda TextChanged'ni e'tiborsiz qoldirish
        private bool _formatting;      // raqam formatlash reentrancy

        public FirmPaymentPanel(Window owner)
        {
            _owner = owner;
            Root = new StackPanel();

            // ── FIRMA: dropdown + "＋" ──
            Root.Children.Add(DialogKit.LabelCompact("FIRMA (yetkazib beruvchi)"));
            var firmRow = new Grid();
            firmRow.ColumnDefinitions.Add(new ColumnDefinition());
            firmRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _supplierCombo = DialogKit.MakeComboBox(44, "Firma tanlang yoki ＋ bilan qo'shing");
            Grid.SetColumn(_supplierCombo, 0);
            firmRow.Children.Add(_supplierCombo);

            var addFirmBtn = DialogKit.MakeButton("＋", DialogKit.Green, DialogKit.GreenHover,
                Brushes.White, 46, 44, 20);
            addFirmBtn.Margin = new Thickness(8, 0, 0, 0);
            addFirmBtn.ToolTip = "Yangi firma qo'shish";
            addFirmBtn.Click += AddFirm_Click;
            Grid.SetColumn(addFirmBtn, 1);
            firmRow.Children.Add(addFirmBtn);
            Root.Children.Add(firmRow);

            // ── TO'LOV TURI: Naqt / Qarz ──
            Root.Children.Add(DialogKit.LabelCompact("TO'LOV TURI"));
            var chipRow = new StackPanel { Orientation = Orientation.Horizontal };
            _cashChip = MakeChip("💵 Naqt", true);
            _debtChip = MakeChip("🔴 Qarz (nasiya)", false);
            chipRow.Children.Add(_cashChip);
            chipRow.Children.Add(_debtChip);
            Root.Children.Add(chipRow);

            // ── TO'LANGAN SUMMA  +  MUDDAT (yonma-yon, joy tejash) ──
            var payGrid = new Grid();
            payGrid.ColumnDefinitions.Add(new ColumnDefinition());
            payGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            payGrid.ColumnDefinitions.Add(new ColumnDefinition());

            var paidWrap = new StackPanel();
            paidWrap.Children.Add(DialogKit.LabelCompact("HOZIR TO'LANGAN SUMMA"));
            var pf = DialogKit.TextField("0", 44);
            _paidBox = pf.box;
            _paidBox.TextChanged += Paid_Changed;
            paidWrap.Children.Add(pf.border);
            Grid.SetColumn(paidWrap, 0);
            payGrid.Children.Add(paidWrap);

            var dueWrap = new StackPanel();
            dueWrap.Children.Add(DialogKit.LabelCompact("MUDDAT (nasiya — ixtiyoriy)"));
            _dueDate = new DatePicker { Height = 44, FontSize = 14 };
            dueWrap.Children.Add(_dueDate);
            Grid.SetColumn(dueWrap, 2);
            payGrid.Children.Add(dueWrap);
            Root.Children.Add(payGrid);

            // ── JAMI / QARZ — bitta ixcham qator ──
            _summaryText = new TextBlock
            {
                Text = "Jami: 0 so'm   •   Qarz: 0 so'm",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = DialogKit.GoldHover,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 10, 2, 0)
            };
            Root.Children.Add(_summaryText);

            _paidInfo = new TextBlock
            {
                Text = "",
                FontSize = 11,
                Foreground = DialogKit.TextMuted,
                Margin = new Thickness(2, 4, 0, 0),
                TextWrapping = TextWrapping.Wrap
            };
            Root.Children.Add(_paidInfo);

            RefreshChips();
            UpdateInfo();
        }

        // ── Ommaviy xossalar ─────────────────────────────────────
        public SupplierDto? SelectedSupplier => _supplierCombo.SelectedItem as SupplierDto;
        public int? SupplierId => SelectedSupplier?.Id;
        public bool HasSupplier => SelectedSupplier != null;
        public bool IsCash => _isCash;
        public int SupplierCount => _suppliers.Count;
        public DateTime? DueDate => _dueDate.SelectedDate;

        // To'langan summa (0..jami orasida)
        public double PaidSum
        {
            get
            {
                double p = ParseNum(_paidBox.Text);
                if (p < 0) p = 0;
                if (p > _total) p = _total;
                return p;
            }
        }

        public double Debt => Math.Max(0, _total - PaidSum);

        // Firmalarni yuklaydi va (berilgan bo'lsa) bittasini avtomatik tanlaydi.
        public async Task LoadSuppliersAsync(int? preselectId = null)
        {
            _suppliers = await ApiClient.GetAsync<List<SupplierDto>>("api/Suppliers") ?? new();
            _supplierCombo.ItemsSource = _suppliers;
            SelectSupplier(preselectId);
        }

        private void SelectSupplier(int? id)
        {
            if (id.HasValue)
            {
                var match = _suppliers.FirstOrDefault(s => s.Id == id.Value);
                if (match != null) { _supplierCombo.SelectedItem = match; return; }
            }
            if (_suppliers.Count > 0) _supplierCombo.SelectedIndex = 0;
        }

        // Host oyna jami summa o'zgarganda chaqiradi (mahsulot narxi × miqdor).
        public void SetTotal(double total)
        {
            _total = total < 0 ? 0 : total;

            // Naqt rejimida va summa qo'lda o'zgartirilmagan bo'lsa — avtomatik to'ldiramiz
            if (_isCash && !_paidManual)
                SetPaidProgrammatic(_total);

            UpdateInfo();
        }

        private async void AddFirm_Click(object? sender, RoutedEventArgs e)
        {
            var dlg = new SupplierDialog { Owner = _owner };
            if (dlg.ShowDialog() == true && dlg.Created != null)
            {
                int newId = dlg.Created.Id;
                _suppliers = await ApiClient.GetAsync<List<SupplierDto>>("api/Suppliers") ?? _suppliers;
                _supplierCombo.ItemsSource = null;
                _supplierCombo.ItemsSource = _suppliers;
                SelectSupplier(newId);
            }
        }

        private Button MakeChip(string text, bool cash)
        {
            var chip = new Button
            {
                Content = text,
                Height = 40,
                Cursor = System.Windows.Input.Cursors.Hand,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 10, 0),
                Padding = new Thickness(20, 0, 20, 0),
                BorderThickness = new Thickness(1.5),
                Foreground = DialogKit.TextPrimary
            };
            chip.Click += (_, _) => SetCash(cash);
            return chip;
        }

        private void SetCash(bool cash)
        {
            _isCash = cash;
            _paidManual = false;
            RefreshChips();

            // Naqt: to'liq to'langan deb avtomatik; Qarz: to'langan = 0
            SetPaidProgrammatic(_isCash ? _total : 0);
            UpdateInfo();
        }

        private void RefreshChips()
        {
            void Style(Button b, bool active, Brush activeBg)
            {
                b.Background = active ? activeBg : DialogKit.InputBg;
                b.BorderBrush = active ? activeBg : DialogKit.Border2;
                b.Foreground = active ? Brushes.White : DialogKit.TextMuted;
            }
            Style(_cashChip, _isCash, DialogKit.Green);
            Style(_debtChip, !_isCash, DialogKit.Red);
        }

        private void SetPaidProgrammatic(double value)
        {
            _settingPaid = true;
            string formatted = ((long)Math.Round(value)).ToString("#,0", CultureInfo.InvariantCulture)
                .Replace(",", " ");
            _paidBox.Text = formatted;
            _paidBox.CaretIndex = formatted.Length;
            _settingPaid = false;
        }

        private void Paid_Changed(object sender, TextChangedEventArgs e)
        {
            // Raqamlarni " " bilan formatlash
            if (!_formatting)
            {
                _formatting = true;
                string digits = new string((_paidBox.Text ?? "").Where(char.IsDigit).ToArray());
                if (digits.Length > 0 && double.TryParse(digits, NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out double val))
                {
                    string formatted = val.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", " ");
                    if (formatted != _paidBox.Text)
                    {
                        _paidBox.Text = formatted;
                        _paidBox.CaretIndex = formatted.Length;
                    }
                }
                else if (digits.Length == 0 && (_paidBox.Text?.Length ?? 0) != 0)
                {
                    _paidBox.Text = "";
                }
                _formatting = false;
            }

            // Qo'lda o'zgartirilganini aniqlaymiz (dasturiy o'rnatish bundan mustasno)
            if (!_settingPaid) _paidManual = true;

            UpdateInfo();
        }

        private void UpdateInfo()
        {
            double paid = PaidSum;
            double debt = Math.Max(0, _total - paid);

            _summaryText.Text = $"Jami: {_total:N0} so'm   •   Qarz: {debt:N0} so'm";
            _summaryText.Foreground = debt > 0.5 ? DialogKit.Red : DialogKit.GreenHover;

            if (_total <= 0)
                _paidInfo.Text = "Miqdor va narxni kiriting — jami summa avtomatik hisoblanadi.";
            else if (_isCash)
                _paidInfo.Text = debt > 0.5
                    ? $"💡 Qisman to'lov: {paid:N0} berildi, {debt:N0} so'm firma qarzi bo'lib qoladi."
                    : "✅ To'liq naqt to'lov — qarz yo'q.";
            else
                _paidInfo.Text = paid > 0.5
                    ? $"🔴 Nasiya: {paid:N0} berildi, {debt:N0} so'm qarz. Muddat tanlasangiz — o'sha kuni eslatma chiqadi."
                    : $"🔴 Butun summa ({_total:N0} so'm) firma qarziga yoziladi. Muddat tanlasangiz — eslatma chiqadi.";
        }

        // Validatsiya: firma tanlanganmi? (kirim yaratish uchun shart)
        public bool ValidateSupplier()
        {
            if (SelectedSupplier == null)
            {
                MessageBox.Show("Firma (yetkazib beruvchi) tanlang yoki ＋ orqali yangi firma qo'shing!",
                    "Diqqat", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }

        public static double ParseNum(string? s)
        {
            var raw = (s ?? "").Replace(" ", "").Replace(",", "");
            return double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out double v) ? v : 0;
        }
    }
}
