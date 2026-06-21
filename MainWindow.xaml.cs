using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace StoreSystem.Desktop
{
    public partial class MainWindow : Window
    {
        private readonly UserDto _currentUser;
        private List<ProductDto> _allProducts = new();
        private List<ClientDto> _allClients = new();
        private List<UserDto> _allUsers = new();
        private List<SupplierDto> _allSuppliers = new();
        private List<PurchaseDto> _allPurchases = new();

        // Dashboard kartochka modallari uchun oxirgi yuklangan ma'lumot
        private StatsDto? _dashStats;
        private List<OrderDto> _dashOrders = new();

        // Barcode scanner support
        private string _barcodeBuffer = "";
        private DateTime _lastBarcodeInput = DateTime.MinValue;

        // Qarz muddati eslatmasi (banner uchun)
        private List<PurchaseDto> _dueReminders = new();
        private List<SupplierDto> _dueSuppliers = new();
        private List<ClientDto> _dueClients = new();

        public MainWindow(UserDto user)
        {
            InitializeComponent();
            ThemeManager.ApplyToWindow(this);
            ThemeManager.HookToggleButton(BtnTheme);
            ScreenFit.Apply(this); // har qanday monitor o'lchamiga moslaydi
            // Kontentni monitor o'lchamiga proporsional moslaydi (kichik ekranda
            // hamma narsa ko'rinadi, kattada to'liq egallaydi)
            ScreenFit.ApplyAutoScale(this, RootScaleT, 1320, 820);
            _currentUser = user;
            TxtCurrentUser.Text = $"👤 {user.FullName}";
            TxtUserRole.Text = user.Role == "Admin" ? "🔑 Admin Panel" : "📊 Buxgalter Panel";
            DpFrom.SelectedDate = DateTime.Today;
            DpTo.SelectedDate = DateTime.Today;
            DpOrderFrom.SelectedDate = DateTime.Today.AddDays(-30);
            DpOrderTo.SelectedDate = DateTime.Today;

            // Enable barcode scanning
            this.PreviewKeyDown += Window_PreviewKeyDown;

            ApplyRolePermissions();

            // Har qanday monitorda to'liq ko'rinishi uchun — to'liq ekran (maximized)
            // holatda ochamiz. Taskbar yo'qolib qolmasligi uchun MaxHeight beriladi.
            this.MaxHeight = SystemParameters.MaximizedPrimaryScreenHeight;
            this.WindowState = WindowState.Maximized;
            BtnMaximize.Content = "🗗";

            // Kirim qarzlari muddati bo'yicha eslatma bannerini tekshiramiz
            Loaded += async (_, _) => await CheckDueRemindersAsync();
        }

        // ════════════════════════════════════════════════════
        //  ROLLAR (Admin = hammasi, Buxgalter = Mahsulotlar + Mijozlar)
        // ════════════════════════════════════════════════════
        private void ApplyRolePermissions()
        {
            bool isAdmin = _currentUser.Role == "Admin";

            // Bazani tozalash faqat admin uchun
            BtnResetDb.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            // Zaxira / tiklash faqat admin uchun
            BtnBackup.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            // O'chirish parolini boshqarish faqat admin uchun
            BtnDeletePwd.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;

            if (isAdmin)
            {
                BtnNavDashboard.Visibility = Visibility.Visible;
                BtnNavOrders.Visibility = Visibility.Visible;
                BtnNavUsers.Visibility = Visibility.Visible;

                ShowPanel("Dashboard");
                SetActiveNav("Dashboard");
            }
            else
            {
                // Buxgalter uchun faqat Mahsulotlar va Mijozlar
                BtnNavDashboard.Visibility = Visibility.Collapsed;
                BtnNavOrders.Visibility = Visibility.Collapsed;
                BtnNavUsers.Visibility = Visibility.Collapsed;

                ShowPanel("Products");
                SetActiveNav("Products");
            }
        }

        // ════════════════════════════════════════════════════
        //  NAVIGATION
        // ════════════════════════════════════════════════════
        private void BtnNav_Click(object sender, RoutedEventArgs e)
        {
            var tag = ((Button)sender).Tag?.ToString() ?? "";
            ShowPanel(tag);
            SetActiveNav(tag);
        }

        private void ShowPanel(string name)
        {
            PanelDashboard.Visibility = Visibility.Collapsed;
            PanelProducts.Visibility = Visibility.Collapsed;
            PanelClients.Visibility = Visibility.Collapsed;
            PanelOrders.Visibility = Visibility.Collapsed;
            PanelUsers.Visibility = Visibility.Collapsed;
            PanelPurchases.Visibility = Visibility.Collapsed;
            PanelSuppliers.Visibility = Visibility.Collapsed;

            TxtPageTitle.Text = name switch
            {
                "Dashboard" => "📊 Dashboard",
                "Products" => "📦 Mahsulotlar",
                "Purchases" => "📥 Kirimlar (oluv)",
                "Suppliers" => "🏭 Firmalar",
                "Clients" => "👥 Mijozlar",
                "Orders" => "🧾 Savdolar tarixi",
                "Users" => "👤 Xodimlar",
                _ => name
            };

            switch (name)
            {
                case "Dashboard": PanelDashboard.Visibility = Visibility.Visible; LoadDashboard(); break;
                case "Products": PanelProducts.Visibility = Visibility.Visible; LoadProducts(); break;
                case "Purchases": PanelPurchases.Visibility = Visibility.Visible; LoadPurchases(); break;
                case "Suppliers": PanelSuppliers.Visibility = Visibility.Visible; LoadSuppliers(); break;
                case "Clients": PanelClients.Visibility = Visibility.Visible; LoadClients(); break;
                case "Orders": PanelOrders.Visibility = Visibility.Visible; LoadOrders(); break;
                case "Users": PanelUsers.Visibility = Visibility.Visible; LoadUsers(); break;
            }
        }

        private void SetActiveNav(string tag)
        {
            BtnNavDashboard.Style = Resources["NavButton"] as Style;
            BtnNavProducts.Style = Resources["NavButton"] as Style;
            BtnNavClients.Style = Resources["NavButton"] as Style;
            BtnNavOrders.Style = Resources["NavButton"] as Style;
            BtnNavUsers.Style = Resources["NavButton"] as Style;
            BtnNavPurchases.Style = Resources["NavButton"] as Style;
            BtnNavSuppliers.Style = Resources["NavButton"] as Style;

            var active = tag switch
            {
                "Dashboard" => BtnNavDashboard,
                "Products" => BtnNavProducts,
                "Purchases" => BtnNavPurchases,
                "Suppliers" => BtnNavSuppliers,
                "Clients" => BtnNavClients,
                "Orders" => BtnNavOrders,
                "Users" => BtnNavUsers,
                _ => BtnNavDashboard
            };
            active.Style = Resources["NavButtonActive"] as Style;
        }

        // ════════════════════════════════════════════════════
        //  DASHBOARD
        // ════════════════════════════════════════════════════
        private async void LoadDashboard() => await ReloadDashboardAsync();

        private async Task ReloadDashboardAsync()
        {
            var from = DpFrom.SelectedDate ?? DateTime.Today;
            var to = DpTo.SelectedDate ?? DateTime.Today;

            var stats = await ApiClient.GetAsync<StatsDto>(
                $"api/Orders/stats?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");

            _dashStats = stats;
            if (stats != null)
            {
                TxtRevenue.Text = $"{stats.TotalRevenue:N0} so'm";
                TxtOrderCount.Text = $"{stats.OrderCount} ta buyurtma";
                TxtProfit.Text = $"{stats.Profit:N0} so'm";
                TxtCost.Text = $"Xarajat: {stats.TotalCost:N0}";
                TxtCash.Text = $"Naqt: {stats.CashTotal:N0}";
                TxtCard.Text = $"Plastik: {stats.CardTotal:N0}";
                TxtDebt.Text = $"{stats.DebtTotal:N0} so'm";
            }

            // Firmalarga bo'lgan umumiy qarzimiz — "QARZLAR" kartochkasida ko'rsatiladi.
            // (Mijozlar qarzi serverdagi statistikadan, firma qarzi firmalar ro'yxatidan.)
            var dashSuppliers = await ApiClient.GetAsync<List<SupplierDto>>("api/Suppliers") ?? new();
            double firmDebtTotal = dashSuppliers.Sum(s => s.DebtBalance);
            TxtFirmDebt.Text = $"{firmDebtTotal:N0} so'm";

            var orders = await ApiClient.GetAsync<List<OrderDto>>(
                $"api/Orders/history?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
            _dashOrders = orders ?? new();
            DgRecentOrders.ItemsSource = _dashOrders.Take(50).ToList();
        }

        private void BtnFilter_Click(object sender, RoutedEventArgs e) => LoadDashboard();

        // Chiroyli loading animatsiyasi bilan yangilash
        private async void BtnRefreshDashboard_Click(object sender, RoutedEventArgs e)
        {
            ShowLoading(true);
            BtnDashRefresh.IsEnabled = false;
            try
            {
                // Animatsiya ko'rinishi uchun qisqa kutish
                await Task.Delay(600);
                await ReloadDashboardAsync();
            }
            finally
            {
                ShowLoading(false);
                BtnDashRefresh.IsEnabled = true;
            }
        }

        // Loading overlay'ni ko'rsatadi va aylanma animatsiyani boshqaradi
        private void ShowLoading(bool show)
        {
            if (show)
            {
                LoadingOverlay.Visibility = Visibility.Visible;
                var spin = new System.Windows.Media.Animation.DoubleAnimation(0, 360,
                    new Duration(TimeSpan.FromSeconds(0.9)))
                {
                    RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever
                };
                SpinRotate.BeginAnimation(System.Windows.Media.RotateTransform.AngleProperty, spin);
            }
            else
            {
                SpinRotate.BeginAnimation(System.Windows.Media.RotateTransform.AngleProperty, null);
                LoadingOverlay.Visibility = Visibility.Collapsed;
            }
        }

        // Stat kartochkasi bosilganda batafsil modal ochiladi
        private async void DashCard_Click(object sender, MouseButtonEventArgs e)
        {
            var tag = (sender as FrameworkElement)?.Tag?.ToString() ?? "";
            var s = _dashStats;

            switch (tag)
            {
                case "Revenue":
                    new StatBreakdownDialog("💰", "Daromad tafsilotlari",
                        new List<(string, string, System.Windows.Media.Brush)>
                        {
                            ("Umumiy daromad (to'langan)", $"{(s?.TotalRevenue ?? 0):N0} so'm", DialogKit.GoldHover),
                            ("Buyurtmalar soni", $"{(s?.OrderCount ?? 0)} ta", DialogKit.TextPrimary),
                            ("Naqd", $"{(s?.CashTotal ?? 0):N0} so'm", DialogKit.GreenHover),
                            ("Plastik", $"{(s?.CardTotal ?? 0):N0} so'm", DialogKit.BlueHover),
                        },
                        _dashOrders)
                    { Owner = this }.ShowDialog();
                    break;

                case "Profit":
                    new StatBreakdownDialog("📈", "Foyda tafsilotlari",
                        new List<(string, string, System.Windows.Media.Brush)>
                        {
                            ("Umumiy daromad", $"{(s?.TotalRevenue ?? 0):N0} so'm", DialogKit.GoldHover),
                            ("Mahsulot tannarxi (xarajat)", $"{(s?.TotalCost ?? 0):N0} so'm", DialogKit.Red),
                            ("Sof foyda", $"{(s?.Profit ?? 0):N0} so'm", DialogKit.GreenHover),
                        })
                    { Owner = this }.ShowDialog();
                    break;

                case "Money":
                    new StatBreakdownDialog("💵", "Naqd / Plastik tafsilotlari",
                        new List<(string, string, System.Windows.Media.Brush)>
                        {
                            ("💵 Naqd to'lovlar", $"{(s?.CashTotal ?? 0):N0} so'm", DialogKit.GreenHover),
                            ("💳 Plastik to'lovlar", $"{(s?.CardTotal ?? 0):N0} so'm", DialogKit.BlueHover),
                            ("Jami tushum", $"{(s?.TotalRevenue ?? 0):N0} so'm", DialogKit.GoldHover),
                        })
                    { Owner = this }.ShowDialog();
                    break;

                case "Debt":
                    var clients = await ApiClient.GetAsync<List<ClientDto>>("api/Clients") ?? new();
                    new DebtorsDialog(clients) { Owner = this }.ShowDialog();
                    break;
            }
        }

        // Buyurtma ustiga 2 marta bosilganda chek modali ochiladi
        private void DgOrders_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is DataGrid dg && dg.SelectedItem is OrderDto o)
            {
                new OrderReceiptDialog(o) { Owner = this }.ShowDialog();
            }
        }

        // ════════════════════════════════════════════════════
        //  BARCODE SCANNER
        // ════════════════════════════════════════════════════
        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // Only process barcode when in Products panel
            if (PanelProducts.Visibility != Visibility.Visible) return;

            // ── Ctrl+2 → Dona, Ctrl+3 → Kg mahsulot qo'shish ──
            // Fokus qayerda bo'lishidan qat'i nazar (qidiruv maydonida ham) ishlaydi.
            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                if (e.Key == Key.D2 || e.Key == Key.NumPad2)
                { OpenAddProduct("Dona"); e.Handled = true; return; }
                if (e.Key == Key.D3 || e.Key == Key.NumPad3)
                { OpenAddProduct("Kg"); e.Handled = true; return; }
            }

            // Check if user is typing in a TextBox
            if (e.OriginalSource is TextBox || e.OriginalSource is PasswordBox) return;

            var now = DateTime.Now;

            // Reset buffer if more than 100ms passed (barcode scanners type fast)
            if ((now - _lastBarcodeInput).TotalMilliseconds > 100)
            {
                _barcodeBuffer = "";
            }

            _lastBarcodeInput = now;

            if (e.Key == Key.Enter && !string.IsNullOrWhiteSpace(_barcodeBuffer))
            {
                ProcessBarcode(_barcodeBuffer.Trim());
                _barcodeBuffer = "";
                e.Handled = true;
            }
            else if (e.Key >= Key.D0 && e.Key <= Key.D9)
            {
                _barcodeBuffer += (e.Key - Key.D0).ToString();
            }
            else if (e.Key >= Key.NumPad0 && e.Key <= Key.NumPad9)
            {
                _barcodeBuffer += (e.Key - Key.NumPad0).ToString();
            }
            else if ((e.Key >= Key.A && e.Key <= Key.Z) || e.Key == Key.Space || e.Key == Key.OemMinus)
            {
                var ch = e.Key == Key.Space ? " " : e.Key == Key.OemMinus ? "-" : e.Key.ToString();
                _barcodeBuffer += ch;
            }
        }

        private async void ProcessBarcode(string barcode)
        {
            barcode = barcode.Trim();
            if (string.IsNullOrWhiteSpace(barcode)) return;

            // Skaner qilingan kodni bazadan qidiramiz (shtrix-kod bo'yicha).
            var existing = await ApiClient.GetAsync<ProductDto>(
                $"api/Products/barcode/{Uri.EscapeDataString(barcode)}");

            if (existing != null)
            {
                // ── Kod allaqachon mavjud — darhol "Kirim qo'shish" taklif qilamiz ──
                var result = MessageBox.Show(
                    $"Mahsulot topildi:\n\n📦 {existing.Name}\n" +
                    $"Hozirgi qoldiq: {existing.StockDisplay}\n\n" +
                    $"Shu mahsulotga kirim (prixod) qo'shilsinmi?",
                    "📦 Mahsulot topildi",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    var dlg = new StockDialog(existing) { Owner = this };
                    if (dlg.ShowDialog() == true) { LoadProducts(); RefreshReminders(); }
                }
            }
            else
            {
                // ── Kod bazada yo'q — yangi mahsulot qo'shish oynasi, kod avtomat to'ldiriladi ──
                var result = MessageBox.Show(
                    $"Bu shtrix-kod bazada topilmadi:\n\n🔖 {barcode}\n\n" +
                    $"Yangi mahsulot sifatida qo'shilsinmi?",
                    "✨ Yangi mahsulot",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    var dlg = new ProductDialog(null, barcode) { Owner = this };
                    if (dlg.ShowDialog() == true) { LoadProducts(); RefreshReminders(); }
                }
            }
        }

        // ════════════════════════════════════════════════════
        //  PRODUCTS
        // ════════════════════════════════════════════════════
        private async void LoadProducts()
        {
            _allProducts = await ApiClient.GetAsync<List<ProductDto>>("api/Products") ?? new();
            DgProducts.ItemsSource = new ObservableCollection<ProductDto>(_allProducts);
        }

        private void TxtProductSearch_Changed(object sender, TextChangedEventArgs e)
        {
            var q = TxtProductSearch.Text.ToLower();
            DgProducts.ItemsSource = _allProducts.Where(p => p.Name.ToLower().Contains(q)).ToList();
        }

        private void BtnAddProduct_Click(object sender, RoutedEventArgs e) => OpenAddProduct();

        // Yangi mahsulot qo'shish oynasini ochadi.
        //  • unit = null  → standart (Blok) tanlangan holda
        //  • unit = "Dona"/"Kg" → Ctrl+2 / Ctrl+3 yorliqlari uchun mos tur tanlangan holda
        private void OpenAddProduct(string? unit = null)
        {
            var dlg = new ProductDialog(null, "", unit) { Owner = this };
            if (dlg.ShowDialog() == true) { LoadProducts(); RefreshReminders(); }
        }

        private void TxtBarcodeInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && !string.IsNullOrWhiteSpace(TxtBarcodeInput.Text))
            {
                ProcessBarcode(TxtBarcodeInput.Text.Trim());
                TxtBarcodeInput.Clear();
                e.Handled = true;
            }
        }

        private void BtnBarcodeSearch_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(TxtBarcodeInput.Text))
            {
                ProcessBarcode(TxtBarcodeInput.Text.Trim());
                TxtBarcodeInput.Clear();
            }
            else
            {
                MessageBox.Show("Barkod kiriting!", "Diqqat", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnAddStock_Click(object sender, RoutedEventArgs e)
        {
            if (DgProducts.SelectedItem is not ProductDto p)
            {
                MessageBox.Show("Avval mahsulotni tanlang!", "Diqqat",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var dlg = new StockDialog(p);
            if (dlg.ShowDialog() == true) { LoadProducts(); RefreshReminders(); }
        }

        private void BtnEditProduct_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is ProductDto p)
            {
                var dlg = new ProductDialog(p);
                if (dlg.ShowDialog() == true) LoadProducts();
            }
        }

        private async void BtnDeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is not ProductDto p) return;
            if (!await EnsureDeleteAllowedAsync(p.Name)) return;
            if (MessageBox.Show($"'{p.Name}' o'chirilsinmi?", "Tasdiqlash",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            await ApiClient.DeleteAsync($"api/Products/{p.Id}");
            LoadProducts();
        }

        // ════════════════════════════════════════════════════
        //  O'CHIRISH RUXSATI (Buxgalter uchun parol)
        //  Buxgalter mahsulot/mijoz/firma o'chirmoqchi bo'lsa — admin o'rnatgan
        //  parol so'raladi. Admin va boshqa rollar erkin o'chiradi. Agar parol
        //  o'rnatilmagan (bo'sh) bo'lsa — hech kimdan so'ralmaydi.
        // ════════════════════════════════════════════════════
        private async Task<bool> EnsureDeleteAllowedAsync(string itemName = "")
        {
            if (_currentUser.Role != "Accountant") return true;

            var s = await ApiClient.GetAsync<SettingDto>("api/Settings/DeletePassword");
            var pwd = s?.Value ?? "";
            if (string.IsNullOrEmpty(pwd)) return true;   // parol o'rnatilmagan — erkin

            var dlg = new DeletePasswordDialog(pwd, itemName) { Owner = this };
            return dlg.ShowDialog() == true && dlg.Verified;
        }

        // Mahsulot ustiga 2 marta bosilganda — to'g'ridan-to'g'ri "Kirim qo'shish" modali
        private void DgProducts_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (DgProducts.SelectedItem is ProductDto p)
            {
                var dlg = new StockDialog(p);
                if (dlg.ShowDialog() == true) { LoadProducts(); RefreshReminders(); }
            }
        }

        // Qatordagi "📥 Kirim qo'shish" tugmasi
        private void BtnRowAddStock_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is ProductDto p)
            {
                var dlg = new StockDialog(p);
                if (dlg.ShowDialog() == true) { LoadProducts(); RefreshReminders(); }
            }
        }

        // Qatordagi "📜 Kirimlar tarixi" tugmasi
        private async void BtnStockHistory_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is not ProductDto p) return;
            var entries = await ApiClient.GetAsync<List<StockEntryDto>>($"api/Products/{p.Id}/stocks") ?? new();
            new StockHistoryDialog(p, entries) { Owner = this }.ShowDialog();
        }

        // Qatordagi "🏢 FIRMA" tugmasi — mahsulot qaysi firmalardan kelgan (tarix)
        private async void BtnProductSupplierHistory_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is not ProductDto p) return;
            var rows = await ApiClient.GetAsync<List<ProductSupplierDto>>($"api/Products/{p.Id}/suppliers") ?? new();
            new ProductSupplierHistoryDialog(p, rows) { Owner = this }.ShowDialog();
        }

        // ════════════════════════════════════════════════════
        //  CLIENTS
        // ════════════════════════════════════════════════════
        private async void LoadClients()
        {
            _allClients = await ApiClient.GetAsync<List<ClientDto>>("api/Clients") ?? new();
            DgClients.ItemsSource = new ObservableCollection<ClientDto>(_allClients);
            UpdateClientStats();
        }

        // Mijozlar bo'limi yuqorisidagi statistika (jami / umumiy qarz / qarzdorlar)
        private void UpdateClientStats()
        {
            TxtClientStatCount.Text = $"{_allClients.Count} ta";
            TxtClientStatDebt.Text = $"{_allClients.Sum(c => c.DebtBalance):N0} so'm";
            TxtClientStatDebtors.Text = $"{_allClients.Count(c => c.HasDebt)} ta";
        }

        private void TxtClientSearch_Changed(object sender, TextChangedEventArgs e)
        {
            var q = TxtClientSearch.Text.ToLower();
            DgClients.ItemsSource = _allClients.Where(c => c.Name.ToLower().Contains(q)).ToList();
        }

        private void BtnAddClient_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new ClientDialog();
            if (dlg.ShowDialog() == true) LoadClients();
        }

        private void BtnEditClient_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is ClientDto c)
            {
                var dlg = new ClientDialog(c);
                if (dlg.ShowDialog() == true) LoadClients();
            }
        }

        // Mijoz qarzini to'lash oynasi
        private void BtnPayDebt_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is not ClientDto c) return;
            if (c.DebtBalance <= 0.01)
            {
                MessageBox.Show($"'{c.Name}' mijozida qarz yo'q.", "Diqqat",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var dlg = new ClientDebtDialog(c) { Owner = this };
            dlg.ShowDialog();
            if (dlg.PaymentMade) LoadClients();   // qarz o'zgargan bo'lsa ro'yxatni yangilaymiz
        }

        private async void BtnDeleteClient_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is not ClientDto c) return;
            if (!await EnsureDeleteAllowedAsync(c.Name)) return;
            if (MessageBox.Show($"'{c.Name}' o'chirilsinmi?", "Tasdiqlash",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            await ApiClient.DeleteAsync($"api/Clients/{c.Id}");
            LoadClients();
        }

        // ════════════════════════════════════════════════════
        //  ORDERS
        // ════════════════════════════════════════════════════
        private async void LoadOrders()
        {
            var from = DpOrderFrom.SelectedDate ?? DateTime.Today.AddDays(-30);
            var to = DpOrderTo.SelectedDate ?? DateTime.Today;
            var orders = await ApiClient.GetAsync<List<OrderDto>>(
                $"api/Orders/history?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
            DgOrders.ItemsSource = orders ?? new();
        }

        private void BtnOrderFilter_Click(object sender, RoutedEventArgs e) => LoadOrders();

        // ════════════════════════════════════════════════════
        //  USERS
        // ════════════════════════════════════════════════════
        private async void LoadUsers()
        {
            // includeInactive=true — nofaol qilingan xodimlar ham ro'yxatda ko'rinadi
            // (nofaolga o'tkazib saqlanganda xodim yo'qolib qolmaydi).
            _allUsers = await ApiClient.GetAsync<List<UserDto>>("api/Users?includeInactive=true") ?? new();
            DgUsers.ItemsSource = new ObservableCollection<UserDto>(_allUsers);
        }

        private void BtnAddUser_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new UserDialog();
            if (dlg.ShowDialog() == true) LoadUsers();
        }

        private void BtnEditUser_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is UserDto u)
            {
                var dlg = new UserDialog(u);
                if (dlg.ShowDialog() == true) LoadUsers();
            }
        }

        private async void BtnDeleteUser_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is not UserDto u) return;
            if (u.Role == "Admin")
            {
                MessageBox.Show("Admin o'chirib bo'lmaydi!", "Xato",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if (MessageBox.Show($"'{u.FullName}' o'chirilsinmi?", "Tasdiqlash",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            await ApiClient.DeleteAsync($"api/Users/{u.Id}");
            LoadUsers();
        }

        // ════════════════════════════════════════════════════
        //  SUPPLIERS (FIRMALAR)
        // ════════════════════════════════════════════════════
        private async void LoadSuppliers()
        {
            _allSuppliers = await ApiClient.GetAsync<List<SupplierDto>>("api/Suppliers") ?? new();
            DgSuppliers.ItemsSource = new ObservableCollection<SupplierDto>(_allSuppliers);
            UpdateSupplierStats();
        }

        // Firmalar bo'limi yuqorisidagi statistika (jami / bizning umumiy qarz / qarzdor firmalar)
        private void UpdateSupplierStats()
        {
            TxtSupplierStatCount.Text = $"{_allSuppliers.Count} ta";
            TxtSupplierStatDebt.Text = $"{_allSuppliers.Sum(s => s.DebtBalance):N0} so'm";
            TxtSupplierStatDebtors.Text = $"{_allSuppliers.Count(s => s.HasDebt)} ta";
        }

        private void TxtSupplierSearch_Changed(object sender, TextChangedEventArgs e)
        {
            var q = TxtSupplierSearch.Text.ToLower();
            DgSuppliers.ItemsSource = _allSuppliers.Where(s => s.Name.ToLower().Contains(q)
                || (s.Phone ?? "").ToLower().Contains(q)).ToList();
        }

        private void BtnAddSupplier_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SupplierDialog { Owner = this };
            if (dlg.ShowDialog() == true) LoadSuppliers();
        }

        private void BtnEditSupplier_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is SupplierDto s)
            {
                var dlg = new SupplierDialog(s) { Owner = this };
                if (dlg.ShowDialog() == true) LoadSuppliers();
            }
        }

        private void BtnPaySupplierDebt_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is not SupplierDto s) return;
            if (s.DebtBalance <= 0.5)
            {
                MessageBox.Show($"'{s.Name}' firmasiga qarzimiz yo'q.", "Diqqat",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var dlg = new SupplierDebtDialog(s) { Owner = this };
            dlg.ShowDialog();
            if (dlg.PaymentMade) { LoadSuppliers(); RefreshReminders(); }
        }

        private async void BtnSupplierHistory_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is not SupplierDto s) return;
            var purchases = await ApiClient.GetAsync<List<PurchaseDto>>($"api/Suppliers/{s.Id}/purchases") ?? new();
            var payments = await ApiClient.GetAsync<List<SupplierPaymentDto>>($"api/Suppliers/{s.Id}/payments") ?? new();
            new SupplierHistoryDialog(s, purchases, payments) { Owner = this }.ShowDialog();
        }

        private async void BtnDeleteSupplier_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is not SupplierDto s) return;
            if (!await EnsureDeleteAllowedAsync(s.Name)) return;
            if (MessageBox.Show($"'{s.Name}' firmasi o'chirilsinmi?", "Tasdiqlash",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            bool ok = await ApiClient.DeleteAsync($"api/Suppliers/{s.Id}");
            if (!ok)
                MessageBox.Show("O'chirib bo'lmadi. Bu firmada kirimlar tarixi bor bo'lishi mumkin.",
                    "Diqqat", MessageBoxButton.OK, MessageBoxImage.Warning);
            LoadSuppliers();
        }

        // ════════════════════════════════════════════════════
        //  QARZ MUDDATI ESLATMASI (banner)
        // ════════════════════════════════════════════════════
        // To'lash muddati kelgan firma qarzlarini tekshiradi va yuqorida
        // banner ko'rsatadi. Banner bosilsa — DueRemindersDialog ochiladi.
        private async Task CheckDueRemindersAsync()
        {
            var due = await ApiClient.GetAsync<List<PurchaseDto>>("api/Purchases/due") ?? new();
            var supDue = await ApiClient.GetAsync<List<SupplierDto>>("api/Suppliers/due") ?? new();
            var cliDue = await ApiClient.GetAsync<List<ClientDto>>("api/Clients/due") ?? new();
            _dueReminders = due;
            _dueSuppliers = supDue;
            _dueClients = cliDue;

            int count = due.Count + supDue.Count + cliDue.Count;
            if (count > 0)
            {
                double total = due.Sum(p => p.Debt) + supDue.Sum(s => s.DebtBalance)
                               + cliDue.Sum(c => c.DebtBalance);
                TxtReminderTitle.Text = $"Bugun {count} ta qarz to'lov muddati keldi";
                TxtReminderSub.Text = $"Jami qarz: {total:N0} so'm — ko'rish uchun bosing";
                TxtReminderCount.Text = count.ToString();
                ReminderBanner.Visibility = Visibility.Visible;
            }
            else
            {
                ReminderBanner.Visibility = Visibility.Collapsed;
            }
        }

        // Boshqa joylardan "ehtiyotsiz" (fire-and-forget) chaqirish uchun
        private async void RefreshReminders() => await CheckDueRemindersAsync();

        private async void ReminderBanner_Click(object sender, MouseButtonEventArgs e)
        {
            if (_dueReminders.Count == 0 && _dueSuppliers.Count == 0 && _dueClients.Count == 0)
            { await CheckDueRemindersAsync(); return; }

            var dlg = new DueRemindersDialog(
                new List<PurchaseDto>(_dueReminders),
                new List<SupplierDto>(_dueSuppliers),
                new List<ClientDto>(_dueClients))
            { Owner = this };
            dlg.ShowDialog();

            // To'lov yoki "Tushunarli" bo'lgan bo'lsa — banner va ochiq ro'yxatlarni yangilaymiz
            await CheckDueRemindersAsync();
            if (dlg.Changed)
            {
                if (PanelSuppliers.Visibility == Visibility.Visible) LoadSuppliers();
                if (PanelPurchases.Visibility == Visibility.Visible) LoadPurchases();
                if (PanelClients.Visibility == Visibility.Visible) LoadClients();
            }
        }

        // ════════════════════════════════════════════════════
        //  PURCHASES (KIRIMLAR / OLUV)
        // ════════════════════════════════════════════════════
        private async void LoadPurchases()
        {
            var from = DpPurchaseFrom.SelectedDate ?? DateTime.Today.AddDays(-30);
            var to = DpPurchaseTo.SelectedDate ?? DateTime.Today;
            _allPurchases = await ApiClient.GetAsync<List<PurchaseDto>>(
                $"api/Purchases?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? new();
            DgPurchases.ItemsSource = new ObservableCollection<PurchaseDto>(_allPurchases);
        }

        private void BtnPurchaseFilter_Click(object sender, RoutedEventArgs e) => LoadPurchases();

        private void BtnAddPurchase_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new PurchaseDialog { Owner = this };
            if (dlg.ShowDialog() == true)
            {
                LoadPurchases();
                // Kirim qilingach mahsulot qoldiqlari ham o'zgaradi
                _allProducts = new();
                RefreshReminders();
            }
        }

        private void BtnPurchaseDetails_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is PurchaseDto p)
                new PurchaseDetailsDialog(p) { Owner = this }.ShowDialog();
        }

        private void DgPurchases_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (DgPurchases.SelectedItem is PurchaseDto p)
                new PurchaseDetailsDialog(p) { Owner = this }.ShowDialog();
        }

        private async void BtnDeletePurchase_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is not PurchaseDto p) return;
            if (MessageBox.Show(
                $"Kirim #{p.Id} o'chirilsinmi?\n\nDiqqat: bu mahsulot qoldiqlarini kamaytiradi " +
                $"va firma qarzini tiklaydi (qaytaradi).",
                "Tasdiqlash", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            bool ok = await ApiClient.DeleteAsync($"api/Purchases/{p.Id}");
            if (!ok)
                MessageBox.Show("Kirimni o'chirib bo'lmadi.", "Xato",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            LoadPurchases();
            RefreshReminders();
        }

        // ════════════════════════════════════════════════════
        //  WINDOW CONTROLS
        // ════════════════════════════════════════════════════
        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            Close();
        }

        // Zaxira / Tiklash oynasi (faqat admin)
        private void BtnBackup_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new BackupRestoreDialog { Owner = this };
            dlg.ShowDialog();

            if (dlg.RestoreCompleted)
            {
                // Baza tiklandi — foydalanuvchi so'ragandek ilova butunlay yopiladi.
                // Qayta ochilganda tiklangan (eski) baza bilan login qilinadi.
                Application.Current.Shutdown();
            }
        }

        // Buxgalter o'chirish parolini o'rnatish/o'zgartirish (faqat admin)
        private void BtnDeletePassword_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new DeletePasswordSettingsDialog { Owner = this };
            dlg.ShowDialog();
        }

        // Barcha baza ma'lumotlarini tozalash (faqat admin)
        private void BtnResetDatabase_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new DatabaseResetDialog { Owner = this };
            dlg.ShowDialog();

            if (dlg.ResetCompleted)
            {
                // Baza bo'shadi — login oynaga qaytamiz va eslatma ko'rsatamiz
                LoginWindow.ShowResetNotice = true;
                new LoginWindow().Show();
                Close();
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
        private void BtnMinimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

        // SHU YERGA MAXIMIZE MANTIG'I QO'SHILADI
        private void BtnMaximize_Click(object sender, RoutedEventArgs e)
        {
            if (WindowState == WindowState.Normal)
            {
                // WindowStyle="None" bo'lganda Taskbar yo'qolib qolmasligi uchun MaxHeight beriladi
                this.MaxHeight = SystemParameters.MaximizedPrimaryScreenHeight;
                WindowState = WindowState.Maximized;
                BtnMaximize.Content = "🗗"; // Kichraytirish ikonkasiga aylanadi
            }
            else
            {
                WindowState = WindowState.Normal;
                BtnMaximize.Content = "🗖"; // Kattalashtirish ikonkasiga aylanadi
            }
        }

        private void Border_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed) DragMove();
        }

        // ════════════════════════════════════════════════════
        //  EXCEL EKSPORT (har bir bo'limdagi "📥 Excel" tugmasi)
        //  Har bir tugma joriy DataGrid'da KO'RINAYOTGAN ma'lumotni yuklaydi —
        //  ya'ni sana filtri yoki qidiruv qo'llanilgan bo'lsa, aynan o'shalar
        //  Excelga tushadi.
        // ════════════════════════════════════════════════════

        // DataGrid ichidagi joriy (filtrlangan) elementlarni T turida oladi.
        private static List<T> GridItems<T>(DataGrid grid)
        {
            var list = new List<T>();
            if (grid.ItemsSource is System.Collections.IEnumerable en)
                foreach (var o in en)
                    if (o is T t) list.Add(t);
            return list;
        }

        // Sana oralig'i bo'lgan bo'limlar uchun tagsarlavha
        private static string RangeSubtitle(DateTime? from, DateTime? to, int count)
        {
            string f = from?.ToString("dd.MM.yyyy") ?? "...";
            string t = to?.ToString("dd.MM.yyyy") ?? "...";
            return $"Sana: {f} — {t}    •    Jami: {count} ta    •    Yuklandi: {DateTime.Now:dd.MM.yyyy HH:mm}";
        }

        // Sana filtri bo'lmagan bo'limlar uchun tagsarlavha
        private static string ListSubtitle(int count)
            => $"Jami: {count} ta    •    Yuklandi: {DateTime.Now:dd.MM.yyyy HH:mm}";

        // Umumiy yordamchi: bo'sh bo'lsa ogohlantiradi, aks holda SaveFileDialog
        // ochib faylga yozadi va ochishni taklif qiladi.
        private void SaveExcelFile(
            string suggestedName, string sheetName, string title, string subtitle,
            IReadOnlyList<string> headers, IReadOnlyList<ExcelCellType> types,
            IReadOnlyList<IReadOnlyList<object?>> rows, IReadOnlyList<object?>? totals = null)
        {
            if (rows.Count == 0)
            {
                MessageBox.Show("Yuklash uchun ma'lumot yo'q.", "Diqqat",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dlg = new SaveFileDialog
            {
                Title = "Excelga yuklash",
                Filter = "Excel fayl (*.xlsx)|*.xlsx",
                FileName = $"{suggestedName}_{DateTime.Now:yyyy-MM-dd_HH-mm}.xlsx",
                DefaultExt = ".xlsx",
                AddExtension = true
            };
            if (dlg.ShowDialog(this) != true) return;

            try
            {
                ExcelExporter.Save(dlg.FileName, sheetName, title, subtitle, headers, types, rows, totals);

                if (MessageBox.Show(
                        $"✅ Excel fayl saqlandi:\n{dlg.FileName}\n\nFaylni hozir ochaymizmi?",
                        "Tayyor", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = dlg.FileName,
                        UseShellExecute = true
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Excelga yuklashda xatolik:\n" + ex.Message, "Xato",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── MAHSULOTLAR ──
        private void BtnExportProducts_Click(object sender, RoutedEventArgs e)
        {
            var items = GridItems<ProductDto>(DgProducts);
            var headers = new[] { "ID", "Mahsulot nomi", "Barkod", "Blokdagi miqdor",
                "Qoldiq (dona/kg)", "Xarid (blok)", "Sotuv (blok)", "Sotuv (dona)", "Firma", "Qo'shilgan" };
            var types = new[] { ExcelCellType.Integer, ExcelCellType.Text, ExcelCellType.Text,
                ExcelCellType.Integer, ExcelCellType.Integer, ExcelCellType.Money, ExcelCellType.Money,
                ExcelCellType.Money, ExcelCellType.Text, ExcelCellType.DateTime };
            var rows = items.Select(p => (IReadOnlyList<object?>)new object?[]
            {
                p.Id, p.Name, p.BarcodeDisplay, p.QuantityInBlock, p.TotalPieces,
                p.BuyPriceBlock, p.SellPriceBlock, p.SellPricePiece, p.LastSupplierDisplay,
                p.CreatedAt == default ? (object?)null : p.CreatedAt
            }).ToList();

            SaveExcelFile("Mahsulotlar", "Mahsulotlar", "📦 Mahsulotlar ro'yxati",
                ListSubtitle(items.Count), headers, types, rows);
        }

        // ── MIJOZLAR ──
        private void BtnExportClients_Click(object sender, RoutedEventArgs e)
        {
            var items = GridItems<ClientDto>(DgClients);
            var headers = new[] { "ID", "Mijoz ismi", "Telefon", "Qarz", "Holat", "Qarz muddati" };
            var types = new[] { ExcelCellType.Integer, ExcelCellType.Text, ExcelCellType.Text,
                ExcelCellType.Money, ExcelCellType.Text, ExcelCellType.Text };
            var rows = items.Select(c => (IReadOnlyList<object?>)new object?[]
            {
                c.Id, c.Name, string.IsNullOrWhiteSpace(c.Phone) ? "—" : c.Phone,
                c.DebtBalance, c.HasDebt ? "Qarzdor" : "Qarzsiz", c.DueDisplay
            }).ToList();
            var totals = new object?[] { "JAMI", null, null, items.Sum(c => c.DebtBalance), null, null };

            SaveExcelFile("Mijozlar", "Mijozlar", "👥 Mijozlar ro'yxati",
                ListSubtitle(items.Count), headers, types, rows, totals);
        }

        // ── FIRMALAR ──
        private void BtnExportSuppliers_Click(object sender, RoutedEventArgs e)
        {
            var items = GridItems<SupplierDto>(DgSuppliers);
            var headers = new[] { "ID", "Firma nomi", "Telefon", "Bizning qarz", "Holat", "Qarz muddati" };
            var types = new[] { ExcelCellType.Integer, ExcelCellType.Text, ExcelCellType.Text,
                ExcelCellType.Money, ExcelCellType.Text, ExcelCellType.Text };
            var rows = items.Select(s => (IReadOnlyList<object?>)new object?[]
            {
                s.Id, s.Name, s.PhoneDisplay, s.DebtBalance,
                s.HasDebt ? "Qarz bor" : "Qarzsiz", s.DueDisplay
            }).ToList();
            var totals = new object?[] { "JAMI", null, null, items.Sum(s => s.DebtBalance), null, null };

            SaveExcelFile("Firmalar", "Firmalar", "🏭 Firmalar ro'yxati",
                ListSubtitle(items.Count), headers, types, rows, totals);
        }

        // ── XODIMLAR ──
        private void BtnExportUsers_Click(object sender, RoutedEventArgs e)
        {
            var items = GridItems<UserDto>(DgUsers);
            var headers = new[] { "ID", "F.I.O", "Username", "Lavozim", "Holat" };
            var types = new[] { ExcelCellType.Integer, ExcelCellType.Text, ExcelCellType.Text,
                ExcelCellType.Text, ExcelCellType.Text };
            var rows = items.Select(u => (IReadOnlyList<object?>)new object?[]
            {
                u.Id, u.FullName, u.Username, u.RoleDisplay, u.IsActive ? "Faol" : "Faol emas"
            }).ToList();

            SaveExcelFile("Xodimlar", "Xodimlar", "👤 Xodimlar ro'yxati",
                ListSubtitle(items.Count), headers, types, rows);
        }

        // ── KIRIMLAR (sana oralig'i bilan) ──
        private void BtnExportPurchases_Click(object sender, RoutedEventArgs e)
        {
            var items = GridItems<PurchaseDto>(DgPurchases);
            var headers = new[] { "ID", "Firma", "Mahsulot (xil)", "Jami", "To'langan", "Qarz",
                "Holat", "To'lash muddati", "Sana" };
            var types = new[] { ExcelCellType.Integer, ExcelCellType.Text, ExcelCellType.Integer,
                ExcelCellType.Money, ExcelCellType.Money, ExcelCellType.Money, ExcelCellType.Text,
                ExcelCellType.Text, ExcelCellType.DateTime };
            var rows = items.Select(p => (IReadOnlyList<object?>)new object?[]
            {
                p.Id, p.SupplierName, p.ItemCount, p.TotalSum, p.PaidSum, p.Debt,
                p.StatusDisplay, p.DueDisplay, p.CreatedAt == default ? (object?)null : p.CreatedAt
            }).ToList();
            var totals = new object?[]
            {
                "JAMI", null, null, items.Sum(p => p.TotalSum), items.Sum(p => p.PaidSum),
                items.Sum(p => p.Debt), null, null, null
            };

            SaveExcelFile("Kirimlar", "Kirimlar", "📥 Kirimlar (oluv)",
                RangeSubtitle(DpPurchaseFrom.SelectedDate, DpPurchaseTo.SelectedDate, items.Count),
                headers, types, rows, totals);
        }

        // ── SAVDOLAR (Savdolar bo'limi, sana oralig'i bilan) ──
        private void BtnExportOrders_Click(object sender, RoutedEventArgs e)
        {
            var items = GridItems<OrderDto>(DgOrders);
            ExportOrdersList(items, "Savdolar", "🧾 Savdolar tarixi",
                RangeSubtitle(DpOrderFrom.SelectedDate, DpOrderTo.SelectedDate, items.Count));
        }

        // ── DASHBOARD (so'nggi buyurtmalar, dashboard sana oralig'i bilan) ──
        private void BtnExportDashboard_Click(object sender, RoutedEventArgs e)
        {
            var items = GridItems<OrderDto>(DgRecentOrders);
            ExportOrdersList(items, "Songgi_buyurtmalar", "📊 So'nggi buyurtmalar",
                RangeSubtitle(DpFrom.SelectedDate, DpTo.SelectedDate, items.Count));
        }

        // Savdolar/buyurtmalar ro'yxatini umumiy formatda Excelga yozadi.
        private void ExportOrdersList(List<OrderDto> items, string fileName, string title, string subtitle)
        {
            var headers = new[] { "ID", "Mijoz", "Sotuvchi", "Kassir", "Jami summa", "To'langan",
                "Qarz", "Holat", "To'lov turi", "Sana" };
            var types = new[] { ExcelCellType.Integer, ExcelCellType.Text, ExcelCellType.Text,
                ExcelCellType.Text, ExcelCellType.Money, ExcelCellType.Money, ExcelCellType.Money,
                ExcelCellType.Text, ExcelCellType.Text, ExcelCellType.DateTime };
            var rows = items.Select(o => (IReadOnlyList<object?>)new object?[]
            {
                o.Id, o.ClientName, o.SellerName, o.CashierName, o.TotalSum, o.PaidSum, o.Debt,
                o.StatusDisplay, o.PaymentType, o.CreatedAt == default ? (object?)null : o.CreatedAt
            }).ToList();
            var totals = new object?[]
            {
                "JAMI", null, null, null, items.Sum(o => o.TotalSum), items.Sum(o => o.PaidSum),
                items.Sum(o => o.Debt), null, null, null
            };

            SaveExcelFile(fileName, "Savdolar", title, subtitle, headers, types, rows, totals);
        }
    }
}