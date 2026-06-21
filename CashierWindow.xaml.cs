using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace StoreSystem.Desktop
{
    public partial class CashierWindow : Window
    {
        private readonly UserDto _currentUser;
        private OrderDto? _selectedOrder;
        private string? _paymentType;          // null = hali tanlanmagan
        private bool _formattingAmount;        // To'lov maydonini formatlashda rekursiyani oldini olish
        private bool _mixUpdating;             // Aralash to'lov maydonlarida rekursiyani oldini olish
        private readonly DispatcherTimer _refreshTimer;
        private List<OrderDto> _historyOrders = new();

        // Avtomatik yangilash (timer) ustma-ust ishlab ketmasligi uchun qulf.
        private bool _ordersLoading;

        // Offline sotuvlarni serverga yuborib turish (sinxron) uchun.
        private DispatcherTimer? _syncTimer;
        private bool _syncing;          // push ustma-ust ishlamasligi uchun qulf
        private int _syncTick;          // katalogni vaqti-vaqti bilan yangilash uchun sanagich

        // Tezkor sotuv (skaner) savati
        private readonly ObservableCollection<ScanCartLine> _scanCart = new();

        // Yangi buyurtmani aniqlash uchun
        private HashSet<int> _knownOrderIds = new();
        private bool _initialOrdersLoaded = false;
        private DispatcherTimer? _bannerTimer;

        // Buyurtma kartalari ranglari (XAML resurslariga bog'lanmasdan).
        // Mavzu o'zgarganda ApplyCardTheme() ularning rangini joyida yangilaydi.
        private static readonly SolidColorBrush DefaultCardBg = new SolidColorBrush(Color.FromRgb(0x0D, 0x1A, 0x26));
        private static readonly SolidColorBrush DefaultBorder = new SolidColorBrush(Color.FromRgb(0x1F, 0x2A, 0x44));
        private static readonly SolidColorBrush CashOnBg = new SolidColorBrush(Color.FromRgb(0x0D, 0x2A, 0x1A));
        private static readonly SolidColorBrush CashOnBorder = new SolidColorBrush(Color.FromRgb(0x22, 0xC5, 0x5E));
        private static readonly SolidColorBrush CardOnBg = new SolidColorBrush(Color.FromRgb(0x0D, 0x1A, 0x2A));
        private static readonly SolidColorBrush CardOnBorder = new SolidColorBrush(Color.FromRgb(0x3B, 0x82, 0xF6));
        private static readonly SolidColorBrush MixedOnBg = new SolidColorBrush(Color.FromRgb(0x2A, 0x22, 0x0D));
        private static readonly SolidColorBrush MixedOnBorder = new SolidColorBrush(Color.FromRgb(0xFB, 0xBF, 0x24));
        private static readonly SolidColorBrush GreenText = new SolidColorBrush(Color.FromRgb(0x34, 0xD3, 0x99));
        private static readonly SolidColorBrush RedText = new SolidColorBrush(Color.FromRgb(0xF8, 0x71, 0x71));
        private static readonly SolidColorBrush MutedText = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B));
        private static bool _cardThemeHooked;

        // Buyurtma kartalari ranglarini tungi/kunduzgi rejimga moslaydi.
        private static void ApplyCardTheme()
        {
            bool l = ThemeManager.IsLight;
            DefaultCardBg.Color = ThemeManager.Parse(l ? "#FFFFFF" : "#0D1A26");
            DefaultBorder.Color = ThemeManager.Parse(l ? "#E2E8F0" : "#1F2A44");
            CashOnBg.Color = ThemeManager.Parse(l ? "#DCFCE7" : "#0D2A1A");
            CashOnBorder.Color = ThemeManager.Parse(l ? "#16A34A" : "#22C55E");
            CardOnBg.Color = ThemeManager.Parse(l ? "#DBEAFE" : "#0D1A2A");
            CardOnBorder.Color = ThemeManager.Parse(l ? "#2563EB" : "#3B82F6");
            MixedOnBg.Color = ThemeManager.Parse(l ? "#FEF3C7" : "#2A220D");
            MixedOnBorder.Color = ThemeManager.Parse(l ? "#D97706" : "#FBBF24");
            GreenText.Color = ThemeManager.Parse(l ? "#15803D" : "#34D399");
            RedText.Color = ThemeManager.Parse(l ? "#DC2626" : "#F87171");
            MutedText.Color = ThemeManager.Parse(l ? "#6B7280" : "#64748B");
        }

        public CashierWindow(UserDto user)
        {
            InitializeComponent();
            ThemeManager.ApplyToWindow(this);
            ThemeManager.HookToggleButton(BtnTheme);
            ApplyCardTheme();
            if (!_cardThemeHooked)
            {
                ThemeManager.ThemeChanged += ApplyCardTheme;
                _cardThemeHooked = true;
            }
            ScreenFit.Apply(this); // Normal holatga o'tganda ham monitorga moslaydi
            // Kontentni monitor o'lchamiga proporsional moslaydi — kichik ekranda
            // (masalan 1024x768 monobloklar) butun panel sig'adi, hech narsa kesilmaydi.
            ScreenFit.ApplyAutoScale(this, RootScaleT, 1320, 820);
            _currentUser = user;
            TxtCashierName.Text = $"👤 {user.FullName}";

            // Tezkor sotuvda miqdorni klaviaturadan +/- bilan boshqarish
            // (sensorli ekranda sichqonchasiz ishlash uchun)
            PreviewKeyDown += CashierWindow_PreviewKeyDown;

            // Kassa oynasi har doim to'liq ekranda ochiladi (taskbar ko'rinib turishi uchun MaxHeight beriladi)
            this.MaxHeight = SystemParameters.MaximizedPrimaryScreenHeight;
            WindowState = WindowState.Maximized;
            BtnMaximizeCashier.Content = "🗗";

            // Jonli soat
            var clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            clock.Tick += (_, _) => TxtTime.Text = DateTime.Now.ToString("HH:mm:ss");
            clock.Start();
            TxtTime.Text = DateTime.Now.ToString("HH:mm:ss");

            // Har 3 soniyada buyurtmalarni avtomatik yangilaymiz (real vaqt rejimi).
            // Yangi buyurtma kelsa — ovoz + ekranda bildirishnoma chiqadi.
            _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            _refreshTimer.Tick += (_, _) => LoadOrders();
            _refreshTimer.Start();

            // Tarix uchun standart sana oralig'i
            DpHistFrom.SelectedDate = DateTime.Today.AddDays(-30);
            DpHistTo.SelectedDate = DateTime.Today;

            ShowEmpty();
            LoadOrders();

            // Server bilan aloqa uzilsa/tiklansa — banner ko'rsatamiz/yashiramiz
            // (MessageBox chiqarmaymiz, ekran "daraq-daraq" qilmaydi).
            ApiClient.ConnectivityChanged += OnConnectivityChanged;
            this.Closed += CashierWindow_Closed;

            // ── OFFLINE KASSA ────────────────────────────────────────
            //  Server o'chsa ham kassir sotaversin: mahsulot katalogini lokalga
            //  yuklab qo'yamiz va offline saqlangan sotuvlarni server qaytganda
            //  avtomatik yuboramiz.
            _ = InitOfflineAsync();

            // Har 15 soniyada: onlayn bo'lsa — kutilayotgan offline sotuvlarni
            // yuboramiz va vaqti-vaqti bilan katalogni yangilaymiz.
            _syncTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
            _syncTimer.Tick += async (_, _) => await SyncTickAsync();
            _syncTimer.Start();
        }

        private void CashierWindow_Closed(object? sender, EventArgs e)
        {
            ApiClient.ConnectivityChanged -= OnConnectivityChanged;
            _syncTimer?.Stop();
        }

        // ════════════════════════════════════════════════════
        //  OFFLINE KASSA — INIT / SINXRON
        // ════════════════════════════════════════════════════

        // Oyna ochilganda: kutilayotgan offline sotuvlarni yuborib, katalogni yangilaymiz.
        private async Task InitOfflineAsync()
        {
            try
            {
                await SyncOfflineSalesAsync(showToast: false);
                await OfflineStore.RefreshCatalogAsync(); // onlayn bo'lsa kesh yangilanadi
            }
            catch { /* offline init ilovani buzmasin */ }
            RefreshConnBanner();
        }

        // Har 15 soniyada chaqiriladi.
        private async Task SyncTickAsync()
        {
            _syncTick++;
            // Onlayn bo'lsa — kutilayotgan offline sotuvlarni yuboramiz.
            await SyncOfflineSalesAsync(showToast: true);
            // Har ~60 soniyada bir marta katalogni yangilab turamiz (narx/stok yangilansin).
            if (_syncTick % 4 == 0)
                await OfflineStore.RefreshCatalogAsync();
            RefreshConnBanner();
        }

        // Kutilayotgan offline sotuvlarni serverga yuboradi (ustma-ust ishlamaydi).
        private async Task SyncOfflineSalesAsync(bool showToast)
        {
            if (_syncing) return;
            if (OfflineStore.PendingCount == 0) return;
            _syncing = true;
            try
            {
                var (synced, failed) = await OfflineStore.PushPendingAsync();
                RefreshConnBanner();

                if (showToast && synced > 0 && PanelScan.Visibility == Visibility.Visible)
                    ShowScanStatus($"✅  {synced} ta offline sotuv serverga yuborildi.", true);

                if (failed > 0 && PanelScan.Visibility == Visibility.Visible)
                    ShowScanStatus($"⚠️  {failed} ta offline sotuvni yuborib bo'lmadi (admin tekshirsin).", false);
            }
            catch { /* keyingi tick'da qayta urinadi */ }
            finally { _syncing = false; }
        }

        // ApiClient'dan aloqa holati o'zgarganda (boshqa thread'dan ham) chaqirilishi
        // mumkin — shuning uchun UI'ni Dispatcher orqali yangilaymiz.
        private void OnConnectivityChanged(bool online)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(() => OnConnectivityChanged(online)));
                return;
            }
            RefreshConnBanner();
            // Aloqa endi tiklandi — kutilayotgan offline sotuvlarni darhol yuboramiz
            // va katalogni yangilaymiz.
            if (online) _ = OnBackOnlineAsync();
        }

        private async Task OnBackOnlineAsync()
        {
            await SyncOfflineSalesAsync(showToast: true);
            await OfflineStore.RefreshCatalogAsync();
            RefreshConnBanner();
        }

        // Aloqa holati + kutilayotgan offline sotuvlar soniga qarab bannerni yangilaydi.
        private void RefreshConnBanner()
        {
            if (BannerOffline == null) return;

            bool online = ApiClient.IsOnline;
            int pending = OfflineStore.PendingCount;

            if (!online)
            {
                if (TxtOfflineTitle != null) TxtOfflineTitle.Text = "Server bilan aloqa yo'q — offline rejim";
                if (TxtOfflineSub != null)
                    TxtOfflineSub.Text = pending > 0
                        ? $"Ish davom etyapti. {pending} ta amal saqlandi — server qaytganda avtomatik yuboriladi."
                        : "Barcha amallar offline davom etyapti. Aloqa tiklanishi bilan avtomatik sinxronlanadi.";
                BannerOffline.Visibility = Visibility.Visible;
            }
            else if (pending > 0)
            {
                if (TxtOfflineTitle != null) TxtOfflineTitle.Text = "Offline amallar yuborilmoqda...";
                if (TxtOfflineSub != null) TxtOfflineSub.Text = $"{pending} ta amal serverga sinxronlanmoqda.";
                BannerOffline.Visibility = Visibility.Visible;
            }
            else
            {
                BannerOffline.Visibility = Visibility.Collapsed;
            }
        }

        // ════════════════════════════════════════════════════
        //  VIEW SWITCHING
        // ════════════════════════════════════════════════════
        private void BtnViewPos_Click(object sender, RoutedEventArgs e)
        {
            PanelPos.Visibility = Visibility.Visible;
            PanelHistory.Visibility = Visibility.Collapsed;
            PanelScan.Visibility = Visibility.Collapsed;
            BtnViewPos.Style = (Style)FindResource("ViewTabActive");
            BtnViewHistory.Style = (Style)FindResource("ViewTab");
            BtnViewScan.Style = (Style)FindResource("ViewTab");
            LoadOrders();
        }

        private void BtnViewHistory_Click(object sender, RoutedEventArgs e)
        {
            PanelPos.Visibility = Visibility.Collapsed;
            PanelHistory.Visibility = Visibility.Visible;
            PanelScan.Visibility = Visibility.Collapsed;
            BtnViewPos.Style = (Style)FindResource("ViewTab");
            BtnViewHistory.Style = (Style)FindResource("ViewTabActive");
            BtnViewScan.Style = (Style)FindResource("ViewTab");
            LoadHistory();
        }

        // ════════════════════════════════════════════════════
        //  TEZKOR SOTUV (SKANER) — kassir mahsulotni skaner qilib,
        //  naqd xaridorga to'g'ridan-to'g'ri sotadi.
        // ════════════════════════════════════════════════════
        private void BtnViewScan_Click(object sender, RoutedEventArgs e)
        {
            PanelPos.Visibility = Visibility.Collapsed;
            PanelHistory.Visibility = Visibility.Collapsed;
            PanelScan.Visibility = Visibility.Visible;
            BtnViewPos.Style = (Style)FindResource("ViewTab");
            BtnViewHistory.Style = (Style)FindResource("ViewTab");
            BtnViewScan.Style = (Style)FindResource("ViewTabActive");

            if (DgScanCart.ItemsSource == null)
                DgScanCart.ItemsSource = _scanCart;
            UpdateScanTotals();
            // Skaner darhol ishlashi uchun fokusni qidiruv maydoniga beramiz
            Dispatcher.BeginInvoke(new Action(() => TxtScanInput.Focus()),
                System.Windows.Threading.DispatcherPriority.Input);
        }

        private void TxtScanInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && !string.IsNullOrWhiteSpace(TxtScanInput.Text))
            {
                _ = ProcessScanAsync(TxtScanInput.Text.Trim());
                e.Handled = true;
            }
        }

        private void BtnScanSearch_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(TxtScanInput.Text))
                _ = ProcessScanAsync(TxtScanInput.Text.Trim());
        }

        private async Task ProcessScanAsync(string code)
        {
            TxtScanInput.Clear();
            TxtScanInput.Focus();

            // Mahsulotni shtrix-kod bo'yicha topamiz. GetDetailedAsync HTTP statusni
            // ham qaytaradi — shu orqali "server o'chiq" (status -1) ni "kod topilmadi"
            // (404) dan ajratamiz:
            //   • status -1  -> server o'chiq -> lokal katalogdan (offline) qidiramiz
            //   • 404 / null -> server javob berdi, lekin kod bazada yo'q (qo'shilmagan)
            //   • 200        -> topildi
            ProductDto? product;
            var (ok, status, fetched) = await ApiClient.GetDetailedAsync<ProductDto>(
                $"api/Products/barcode/{Uri.EscapeDataString(code)}");

            if (status == -1)
            {
                // OFFLINE — lokal (keshlangan) katalogdan topamiz
                product = OfflineStore.FindByBarcode(code);
                if (product == null)
                {
                    ShowScanStatus(OfflineStore.HasCatalog
                        ? $"❌  Offline: bu mahsulot keshda topilmadi  (kod: {code})"
                        : "⚠️  Offline: mahsulot keshi hali yuklanmagan. Bir marta serverga ulaning.", false);
                    try { System.Media.SystemSounds.Hand.Play(); } catch { }
                    return;
                }
            }
            else if (!ok || fetched == null)
            {
                // Server onlayn, lekin kod bazada yo'q — prixod qilinmagan tovar
                ShowScanStatus($"❌  Bu maxsulot qo'shilmagan  (kod: {code})", false);
                try { System.Media.SystemSounds.Hand.Play(); } catch { }
                return;
            }
            else
            {
                product = fetched;
            }

            // Savatda allaqachon shu mahsulot bormi?
            var line = _scanCart.FirstOrDefault(l => l.Product.Id == product.Id);
            int inCart = line?.Quantity ?? 0;

            if (product.TotalPieces <= inCart)
            {
                ShowScanStatus($"⚠️  '{product.Name}' — stok yetarli emas (qoldiq: {product.TotalPieces})", false);
                try { System.Media.SystemSounds.Hand.Play(); } catch { }
                return;
            }

            if (line != null)
            {
                line.Quantity += 1;
                DgScanCart.Items.Refresh();
            }
            else
            {
                _scanCart.Add(new ScanCartLine { Product = product, Quantity = 1 });
            }

            ShowScanStatus($"✅  {product.Name}  —  {product.SellPricePiece:N0} so'm (dona)", true);
            try { System.Media.SystemSounds.Asterisk.Play(); } catch { }
            UpdateScanTotals();
        }

        // ════════════════════════════════════════════════════
        //  OFFLINE SOTUVNI YAKUNLASH
        //  Server o'chiq paytida sotuvni lokal navbatga yozadi, lokal chek
        //  chiqaradi va keshdagi stokni kamaytiradi. Server qaytganda
        //  SyncOfflineSalesAsync uni avtomatik serverga yuboradi.
        // ════════════════════════════════════════════════════
        private void CompleteOfflineSale(string opId)
        {
            var soldAt = DateTime.Now;
            double total = _scanCart.Sum(l => l.Quantity * l.UnitPrice);

            // Serverga yuboriladigan AYNAN shu so'rov tanasi (Offline=true — sotuv
            // allaqachon bo'lib o'tgani uchun stok yetmasa ham server qabul qiladi).
            var body = new
            {
                CashierId = _currentUser.Id,
                PaymentType = "Cash",
                ClientOpId = opId,
                SoldAt = soldAt,
                Offline = true,
                Device = OfflineStore.MachineName(),
                Items = _scanCart.Select(l => new
                {
                    ProductId = l.Product.Id,
                    Quantity = l.Quantity,
                    Price = l.UnitPrice
                }).ToList()
            };

            OfflineStore.Enqueue(new OfflineOp
            {
                OperationId = opId,
                Kind = "QuickSell",
                Url = "api/Orders/quicksell",
                PayloadJson = Newtonsoft.Json.JsonConvert.SerializeObject(body),
                Amount = total,
                Summary = "Tezkor sotuv (naqd)"
            });

            OfflineStore.ReduceLocalStock(_scanCart.Select(l => (l.Product.Id, l.Quantity)));

            // Lokal chek (server raqamisiz) — kassir mijozga chek bera olsin.
            ShowReceipt(BuildLocalQuickSellOrder(soldAt, total), total, 0, 0, "Cash", 0);

            _scanCart.Clear();
            UpdateScanTotals();
            RefreshConnBanner();
            ShowScanStatus(
                $"💾  Offline saqlandi ({OfflineStore.PendingCount} ta kutilmoqda). Server qaytganda avtomatik yuboriladi.",
                true);
            try { System.Media.SystemSounds.Asterisk.Play(); } catch { }
            TxtScanInput.Focus();
        }

        // Offline tezkor sotuvdan chek ko'rsatish uchun vaqtinchalik OrderDto quramiz (server Id'siz).
        private OrderDto BuildLocalQuickSellOrder(DateTime soldAt, double total)
        {
            return new OrderDto
            {
                Id = 0,                       // offline — server raqami hali yo'q
                TotalSum = total,
                PaidSum = total,
                Status = "Paid",
                PaymentType = "Cash",
                CashAmount = total,
                CardAmount = 0,
                CreatedAt = soldAt,
                Cashier = _currentUser,
                Items = _scanCart.Select(l => new OrderItemDto
                {
                    ProductId = l.Product.Id,
                    Quantity = l.Quantity,
                    Price = l.UnitPrice,
                    OriginalPrice = l.UnitPrice,
                    Product = l.Product
                }).ToList()
            };
        }

        private void ShowScanStatus(string text, bool success)
        {
            TxtScanStatus.Text = text;
            TxtScanStatus.Foreground = success ? GreenText : RedText;
            bool l = ThemeManager.IsLight;
            ScanStatus.Background = success
                ? new SolidColorBrush(ThemeManager.Parse(l ? "#DCFCE7" : "#0D2A1A"))
                : new SolidColorBrush(ThemeManager.Parse(l ? "#FEE2E2" : "#2A0D0D"));
            ScanStatus.BorderBrush = success ? CashOnBorder : RedText;
            ScanStatus.Visibility = Visibility.Visible;
        }

        private void BtnScanQtyPlus_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button b || b.Tag is not ScanCartLine line) return;
            AdjustScanQty(line, +1);
        }

        private void BtnScanQtyMinus_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button b || b.Tag is not ScanCartLine line) return;
            AdjustScanQty(line, -1);
        }

        // Miqdorni o'zgartirish (tugma va klaviatura uchun umumiy)
        private void AdjustScanQty(ScanCartLine line, int delta)
        {
            if (line == null) return;
            if (delta > 0)
            {
                if (line.Quantity >= line.MaxStock)
                {
                    ShowScanStatus($"⚠️  '{line.Name}' — stok yetarli emas (qoldiq: {line.MaxStock})", false);
                    return;
                }
                line.Quantity += 1;
            }
            else
            {
                if (line.Quantity <= 1) { _scanCart.Remove(line); }
                else line.Quantity -= 1;
            }
            DgScanCart.Items.Refresh();
            UpdateScanTotals();
        }

        // Klaviaturadan +/- bilan miqdorni boshqarish (tezkor sotuv oynasi ochiq bo'lganda).
        // Tanlangan qator yo'q bo'lsa — oxirgi qo'shilgan mahsulot o'zgaradi.
        private void CashierWindow_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (PanelScan.Visibility != Visibility.Visible) return;
            if (_scanCart.Count == 0) return;

            bool plus = e.Key == Key.Add || e.Key == Key.OemPlus;
            bool minus = e.Key == Key.Subtract || e.Key == Key.OemMinus;
            if (!plus && !minus) return;

            var line = DgScanCart.SelectedItem as ScanCartLine ?? _scanCart.LastOrDefault();
            if (line == null) return;

            AdjustScanQty(line, plus ? +1 : -1);

            // O'zgargan qatorni belgilab qo'yamiz (kassir qaysi qator ekanini ko'rsin)
            if (_scanCart.Contains(line)) DgScanCart.SelectedItem = line;
            e.Handled = true;
        }

        private void BtnScanRemove_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button b && b.Tag is ScanCartLine line)
            {
                _scanCart.Remove(line);
                UpdateScanTotals();
            }
        }

        private void BtnScanClear_Click(object sender, RoutedEventArgs e)
        {
            _scanCart.Clear();
            ScanStatus.Visibility = Visibility.Collapsed;
            UpdateScanTotals();
            TxtScanInput.Focus();
        }

        private void UpdateScanTotals()
        {
            double total = _scanCart.Sum(l => l.LineTotal);
            TxtScanTotal.Text = $"{total:N0} so'm";
            BtnScanSell.IsEnabled = _scanCart.Count > 0;
            TxtScanEmpty.Visibility = _scanCart.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private async void BtnScanSell_Click(object sender, RoutedEventArgs e)
        {
            if (_scanCart.Count == 0) return;

            BtnScanSell.IsEnabled = false;

            // Har bir sotuvga YAGONA identifikator — onlayn ham, offline ham idempotentlik
            // (server bir xil opId'ni IKKI MARTA yozib qo'ymaydi). Onlayn urinish yarmida
            // aloqa uzilsa ham, offline saqlangach keyin yuborilganda sotuv ikkilanmaydi.
            string opId = Guid.NewGuid().ToString();
            BtnScanSell.Content = "⏳  Sotilmoqda...";
            try
            {
                // Aloqa bo'lmasa — darhol offline saqlaymiz (server javobini 20s kutib o'tirmaymiz).
                if (!ApiClient.IsOnline)
                {
                    CompleteOfflineSale(opId);
                    return;
                }

                var body = new
                {
                    CashierId = _currentUser.Id,
                    PaymentType = "Cash",
                    ClientOpId = opId,
                    SoldAt = DateTime.Now,
                    Offline = false,
                    Device = Environment.MachineName,
                    Items = _scanCart.Select(l => new
                    {
                        ProductId = l.Product.Id,
                        Quantity = l.Quantity,
                        Price = l.UnitPrice
                    }).ToList()
                };

                var (ok, status, respBody) = await ApiClient.PostDetailedAsync("api/Orders/quicksell", body);
                if (ok)
                {
                    var order = Newtonsoft.Json.JsonConvert.DeserializeObject<OrderDto>(respBody);
                    if (order != null)
                    {
                        double total = order.TotalSum;
                        ShowReceipt(order, total, 0, 0, "Cash", 0);
                    }
                    _scanCart.Clear();
                    UpdateScanTotals();
                    ShowScanStatus("✅  Sotuv muvaffaqiyatli yakunlandi. Keyingi mahsulotni skaner qiling.", true);
                    TxtScanInput.Focus();
                }
                else if (status < 0 || !ApiClient.IsOnline)
                {
                    // So'rov paytida aloqa uzildi — sotuvni offline saqlaymiz (YO'QOTMAYMIZ).
                    CompleteOfflineSale(opId);
                }
                else
                {
                    // Server javob berdi, lekin rad etdi (masalan stok yo'q) — sababini ko'rsatamiz.
                    string msg = string.IsNullOrWhiteSpace(respBody) ? "Sotuvda xatolik." : respBody;
                    MessageBox.Show(msg, "Xato", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Server xatosi: {ex.Message}", "Xato",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnScanSell.Content = "💵  SOTISH (NAQD)";
                BtnScanSell.IsEnabled = _scanCart.Count > 0;
            }
        }

        // ════════════════════════════════════════════════════
        //  PENDING ORDERS
        // ════════════════════════════════════════════════════
        private async void LoadOrders()
        {
            // Ustma-ust ishlamasin (timer 3 soniyada bir marta, lekin server sekin
            // javob bersa avvalgisi tugamasdan keyingisi boshlanib ketmasin).
            if (_ordersLoading) return;
            _ordersLoading = true;
            try
            {
                int? keepId = _selectedOrder?.Id;

                // Qisqa timeout bilan so'raymiz — server uxlab qolsa tez "offline" deb biladi.
                var (ok, fetched) = await ApiClient.TryGetAsync<List<OrderDto>>("api/Orders/pending");

                List<OrderDto> orders;
                if (ok)
                {
                    orders = fetched ?? new List<OrderDto>();
                    OfflineStore.SavePendingOrders(orders);   // offline uchun keshga saqlaymiz
                }
                else
                {
                    // OFFLINE — oxirgi keshlangan kutilayotgan buyurtmalarni ko'rsatamiz, shunda
                    // kassir ularga offline TO'LOV/CHEGIRMA qila oladi. Hech narsa o'chmaydi.
                    orders = OfflineStore.PendingOrders;
                }

                RefreshConnBanner();

                // ── O'zgarishni aniqlash ──
                var currentIds = orders.Select(o => o.Id).ToHashSet();
                bool setChanged = !currentIds.SetEquals(_knownOrderIds);

                // Yangi buyurtma kelganini aniqlash (ovoz + bildirishnoma)
                if (_initialOrdersLoaded && setChanged)
                {
                    int newCount = orders.Count(o => !_knownOrderIds.Contains(o.Id));
                    if (newCount > 0)
                        NotifyNewOrders(newCount);
                }

                // Faqat o'zgarish bo'lsa ro'yxatni qayta chizamiz (bekorga miltillamasligi uchun)
                if (!_initialOrdersLoaded || setChanged)
                {
                    // Handler o'chirilgan holatda tanlovni tiklaymiz — shunda to'lov maydoni
                    // (kassir kiritayotgan summa) qayta yuklanmaydi/o'chmaydi.
                    LbOrders.SelectionChanged -= LbOrders_SelectionChanged;
                    LbOrders.ItemsSource = orders;

                    if (keepId != null)
                    {
                        var again = orders.FirstOrDefault(o => o.Id == keepId);
                        if (again != null)
                        {
                            LbOrders.SelectedItem = again;   // ShowDetail chaqirilmaydi (handler o'chiq)
                        }
                        else
                        {
                            // Tanlangan buyurtma to'langan/yo'qolgan — bo'sh holatga o'tamiz
                            _selectedOrder = null;
                            ShowEmpty();
                        }
                    }

                    LbOrders.SelectionChanged += LbOrders_SelectionChanged;

                    TxtOrdersCount.Text = orders.Count.ToString();
                    TxtNoOrders.Visibility = orders.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                }

                _knownOrderIds = currentIds;
                _initialOrdersLoaded = true;
            }
            finally
            {
                _ordersLoading = false;
            }
        }

        // Yangi buyurtma kelganda ovoz chiqarib, ekranda bildirishnoma ko'rsatamiz
        private void NotifyNewOrders(int count)
        {
            try { System.Media.SystemSounds.Exclamation.Play(); } catch { /* ovoz qurilmasi bo'lmasligi mumkin */ }

            TxtBannerSub.Text = count == 1
                ? "Sotuvchidan 1 ta yangi buyurtma qabul qilindi"
                : $"Sotuvchidan {count} ta yangi buyurtma qabul qilindi";

            ShowBanner();
        }

        private void ShowBanner()
        {
            BannerNewOrder.Visibility = Visibility.Visible;
            BannerNewOrder.BeginAnimation(OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(250)));

            _bannerTimer?.Stop();
            _bannerTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
            _bannerTimer.Tick += (_, _) =>
            {
                _bannerTimer!.Stop();
                var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(400));
                fadeOut.Completed += (_, _) => BannerNewOrder.Visibility = Visibility.Collapsed;
                BannerNewOrder.BeginAnimation(OpacityProperty, fadeOut);
            };
            _bannerTimer.Start();
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e) => LoadOrders();

        private void LbOrders_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LbOrders.SelectedItem is not OrderDto order)
            {
                ShowEmpty();
                return;
            }
            _selectedOrder = order;
            ShowDetail(order);
        }

        private void ShowEmpty()
        {
            PanelEmpty.Visibility = Visibility.Visible;
            PanelDetail.Visibility = Visibility.Collapsed;
            PanelItems.Visibility = Visibility.Collapsed;
            PanelPayment.Visibility = Visibility.Collapsed;
        }

        private void ShowDetail(OrderDto order)
        {
            PanelEmpty.Visibility = Visibility.Collapsed;
            PanelDetail.Visibility = Visibility.Visible;
            PanelItems.Visibility = Visibility.Visible;
            PanelPayment.Visibility = Visibility.Visible;

            TxtDetailId.Text = $"BUYURTMA #{order.Id}";
            TxtDetailClient.Text = order.ClientName;
            TxtDetailSeller.Text = order.SellerName;
            TxtDetailDate.Text = order.CreatedAt.ToString("dd.MM.yyyy  HH:mm");
            TxtDetailTotal.Text = $"{order.TotalSum:N0} so'm";

            // Mijozning oldingi qarzi
            if (order.Client != null && order.Client.DebtBalance > 0.5)
            {
                PanelClientDebt.Visibility = Visibility.Visible;
                TxtDetailClientDebt.Text = $"{order.Client.DebtBalance:N0} so'm";
            }
            else PanelClientDebt.Visibility = Visibility.Collapsed;

            // "Qarz / tarix" tugmasi faqat ro'yxatdagi mijoz bo'lsa ko'rinadi
            BtnClientHistory.Visibility = order.Client != null ? Visibility.Visible : Visibility.Collapsed;

            DgOrderItems.ItemsSource = order.Items;

            // To'lov maydonini standart holatga keltiramiz
            TxtPaidAmount.Text = order.TotalSum.ToString("F0", CultureInfo.InvariantCulture);
            ResetPaymentType();
            UpdateChange();
        }

        // ════════════════════════════════════════════════════
        //  PAYMENT TYPE
        // ════════════════════════════════════════════════════
        private void ResetPaymentType()
        {
            _paymentType = null;
            BdrCash.Background = DefaultCardBg; BdrCash.BorderBrush = DefaultBorder;
            BdrCard.Background = DefaultCardBg; BdrCard.BorderBrush = DefaultBorder;
            BdrMixed.Background = DefaultCardBg; BdrMixed.BorderBrush = DefaultBorder;
            PanelMixed.Visibility = Visibility.Collapsed;
            TxtPaidAmount.IsReadOnly = false;
            TxtPayHint.Visibility = Visibility.Visible;
            UpdatePayState();
        }

        private void SelectCash(object sender, MouseButtonEventArgs e)
        {
            _paymentType = "Cash";
            BdrCash.Background = CashOnBg; BdrCash.BorderBrush = CashOnBorder;
            BdrCard.Background = DefaultCardBg; BdrCard.BorderBrush = DefaultBorder;
            BdrMixed.Background = DefaultCardBg; BdrMixed.BorderBrush = DefaultBorder;
            PanelMixed.Visibility = Visibility.Collapsed;
            TxtPaidAmount.IsReadOnly = false;
            TxtPayHint.Visibility = Visibility.Collapsed;
            UpdatePayState();
        }

        private void SelectCard(object sender, MouseButtonEventArgs e)
        {
            _paymentType = "Card";
            BdrCard.Background = CardOnBg; BdrCard.BorderBrush = CardOnBorder;
            BdrCash.Background = DefaultCardBg; BdrCash.BorderBrush = DefaultBorder;
            BdrMixed.Background = DefaultCardBg; BdrMixed.BorderBrush = DefaultBorder;
            PanelMixed.Visibility = Visibility.Collapsed;
            TxtPaidAmount.IsReadOnly = false;
            TxtPayHint.Visibility = Visibility.Collapsed;
            UpdatePayState();
        }

        // ── ARALASH TO'LOV (naqd + plastik) ──────────────────────
        private void SelectMixed(object sender, MouseButtonEventArgs e)
        {
            _paymentType = "Mixed";
            BdrMixed.Background = MixedOnBg; BdrMixed.BorderBrush = MixedOnBorder;
            BdrCash.Background = DefaultCardBg; BdrCash.BorderBrush = DefaultBorder;
            BdrCard.Background = DefaultCardBg; BdrCard.BorderBrush = DefaultBorder;
            TxtPayHint.Visibility = Visibility.Collapsed;
            PanelMixed.Visibility = Visibility.Visible;

            // Aralashda jami summa naqd+plastikka teng bo'ladi (qarz/qaytim yo'q),
            // shuning uchun umumiy "qabul qilingan" maydonini faqat ko'rsatish uchun
            // ishlatamiz (tahrirlab bo'lmaydi).
            TxtPaidAmount.IsReadOnly = true;

            double total = _selectedOrder?.TotalSum ?? 0;
            _mixUpdating = true;
            TxtMixCash.Text = SpaceFormat(total);  // standart: hammasi naqd
            TxtMixCard.Text = "0";
            _mixUpdating = false;
            SyncMixedToPaid();
        }

        private void TxtMixCash_Changed(object sender, TextChangedEventArgs e)
        {
            if (_mixUpdating) return;
            _mixUpdating = true;
            FormatBoxWithSpaces(TxtMixCash);
            double total = _selectedOrder?.TotalSum ?? 0;
            double cash = ParseBox(TxtMixCash);
            if (cash > total) { cash = total; TxtMixCash.Text = SpaceFormat(cash); } // jamidan oshmasin
            double card = Math.Max(0, Math.Round(total - cash)); // ikkinchisi avtomatik to'ladi
            TxtMixCard.Text = SpaceFormat(card);
            _mixUpdating = false;
            SyncMixedToPaid();
        }

        private void TxtMixCard_Changed(object sender, TextChangedEventArgs e)
        {
            if (_mixUpdating) return;
            _mixUpdating = true;
            FormatBoxWithSpaces(TxtMixCard);
            double total = _selectedOrder?.TotalSum ?? 0;
            double card = ParseBox(TxtMixCard);
            if (card > total) { card = total; TxtMixCard.Text = SpaceFormat(card); } // jamidan oshmasin
            double cash = Math.Max(0, Math.Round(total - card));
            TxtMixCash.Text = SpaceFormat(cash);
            _mixUpdating = false;
            SyncMixedToPaid();
        }

        // Aralash maydonlardagi yig'indini umumiy "qabul qilingan" maydoniga ko'chiradi
        private void SyncMixedToPaid()
        {
            double cash = ParseBox(TxtMixCash);
            double card = ParseBox(TxtMixCard);
            _formattingAmount = true;
            TxtPaidAmount.Text = SpaceFormat(cash + card);
            _formattingAmount = false;
            UpdateChange();
            UpdatePayState();
        }

        private static double ParseBox(TextBox b)
        {
            var raw = (b.Text ?? "").Replace(" ", "").Replace(",", "");
            return double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out double v) ? v : 0;
        }

        private static string SpaceFormat(double val) =>
            val.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", " ");

        // Matn maydonidagi raqamni minglik bo'shliqlar bilan formatlaydi (kursorni saqlab)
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

        // ════════════════════════════════════════════════════
        //  AMOUNT / CHANGE
        // ════════════════════════════════════════════════════
        private void BtnExact_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedOrder == null || _paymentType == "Mixed") return;
            TxtPaidAmount.Text = _selectedOrder.TotalSum.ToString("F0", CultureInfo.InvariantCulture);
        }

        private void BtnQuickAdd_Click(object sender, RoutedEventArgs e)
        {
            if (_paymentType == "Mixed") return;
            if (sender is not Button b || b.Tag is not string tag) return;
            if (!double.TryParse(tag, NumberStyles.Any, CultureInfo.InvariantCulture, out double add)) return;
            double cur = ParseAmount();
            TxtPaidAmount.Text = (cur + add).ToString("F0", CultureInfo.InvariantCulture);
        }

        private double ParseAmount()
        {
            // Foydalanuvchi probel yoki vergul bilan kiritishi mumkin
            var raw = (TxtPaidAmount.Text ?? "").Replace(" ", "").Replace(",", "");
            return double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out double v) ? v : 0;
        }

        private void TxtPaidAmount_Changed(object sender, TextChangedEventArgs e)
        {
            // Raqamni avtomatik bo'shliq bilan ajratib ko'rsatamiz (1000000 -> 1 000 000)
            if (!_formattingAmount)
            {
                _formattingAmount = true;
                FormatPaidAmount();
                _formattingAmount = false;
            }
            UpdateChange();
            UpdatePayState();
        }

        // To'lov maydonidagi raqamni minglik bo'shliqlar bilan formatlaydi
        // va kursor (caret) o'rnini iloji boricha saqlab qoladi.
        private void FormatPaidAmount()
        {
            string raw = TxtPaidAmount.Text ?? "";
            string digits = new string(raw.Where(char.IsDigit).ToArray());

            if (digits.Length == 0)
            {
                if (raw.Length != 0) TxtPaidAmount.Text = "";
                return;
            }

            if (!double.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out double val))
                return;

            // "#,0" -> 1,200,000  so'ng vergulni bo'shliqqa almashtiramiz -> 1 200 000
            string formatted = val.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", " ");
            if (formatted == raw) return;

            // Kursordan oldingi raqamlar sonini eslab qolamiz
            int caret = TxtPaidAmount.CaretIndex;
            int digitsBeforeCaret = raw.Take(Math.Min(caret, raw.Length)).Count(char.IsDigit);

            TxtPaidAmount.Text = formatted;

            // Kursorni xuddi shu sondagi raqamdan keyin qo'yamiz
            int newCaret = 0, seen = 0;
            while (newCaret < formatted.Length && seen < digitsBeforeCaret)
            {
                if (char.IsDigit(formatted[newCaret])) seen++;
                newCaret++;
            }
            TxtPaidAmount.CaretIndex = newCaret;
        }

        private void UpdateChange()
        {
            if (_selectedOrder == null) return;
            double received = ParseAmount();
            double total = _selectedOrder.TotalSum;
            double clientDebt = _selectedOrder.Client?.DebtBalance ?? 0;

            // Qabul qilingan puldan: avval joriy buyurtma yopiladi, ortig'i (agar
            // mijozda eski qarz bo'lsa) eski qarzni kamaytiradi, undan ortig'i — qaytim.
            double orderDebt = received < total ? total - received : 0;
            double leftover = received > total ? received - total : 0;
            double oldDebtPaid = Math.Min(leftover, clientDebt);
            double change = leftover - oldDebtPaid;

            TxtChange.Text = $"+{change:N0} so'm";
            TxtChange.Foreground = GreenText;

            if (oldDebtPaid > 0.5)
            {
                RowOldDebtPaid.Visibility = Visibility.Visible;
                TxtOldDebtPaid.Text = $"{oldDebtPaid:N0} so'm";
            }
            else
            {
                RowOldDebtPaid.Visibility = Visibility.Collapsed;
            }

            TxtDebt.Text = $"{orderDebt:N0} so'm";
            TxtDebt.Foreground = orderDebt > 0 ? RedText : MutedText;
        }

        private void UpdatePayState()
        {
            // To'lov tugmasi: buyurtma tanlangan va to'lov turi belgilangan bo'lsa yetarli.
            // Summa 0 bo'lsa ham ruxsat — bu "to'liq qarzga sotish" deganidir
            // (qarz mijozga yoziladi). Mijoz yo'qligi BtnPay_Click'da tekshiriladi.
            bool ok = _selectedOrder != null && _paymentType != null;
            BtnPay.IsEnabled = ok;
        }

        // ════════════════════════════════════════════════════
        //  PAY + RECEIPT
        // ════════════════════════════════════════════════════
        private async void BtnPay_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedOrder == null || _paymentType == null) return;

            double received = ParseAmount();
            double total = _selectedOrder.TotalSum;
            double clientDebt = _selectedOrder.Client?.DebtBalance ?? 0;

            // Pulni taqsimlash:
            //  • orderPortion — joriy buyurtmaga ketadigan qism
            //  • orderDebt    — joriy buyurtmadan qolgan qarz (mijoz qarziga yoziladi)
            //  • oldDebtPaid  — ortiqcha puldan eski qarzga o'tkaziladigan summa
            //  • change       — undan ham ortig'i (qaytim)
            double orderDebt = received < total ? total - received : 0;
            double leftover = received > total ? received - total : 0;
            double oldDebtPaid = Math.Min(leftover, clientDebt);
            double change = leftover - oldDebtPaid;

            // Qarz (shu jumladan 0 to'lov) faqat ro'yxatdagi mijozga yozilishi mumkin.
            if (orderDebt > 0 && _selectedOrder.Client == null)
            {
                MessageBox.Show("Qarzga sotish faqat ro'yxatdagi mijozga mumkin.\n" +
                                "Naqd xaridor uchun to'liq summani kiriting.",
                    "Diqqat", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (orderDebt > 0)
            {
                var confirm = MessageBox.Show(
                    (received <= 0 ? "To'liq qarzga sotish!\n\n" : "Qisman to'lov!\n\n") +
                    $"Jami: {total:N0} so'm\nQabul qilindi: {received:N0} so'm\n" +
                    $"Mijoz qarziga yoziladi: {orderDebt:N0} so'm\n\nDavom etilsinmi?",
                    "Qarzga sotish", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (confirm != MessageBoxResult.Yes) return;
            }
            else if (oldDebtPaid > 0.5)
            {
                var confirm = MessageBox.Show(
                    $"Joriy xarid: {total:N0} so'm\n" +
                    $"Qabul qilingan: {received:N0} so'm\n\n" +
                    $"Ortiqcha {oldDebtPaid:N0} so'm mijozning eski qarzidan ayriladi.\n" +
                    (change > 0.5 ? $"Qaytim: {change:N0} so'm\n" : "") +
                    $"\nEski qarz: {clientDebt:N0} → {Math.Max(0, clientDebt - oldDebtPaid):N0} so'm\n\nTasdiqlaysizmi?",
                    "Eski qarzga to'lov", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (confirm != MessageBoxResult.Yes) return;
            }

            // Serverga: buyurtmaga ketadigan qism (ortiqcha pul qaytim/qarz emas)
            double paidToServer = Math.Min(received, total);

            // Har bir to'lovga YAGONA identifikator — onlayn/offline idempotentlik uchun
            // (server bir xil opId'ni IKKI MARTA qo'llamaydi).
            string payOpId = Guid.NewGuid().ToString();

            // Aralash to'lovda naqd/plastik qismlarini ham yuboramiz
            double cashSend = 0, cardSend = 0;
            if (_paymentType == "Mixed")
            {
                cashSend = ParseBox(TxtMixCash);
                cardSend = ParseBox(TxtMixCard);
                // Chekda ko'rinishi uchun joriy buyurtmaga ham yozib qo'yamiz
                _selectedOrder.CashAmount = cashSend;
                _selectedOrder.CardAmount = cardSend;
            }

            BtnPay.IsEnabled = false;
            BtnPay.Content = "⏳   Qayta ishlanmoqda...";

            try
            {
                // Offline bo'lsa — darhol lokal navbatga (server javobini 20s kutmaymiz).
                if (!ApiClient.IsOnline)
                {
                    CompleteOfflinePay(payOpId, paidToServer, oldDebtPaid, cashSend, cardSend,
                                       received, change, orderDebt);
                    return;
                }

                var result = await ApiClient.PostAsync<OrderDto>(
                    $"api/Orders/{_selectedOrder.Id}/pay",
                    new
                    {
                        PaidSum = paidToServer,
                        PaymentType = _paymentType,
                        CashierId = _currentUser.Id,
                        DebtPaymentSum = oldDebtPaid,
                        CashAmount = cashSend,
                        CardAmount = cardSend,
                        ClientOpId = payOpId,
                        OccurredAt = DateTime.Now,
                        Device = OfflineStore.MachineName()
                    });

                if (result != null)
                {
                    double clientPrevDebt = _selectedOrder.Client?.DebtBalance ?? 0;

                    // Chekni ko'rsatish / chop etish
                    ShowReceipt(_selectedOrder, received, change, orderDebt, _paymentType,
                                clientPrevDebt, oldDebtPaid);

                    _selectedOrder = null;
                    ShowEmpty();
                    LoadOrders();
                }
                else if (!ApiClient.IsOnline)
                {
                    // So'rov paytida aloqa uzildi — to'lovni offline saqlaymiz (YO'QOTMAYMIZ).
                    CompleteOfflinePay(payOpId, paidToServer, oldDebtPaid, cashSend, cardSend,
                                       received, change, orderDebt);
                }
                else
                {
                    MessageBox.Show(
                        ApiClient.IsOnline
                            ? "Xatolik yuz berdi!"
                            : "Server bilan aloqa yo'q. To'lov saqlanmadi.\n\nServer kompyuteri yoniqligini va tarmoq ulanishini tekshiring, so'ng qayta urinib ko'ring.",
                        ApiClient.IsOnline ? "Xato" : "Aloqa yo'q",
                        MessageBoxButton.OK,
                        ApiClient.IsOnline ? MessageBoxImage.Error : MessageBoxImage.Warning);
                }
            }
            catch (Exception)
            {
                // Kutilmagan xato — to'lovni offline saqlaymiz (idempotentlik himoyalaydi).
                CompleteOfflinePay(payOpId, paidToServer, oldDebtPaid, cashSend, cardSend,
                                   received, change, orderDebt);
            }
            finally
            {
                BtnPay.IsEnabled = true;
                BtnPay.Content = "🧾   CHEK CHIQARISH VA TO'LOV";
            }
        }

        // Offline TO'LOV — buyurtmaga to'lovni lokal navbatga yozadi, chekni ko'rsatadi,
        // keshdagi stokni kamaytiradi va kutilayotgan ro'yxatdan olib tashlaydi. Server
        // qaytganda PushPendingAsync uni avtomatik yuboradi (idempotent — ikkilanmaydi).
        private void CompleteOfflinePay(string opId, double paidToServer, double oldDebtPaid,
                                        double cashSend, double cardSend, double received,
                                        double change, double orderDebt)
        {
            if (_selectedOrder == null || _paymentType == null) return;
            int orderId = _selectedOrder.Id;

            var body = new
            {
                PaidSum = paidToServer,
                PaymentType = _paymentType,
                CashierId = _currentUser.Id,
                DebtPaymentSum = oldDebtPaid,
                CashAmount = cashSend,
                CardAmount = cardSend,
                ClientOpId = opId,
                OccurredAt = DateTime.Now,
                Device = OfflineStore.MachineName()
            };

            OfflineStore.Enqueue(new OfflineOp
            {
                OperationId = opId,
                Kind = "Pay",
                Url = $"api/Orders/{orderId}/pay",
                PayloadJson = Newtonsoft.Json.JsonConvert.SerializeObject(body),
                Amount = paidToServer,
                Summary = $"Buyurtma #{orderId} to'lovi"
            });

            // To'lov stokni kamaytiradi (kutilayotgan buyurtma stoki to'lov paytida kamayadi).
            if (_selectedOrder.Items != null)
                OfflineStore.ReduceLocalStock(_selectedOrder.Items.Select(i => (i.ProductId, i.Quantity)));

            double clientPrevDebt = _selectedOrder.Client?.DebtBalance ?? 0;

            // Chekni ko'rsatish / chop etish (offline ham mijozga chek beriladi).
            ShowReceipt(_selectedOrder, received, change, orderDebt, _paymentType, clientPrevDebt, oldDebtPaid);

            // Endi to'langan — keshdagi kutilayotgan ro'yxatdan olib tashlaymiz.
            OfflineStore.RemovePendingOrderLocal(orderId);

            _selectedOrder = null;
            ShowEmpty();
            RefreshConnBanner();
            LoadOrders();
        }

        // Mijoz qarz/tarix oynasini ochish (kassir mijozga tushuntirib beradi)
        private void BtnClientHistory_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedOrder?.Client == null)
            {
                MessageBox.Show("Bu buyurtma naqd xaridorga tegishli (mijoz tanlanmagan).",
                    "Diqqat", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            new ClientHistoryDialog(_selectedOrder.Client) { Owner = this }.ShowDialog();
        }

        // ════════════════════════════════════════════════════
        //  CHEGIRMA (SKIDKA)
        //  Kassir tanlangan (kutilayotgan) buyurtmaga chegirma beradi.
        //  Dialog mahsulotlarni dona/blok narxi bilan ko'rsatadi; kassir yangi
        //  narxni kiritadi. Saqlangach serverga yuboriladi — narxlar va umumiy
        //  summa yangilanadi, chekda ham chegirma ko'rinadi.
        // ════════════════════════════════════════════════════
        private async void BtnDiscount_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedOrder == null)
            {
                MessageBox.Show("Avval chap tomondan buyurtmani tanlang.",
                    "Diqqat", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dlg = new DiscountDialog(_selectedOrder) { Owner = this };
            bool? res = dlg.ShowDialog();
            if (res != true || dlg.Result.Count == 0) return;

            var items = dlg.Result
                .Select(r => new { ItemId = r.ItemId, NewPrice = r.NewPrice })
                .ToList();

            // Har bir chegirmaga YAGONA identifikator — onlayn/offline idempotentlik uchun.
            string discOpId = Guid.NewGuid().ToString();

            BtnDiscount.IsEnabled = false;
            try
            {
                // Offline bo'lsa — chegirmani lokal qo'llaymiz va navbatga yozamiz.
                if (!ApiClient.IsOnline)
                {
                    CompleteOfflineDiscount(discOpId, dlg.Result);
                    return;
                }

                var updated = await ApiClient.PostAsync<OrderDto>(
                    $"api/Orders/{_selectedOrder.Id}/discount",
                    new { Items = items, ClientOpId = discOpId });

                if (updated != null)
                {
                    _selectedOrder = updated;
                    OfflineStore.UpsertPendingOrderLocal(updated);
                    ShowDetail(updated);   // narxlar va JAMI yangilanadi
                    LoadOrders();          // ro'yxatdagi karta summasi ham yangilanadi
                }
                else if (!ApiClient.IsOnline)
                {
                    // So'rov paytida aloqa uzildi — chegirmani offline qo'llaymiz (YO'QOTMAYMIZ).
                    CompleteOfflineDiscount(discOpId, dlg.Result);
                }
                else
                {
                    MessageBox.Show(
                        "Chegirmani saqlashda xatolik. Server eski versiyada bo'lishi mumkin.",
                        "Xato", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Server xatosi: {ex.Message}", "Xato",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnDiscount.IsEnabled = true;
            }
        }

        // Offline CHEGIRMA — narxlarni lokal qo'llaydi (server bilan bir xil mantiq),
        // navbatga yozadi va keshdagi kutilayotgan buyurtmani yangilaydi. Server
        // qaytganda PushPendingAsync uni avtomatik yuboradi (idempotent).
        private void CompleteOfflineDiscount(string opId, List<DiscountResultItem> result)
        {
            if (_selectedOrder == null) return;
            int orderId = _selectedOrder.Id;

            var items = result.Select(r => new { ItemId = r.ItemId, NewPrice = r.NewPrice }).ToList();
            var body = new { Items = items, ClientOpId = opId };

            OfflineStore.Enqueue(new OfflineOp
            {
                OperationId = opId,
                Kind = "Discount",
                Url = $"api/Orders/{orderId}/discount",
                PayloadJson = Newtonsoft.Json.JsonConvert.SerializeObject(body),
                Amount = 0,
                Summary = $"Buyurtma #{orderId} chegirmasi"
            });

            // Lokal: narxlarni va JAMI ni serverdagi mantiq bilan bir xil yangilaymiz.
            if (_selectedOrder.Items != null)
            {
                foreach (var r in result)
                {
                    var it = _selectedOrder.Items.FirstOrDefault(i => i.Id == r.ItemId);
                    if (it == null) continue;
                    if (it.OriginalPrice < 0.5) it.OriginalPrice = it.Price;
                    double np = Math.Round(r.NewPrice);
                    if (np < 0) np = 0;
                    if (np > it.OriginalPrice) np = it.OriginalPrice;
                    it.Price = np;
                }
                _selectedOrder.TotalSum = Math.Round(_selectedOrder.Items.Sum(i => i.Price * i.Quantity));
            }

            OfflineStore.UpsertPendingOrderLocal(_selectedOrder);
            ShowDetail(_selectedOrder);
            RefreshConnBanner();
        }

        // ════════════════════════════════════════════════════
        //  RECEIPT (preview + print)
        // ════════════════════════════════════════════════════
        private void ShowReceipt(OrderDto order, double paid, double change, double debt,
                                 string payType, double clientPrevDebt, double oldDebtPaid = 0)
        {
            var preview = new Window
            {
                Title = order.Id > 0 ? $"Chek #{order.Id}" : "Chek (offline)",
                Width = 380,
                Height = 640,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize,
                Background = new SolidColorBrush(Color.FromRgb(0x0B, 0x11, 0x20))
            };

            var root = new DockPanel { Margin = new Thickness(16) };

            // Tugmalar paneli (pastda)
            var btnPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 14, 0, 0)
            };
            DockPanel.SetDock(btnPanel, Dock.Bottom);

            var btnPrint = new Button
            {
                Content = "🖨  Chop etish",
                Width = 150,
                Height = 42,
                Margin = new Thickness(0, 0, 10, 0),
                Cursor = Cursors.Hand,
                Background = new SolidColorBrush(Color.FromRgb(0x1D, 0x4E, 0xD8)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                FontWeight = FontWeights.SemiBold
            };
            btnPrint.Click += (_, _) => PrintReceipt(order, paid, change, debt, payType, clientPrevDebt, oldDebtPaid);

            var btnClose = new Button
            {
                Content = "Yopish",
                Width = 110,
                Height = 42,
                Cursor = Cursors.Hand,
                Background = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0)
            };
            btnClose.Click += (_, _) => preview.Close();

            btnPanel.Children.Add(btnPrint);
            btnPanel.Children.Add(btnClose);
            root.Children.Add(btnPanel);

            // Chek (oq qog'oz) - scroll bilan
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            scroll.Content = BuildReceiptVisual(order, paid, change, debt, payType, clientPrevDebt, oldDebtPaid);
            root.Children.Add(scroll);

            preview.Content = root;
            preview.ShowDialog();
        }

        private void PrintReceipt(OrderDto order, double paid, double change, double debt,
                                  string payType, double clientPrevDebt, double oldDebtPaid = 0)
        {
            var dlg = new PrintDialog();
            if (dlg.ShowDialog() != true) return;

            // Chop etish uchun alohida (yangi) vizual yaratamiz
            var receipt = BuildReceiptVisual(order, paid, change, debt, payType, clientPrevDebt, oldDebtPaid);
            receipt.Margin = new Thickness(0);
            receipt.Width = Math.Min(300, dlg.PrintableAreaWidth);

            receipt.Measure(new Size(receipt.Width, double.PositiveInfinity));
            receipt.Arrange(new Rect(new Point(0, 0), receipt.DesiredSize));
            receipt.UpdateLayout();

            dlg.PrintVisual(receipt, order.Id > 0 ? $"Chek #{order.Id}" : "Chek (offline)");
        }

        // Oq qog'ozli chek vizuali (har chaqiruvda yangi yaratiladi)
        private FrameworkElement BuildReceiptVisual(OrderDto order, double paid, double change,
                                                    double debt, string payType, double clientPrevDebt,
                                                    double oldDebtPaid = 0)
        {
            var black = Brushes.Black;
            var gray = new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55));

            var paper = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(18),
                Width = 300,
                SnapsToDevicePixels = true
            };

            var sp = new StackPanel();

            void Center(string text, double size, FontWeight w, Brush? c = null)
            {
                sp.Children.Add(new TextBlock
                {
                    Text = text,
                    FontSize = size,
                    FontWeight = w,
                    Foreground = c ?? black,
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    FontFamily = new FontFamily("Consolas")
                });
            }

            void Dashed()
            {
                sp.Children.Add(new TextBlock
                {
                    Text = new string('-', 36),
                    Foreground = gray,
                    FontFamily = new FontFamily("Consolas"),
                    FontSize = 11,
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(0, 4, 0, 4)
                });
            }

            void Row(string left, string right, bool bold = false, Brush? c = null)
            {
                var g = new Grid { Margin = new Thickness(0, 1, 0, 1) };
                g.ColumnDefinitions.Add(new ColumnDefinition());
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var l = new TextBlock
                {
                    Text = left,
                    FontSize = 12,
                    Foreground = c ?? black,
                    FontFamily = new FontFamily("Consolas"),
                    FontWeight = bold ? FontWeights.Bold : FontWeights.Normal
                };
                var r = new TextBlock
                {
                    Text = right,
                    FontSize = 12,
                    Foreground = c ?? black,
                    FontFamily = new FontFamily("Consolas"),
                    TextAlignment = TextAlignment.Right,
                    FontWeight = bold ? FontWeights.Bold : FontWeights.Normal
                };
                Grid.SetColumn(r, 1);
                g.Children.Add(l); g.Children.Add(r);
                sp.Children.Add(g);
            }

            Center("JESKO SAVDO", 20, FontWeights.Black);
            Center("Savdo cheki", 11, FontWeights.Normal, gray);
            Dashed();

            Row("Chek #:", order.Id > 0 ? order.Id.ToString() : "OFFLINE", true);
            Row("Sana:", DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
            Row("Kassir:", _currentUser.FullName);
            Row("Sotuvchi:", order.SellerName);
            Row("Mijoz:", order.ClientName);
            Dashed();

            // Mahsulotlar
            Center("MAHSULOTLAR", 11, FontWeights.Bold, gray);
            foreach (var it in order.Items)
            {
                var name = it.Product?.Name ?? $"#{it.ProductId}";
                sp.Children.Add(new TextBlock
                {
                    Text = name,
                    FontSize = 12,
                    Foreground = black,
                    FontFamily = new FontFamily("Consolas"),
                    FontWeight = FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 3, 0, 0)
                });
                // Chegirma berilgan bo'lsa — asl narx → yangi narx (foiz bilan)
                if (it.HasDiscount)
                {
                    Row($"  asl: {it.EffectiveOriginalPrice:N0}",
                        $"−{it.DiscountPercent:0.#}%", false, gray);
                }
                Row($"  {it.Quantity} x {it.Price:N0}", $"{it.Total:N0}");
            }
            Dashed();

            // Chegirma jami (bo'lsa) — asl jami va tejalgan summa
            double origTotal = order.Items.Sum(i => i.EffectiveOriginalPrice * i.Quantity);
            double discTotal = order.Items.Sum(i => i.LineDiscount);
            if (discTotal > 0.5)
            {
                Row("Chegirmasiz jami:", $"{origTotal:N0} so'm");
                Row("Chegirma (skidka):", $"−{discTotal:N0} so'm", true,
                    new SolidColorBrush(Color.FromRgb(0xC6, 0x7C, 0x00)));
            }

            Row("JAMI:", $"{order.TotalSum:N0} so'm", true);
            if (string.Equals(payType, "Mixed", StringComparison.OrdinalIgnoreCase))
            {
                Row("  💵 Naqd:", $"{order.CashAmount:N0} so'm", true);
                Row("  💳 Plastik:", $"{order.CardAmount:N0} so'm", true);
                Row("To'landi (jami):", $"{paid:N0} so'm", true);
            }
            else
            {
                Row($"To'landi ({(payType == "Card" ? "Plastik" : "Naqd")}):", $"{paid:N0} so'm", true);
            }
            if (oldDebtPaid > 0.5)
                Row("Eski qarzga:", $"{oldDebtPaid:N0} so'm", true, new SolidColorBrush(Color.FromRgb(0x1D, 0x4E, 0xD8)));
            if (change > 0)
                Row("Qaytim:", $"{change:N0} so'm", true);
            if (debt > 0)
            {
                Row("QARZ:", $"{debt:N0} so'm", true, RedTextPrint());
            }
            // Mijozning yangilangan umumiy qarzi (eski qarz + yangi qarz − to'langan eski qarz)
            if (order.Client != null)
            {
                double newDebt = Math.Max(0, clientPrevDebt + debt - oldDebtPaid);
                if (clientPrevDebt > 0.5 || debt > 0.5 || oldDebtPaid > 0.5)
                    Row("Mijoz umumiy qarzi:", $"{newDebt:N0} so'm", false,
                        newDebt > 0.5 ? RedTextPrint() : new SolidColorBrush(Color.FromRgb(0x16, 0xA3, 0x4A)));
            }
            Dashed();

            Center("Xaridingiz uchun rahmat! 🙏", 12, FontWeights.SemiBold);
            Center("www.jesko.uz", 10, FontWeights.Normal, gray);

            paper.Child = sp;
            return paper;
        }

        private static Brush RedTextPrint() => new SolidColorBrush(Color.FromRgb(0xC0, 0x20, 0x20));

        // ════════════════════════════════════════════════════
        //  HISTORY (my sales)
        // ════════════════════════════════════════════════════
        private async void LoadHistory()
        {
            var from = DpHistFrom.SelectedDate ?? DateTime.Today.AddDays(-30);
            var to = DpHistTo.SelectedDate ?? DateTime.Today;

            var orders = await ApiClient.GetAsync<List<OrderDto>>(
                $"api/Orders/history?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");

            if (orders != null)
            {
                // Faqat shu kassir qayta ishlagan (to'lovni qabul qilgan) sotuvlar
                _historyOrders = orders
                    .Where(o => o.Cashier != null && o.Cashier.Id == _currentUser.Id)
                    .OrderByDescending(o => o.CreatedAt)
                    .ToList();
                OfflineStore.SaveHistory(_historyOrders);   // offline vozvrat uchun keshlaymiz
            }
            else
            {
                // OFFLINE — keshlangan tarixni ko'rsatamiz (kassir vozvrat qila olsin)
                _historyOrders = OfflineStore.History;
            }

            DgHistory.ItemsSource = _historyOrders;
            TxtHistEmpty.Visibility = _historyOrders.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            // ── Shu kassir bergan qaytarishlar (vozvrat) ──
            // Tushum/naqd/plastik yakuniy summalardan qaytarilgan pulni ayiramiz
            // (kassada haqiqatda qancha pul qolganini aniq ko'rsatish uchun).
            var returns = await ApiClient.GetAsync<List<ReturnDto>>(
                $"api/Returns?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? new List<ReturnDto>();
            var myReturns = returns
                .Where(r => r.Cashier != null && r.Cashier.Id == _currentUser.Id)
                .ToList();
            double refundCash = myReturns.Sum(r => r.CashRefund);
            double refundCard = myReturns.Sum(r => r.CardRefund);

            // Summary (vozvratlar ayirilgan holda)
            TxtSumCount.Text = $"{_historyOrders.Count} ta";
            TxtSumPaid.Text = $"{_historyOrders.Sum(o => o.PaidSum) - (refundCash + refundCard):N0}";
            TxtSumCash.Text = $"{_historyOrders.Sum(CashPart) - refundCash:N0}";
            TxtSumCard.Text = $"{_historyOrders.Sum(CardPart) - refundCard:N0}";
            // Qarz ham qaytarishdan keyingi SOF qarz bo'yicha (vozvrat qarzni kamaytirgan bo'lishi mumkin)
            TxtSumDebt.Text = $"{_historyOrders.Sum(o => o.NetDebt):N0}";
        }

        private static bool IsCash(string? pt) =>
            pt != null && (pt.Equals("Cash", StringComparison.OrdinalIgnoreCase) || pt.StartsWith("Naq", StringComparison.OrdinalIgnoreCase));

        private static bool IsCard(string? pt) =>
            pt != null && (pt.Equals("Card", StringComparison.OrdinalIgnoreCase) || pt.StartsWith("Plas", StringComparison.OrdinalIgnoreCase));

        // Buyurtmaning naqd qismi (aralash to'lovni hisobga oladi; eski buyurtmalarda PaymentType bo'yicha)
        private static double CashPart(OrderDto o)
        {
            if (o.CashAmount > 0.5 || o.CardAmount > 0.5) return o.CashAmount;
            return IsCard(o.PaymentType) ? 0 : o.PaidSum;
        }

        // Buyurtmaning plastik qismi
        private static double CardPart(OrderDto o)
        {
            if (o.CashAmount > 0.5 || o.CardAmount > 0.5) return o.CardAmount;
            return IsCard(o.PaymentType) ? o.PaidSum : 0;
        }

        private void BtnHistFilter_Click(object sender, RoutedEventArgs e) => LoadHistory();

        private async void BtnReprint_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button b || b.Tag is not OrderDto o) return;

            // Qaytarish bo'lgan chek — asl chek + barcha vozvratlar + tuzatilgan summalar
            if (o.HasReturn)
            {
                var returns = await ApiClient.GetAsync<List<ReturnDto>>($"api/Returns/order/{o.Id}/list")
                              ?? new List<ReturnDto>();
                ShowReturnedOrderReceipt(o, returns);
                return;
            }

            double debt = o.Debt > 0 ? o.Debt : 0;
            double change = 0;
            double clientPrevDebt = o.Client?.DebtBalance ?? 0;
            ShowReceipt(o, o.PaidSum, change, debt, o.PaymentType, Math.Max(0, clientPrevDebt - debt));
        }

        // ─────────────────────────────────────────────────────────────
        //  QAYTARISH BO'LGAN CHEKNI QAYTA CHIQARISH
        //  Asl chek mahsulotlari + qilingan barcha vozvratlar + tuzatilgan
        //  yakuniy summalar bitta chekda ko'rsatiladi.
        // ─────────────────────────────────────────────────────────────
        private void ShowReturnedOrderReceipt(OrderDto order, List<ReturnDto> returns)
        {
            var preview = new Window
            {
                Title = $"Chek #{order.Id} (vozvrat bilan)",
                Width = 380,
                Height = 660,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize,
                Background = new SolidColorBrush(Color.FromRgb(0x0B, 0x11, 0x20))
            };

            var root = new DockPanel { Margin = new Thickness(16) };

            var btnPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 14, 0, 0)
            };
            DockPanel.SetDock(btnPanel, Dock.Bottom);

            var btnPrint = new Button
            {
                Content = "🖨  Chop etish",
                Width = 150,
                Height = 42,
                Margin = new Thickness(0, 0, 10, 0),
                Cursor = Cursors.Hand,
                Background = new SolidColorBrush(Color.FromRgb(0x1D, 0x4E, 0xD8)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                FontWeight = FontWeights.SemiBold
            };
            btnPrint.Click += (_, _) =>
            {
                var dlg = new PrintDialog();
                if (dlg.ShowDialog() != true) return;
                var receipt = BuildReturnedOrderReceiptVisual(order, returns);
                receipt.Margin = new Thickness(0);
                receipt.Width = Math.Min(300, dlg.PrintableAreaWidth);
                receipt.Measure(new Size(receipt.Width, double.PositiveInfinity));
                receipt.Arrange(new Rect(new Point(0, 0), receipt.DesiredSize));
                receipt.UpdateLayout();
                dlg.PrintVisual(receipt, $"Chek #{order.Id} (vozvrat)");
            };

            var btnClose = new Button
            {
                Content = "Yopish",
                Width = 110,
                Height = 42,
                Cursor = Cursors.Hand,
                Background = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0)
            };
            btnClose.Click += (_, _) => preview.Close();

            btnPanel.Children.Add(btnPrint);
            btnPanel.Children.Add(btnClose);
            root.Children.Add(btnPanel);

            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            scroll.Content = BuildReturnedOrderReceiptVisual(order, returns);
            root.Children.Add(scroll);

            preview.Content = root;
            preview.ShowDialog();
        }

        // Oq qog'ozli "vozvrat bilan" chek vizuali
        private FrameworkElement BuildReturnedOrderReceiptVisual(OrderDto order, List<ReturnDto> returns)
        {
            var black = Brushes.Black;
            var gray = new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55));
            var red = new SolidColorBrush(Color.FromRgb(0xC0, 0x20, 0x20));
            var blue = new SolidColorBrush(Color.FromRgb(0x1D, 0x4E, 0xD8));
            var green = new SolidColorBrush(Color.FromRgb(0x16, 0xA3, 0x4A));

            var paper = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(18),
                Width = 300,
                SnapsToDevicePixels = true
            };
            var sp = new StackPanel();

            void Center(string text, double size, FontWeight w, Brush? c = null)
            {
                sp.Children.Add(new TextBlock
                {
                    Text = text,
                    FontSize = size,
                    FontWeight = w,
                    Foreground = c ?? black,
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    FontFamily = new FontFamily("Consolas")
                });
            }
            void Dashed()
            {
                sp.Children.Add(new TextBlock
                {
                    Text = new string('-', 36),
                    Foreground = gray,
                    FontFamily = new FontFamily("Consolas"),
                    FontSize = 11,
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(0, 4, 0, 4)
                });
            }
            void NameLine(string name)
            {
                sp.Children.Add(new TextBlock
                {
                    Text = name,
                    FontSize = 12,
                    Foreground = black,
                    FontFamily = new FontFamily("Consolas"),
                    FontWeight = FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 3, 0, 0)
                });
            }
            void Row(string left, string right, bool bold = false, Brush? c = null)
            {
                var g = new Grid { Margin = new Thickness(0, 1, 0, 1) };
                g.ColumnDefinitions.Add(new ColumnDefinition());
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var l = new TextBlock
                {
                    Text = left,
                    FontSize = 12,
                    Foreground = c ?? black,
                    FontFamily = new FontFamily("Consolas"),
                    FontWeight = bold ? FontWeights.Bold : FontWeights.Normal
                };
                var r = new TextBlock
                {
                    Text = right,
                    FontSize = 12,
                    Foreground = c ?? black,
                    FontFamily = new FontFamily("Consolas"),
                    TextAlignment = TextAlignment.Right,
                    FontWeight = bold ? FontWeights.Bold : FontWeights.Normal
                };
                Grid.SetColumn(r, 1);
                g.Children.Add(l); g.Children.Add(r);
                sp.Children.Add(g);
            }

            Center("JESKO SAVDO", 20, FontWeights.Black);
            Center("Savdo cheki (vozvrat bilan)", 11, FontWeights.Normal, gray);
            Dashed();

            Row("Chek #:", order.Id.ToString(), true);
            Row("Sana:", order.CreatedAt.ToString("dd.MM.yyyy HH:mm"));
            Row("Kassir:", _currentUser.FullName);
            Row("Sotuvchi:", order.SellerName);
            Row("Mijoz:", order.ClientName);
            Dashed();

            // Asl mahsulotlar
            Center("MAHSULOTLAR", 11, FontWeights.Bold, gray);
            foreach (var it in order.Items)
            {
                NameLine(it.Product?.Name ?? $"#{it.ProductId}");
                Row($"  {it.Quantity} x {it.Price:N0}", $"{it.Total:N0}");
            }
            Row("Asl jami:", $"{order.TotalSum:N0} so'm", true);
            Dashed();

            // Vozvratlar
            double totalCash = 0, totalCard = 0, totalDebtReduced = 0;
            foreach (var ret in returns.OrderBy(r => r.CreatedAt))
            {
                Center($"↩ VOZVRAT #{ret.Id}  ({ret.CreatedAt.ToLocalTime():dd.MM.yyyy HH:mm})",
                    11, FontWeights.Bold, red);
                if (!string.IsNullOrWhiteSpace(ret.Reason))
                    Row("Sabab:", ret.Reason!, false, gray);
                foreach (var it in ret.Items)
                {
                    NameLine(it.ProductName);
                    Row($"  {it.Quantity} x {it.Price:N0}", $"{it.Total:N0}");
                }
                Row("Qaytarildi:", $"−{ret.TotalSum:N0} so'm", true, red);
                totalCash += ret.CashRefund;
                totalCard += ret.CardRefund;
                totalDebtReduced += ret.DebtReduced;
            }
            Dashed();

            // Tuzatilgan yakuniy summalar (order — tarixdan, ReturnedSum jami qaytarilgan)
            double remaining = Math.Max(0, order.TotalSum - order.ReturnedSum);
            Row("Asl jami:", $"{order.TotalSum:N0} so'm", true);
            Row("Jami qaytarilgan:", $"−{order.ReturnedSum:N0} so'm", true, red);
            Row("Sof savdo (qoldi):", $"{remaining:N0} so'm", true);
            if (totalDebtReduced > 0.5)
                Row("Qarzdan ayirildi:", $"{totalDebtReduced:N0} so'm", true, blue);
            double refundedToClient = totalCash + totalCard;
            if (refundedToClient > 0.5)
                Row("Mijozga qaytarildi:", $"{refundedToClient:N0} so'm", true, green);
            Dashed();

            Center("Xaridingiz uchun rahmat! 🙏", 12, FontWeights.SemiBold);
            Center("www.jesko.uz", 10, FontWeights.Normal, gray);

            paper.Child = sp;
            return paper;
        }

        // ════════════════════════════════════════════════════
        //  VOZVRAT (QAYTARISH)
        // ════════════════════════════════════════════════════
        private void BtnReturn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button b || b.Tag is not OrderDto o) return;

            if (!o.CanReturn)
            {
                MessageBox.Show(
                    o.Status == "Pending"
                        ? "To'lanmagan chekdan qaytarib bo'lmaydi."
                        : "Bu chekdagi barcha mahsulotlar allaqachon qaytarilgan.",
                    "Diqqat", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dlg = new ReturnDialog(o, _currentUser) { Owner = this };
            bool? res = dlg.ShowDialog();
            if (res == true && dlg.CreatedReturn != null)
            {
                // Vozvrat cheki (asl chek + qaytarilganlar + tuzatilgan summalar) + ro'yxatni yangilash
                ShowReturnReceipt(o, dlg.CreatedReturn);
                LoadHistory();
            }
        }

        // Vozvrat chekini ko'rsatish (preview + chop etish)
        private void ShowReturnReceipt(OrderDto order, ReturnDto ret)
        {
            var preview = new Window
            {
                Title = $"Vozvrat #{ret.Id}",
                Width = 380,
                Height = 640,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize,
                Background = new SolidColorBrush(Color.FromRgb(0x0B, 0x11, 0x20))
            };

            var root = new DockPanel { Margin = new Thickness(16) };

            var btnPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 14, 0, 0)
            };
            DockPanel.SetDock(btnPanel, Dock.Bottom);

            var btnPrint = new Button
            {
                Content = "🖨  Chop etish",
                Width = 150,
                Height = 42,
                Margin = new Thickness(0, 0, 10, 0),
                Cursor = Cursors.Hand,
                Background = new SolidColorBrush(Color.FromRgb(0x1D, 0x4E, 0xD8)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                FontWeight = FontWeights.SemiBold
            };
            btnPrint.Click += (_, _) => PrintReturnReceipt(order, ret);

            var btnClose = new Button
            {
                Content = "Yopish",
                Width = 110,
                Height = 42,
                Cursor = Cursors.Hand,
                Background = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0)
            };
            btnClose.Click += (_, _) => preview.Close();

            btnPanel.Children.Add(btnPrint);
            btnPanel.Children.Add(btnClose);
            root.Children.Add(btnPanel);

            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            scroll.Content = BuildReturnReceiptVisual(order, ret);
            root.Children.Add(scroll);

            preview.Content = root;
            preview.ShowDialog();
        }

        private void PrintReturnReceipt(OrderDto order, ReturnDto ret)
        {
            var dlg = new PrintDialog();
            if (dlg.ShowDialog() != true) return;

            var receipt = BuildReturnReceiptVisual(order, ret);
            receipt.Margin = new Thickness(0);
            receipt.Width = Math.Min(300, dlg.PrintableAreaWidth);

            receipt.Measure(new Size(receipt.Width, double.PositiveInfinity));
            receipt.Arrange(new Rect(new Point(0, 0), receipt.DesiredSize));
            receipt.UpdateLayout();

            dlg.PrintVisual(receipt, $"Vozvrat #{ret.Id}");
        }

        // Oq qog'ozli VOZVRAT cheki vizuali (asl chek + qaytarilganlar + tuzatilgan summalar)
        private FrameworkElement BuildReturnReceiptVisual(OrderDto order, ReturnDto ret)
        {
            var black = Brushes.Black;
            var gray = new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55));
            var red = new SolidColorBrush(Color.FromRgb(0xC0, 0x20, 0x20));

            var paper = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(18),
                Width = 300,
                SnapsToDevicePixels = true
            };

            var sp = new StackPanel();

            void Center(string text, double size, FontWeight w, Brush? c = null)
            {
                sp.Children.Add(new TextBlock
                {
                    Text = text,
                    FontSize = size,
                    FontWeight = w,
                    Foreground = c ?? black,
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    FontFamily = new FontFamily("Consolas")
                });
            }

            void Dashed()
            {
                sp.Children.Add(new TextBlock
                {
                    Text = new string('-', 36),
                    Foreground = gray,
                    FontFamily = new FontFamily("Consolas"),
                    FontSize = 11,
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(0, 4, 0, 4)
                });
            }

            void Row(string left, string right, bool bold = false, Brush? c = null)
            {
                var g = new Grid { Margin = new Thickness(0, 1, 0, 1) };
                g.ColumnDefinitions.Add(new ColumnDefinition());
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var l = new TextBlock
                {
                    Text = left,
                    FontSize = 12,
                    Foreground = c ?? black,
                    FontFamily = new FontFamily("Consolas"),
                    FontWeight = bold ? FontWeights.Bold : FontWeights.Normal
                };
                var r = new TextBlock
                {
                    Text = right,
                    FontSize = 12,
                    Foreground = c ?? black,
                    FontFamily = new FontFamily("Consolas"),
                    TextAlignment = TextAlignment.Right,
                    FontWeight = bold ? FontWeights.Bold : FontWeights.Normal
                };
                Grid.SetColumn(r, 1);
                g.Children.Add(l); g.Children.Add(r);
                sp.Children.Add(g);
            }

            Center("JESKO SAVDO", 20, FontWeights.Black);
            Center("↩ VOZVRAT (QAYTARISH) CHEKI", 12, FontWeights.Bold, red);
            Dashed();

            Row("Vozvrat #:", ret.Id.ToString(), true);
            Row("Asl chek #:", ret.OrderId.ToString(), true);
            Row("Sana:", DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
            Row("Kassir:", _currentUser.FullName);
            Row("Mijoz:", ret.ClientName);
            if (!string.IsNullOrWhiteSpace(ret.Reason))
                Row("Sabab:", ret.Reason!);
            Dashed();

            // ── ASL CHEKDAGI MAHSULOTLAR (mijoz dastlab nima olgan) ──
            Center("ASL CHEKDAGI MAHSULOTLAR", 11, FontWeights.Bold, gray);
            foreach (var it in order.Items)
            {
                sp.Children.Add(new TextBlock
                {
                    Text = it.Product?.Name ?? $"#{it.ProductId}",
                    FontSize = 12,
                    Foreground = black,
                    FontFamily = new FontFamily("Consolas"),
                    FontWeight = FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 3, 0, 0)
                });
                Row($"  {it.Quantity} x {it.Price:N0}", $"{it.Total:N0}");
            }
            Row("Asl chek jami:", $"{order.TotalSum:N0} so'm", true);
            Dashed();

            // ── QAYTARILGAN MAHSULOTLAR ──
            Center("QAYTARILGAN MAHSULOTLAR", 11, FontWeights.Bold, red);
            foreach (var it in ret.Items)
            {
                sp.Children.Add(new TextBlock
                {
                    Text = it.ProductName,
                    FontSize = 12,
                    Foreground = black,
                    FontFamily = new FontFamily("Consolas"),
                    FontWeight = FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 3, 0, 0)
                });
                Row($"  {it.Quantity} x {it.Price:N0}", $"{it.Total:N0}");
            }
            Dashed();

            // ── TUZATILGAN SUMMALAR ──
            //  order.ReturnedSum — SHU vozvratdan OLDINgi (avval qaytarilgan) summa.
            //  Shu vozvrat (ret.TotalSum) qo'shilib, jami qaytarilgan va sof qoldiq chiqadi.
            double returnedBefore = Math.Max(0, order.ReturnedSum);
            double totalReturned = returnedBefore + ret.TotalSum;
            double remaining = Math.Max(0, order.TotalSum - totalReturned);
            var blue = new SolidColorBrush(Color.FromRgb(0x1D, 0x4E, 0xD8));

            Row("Asl jami:", $"{order.TotalSum:N0} so'm", true);
            if (returnedBefore > 0.5)
                Row("Avval qaytarilgan:", $"−{returnedBefore:N0} so'm", false, gray);
            Row("Shu vozvrat:", $"−{ret.TotalSum:N0} so'm", true, red);
            Row("Qoldi (sof savdo):", $"{remaining:N0} so'm", true);
            Dashed();

            // ── MIJOZGA QANDAY QAYTARILDI ──
            if (ret.DebtReduced > 0.5)
                Row("Qarzdan ayirildi:", $"{ret.DebtReduced:N0} so'm", true, blue);
            if (ret.CashRefund > 0.5)
                Row("Naqd qaytarildi:", $"{ret.CashRefund:N0} so'm", true);
            if (ret.CardRefund > 0.5)
                Row("Plastik qaytarildi:", $"{ret.CardRefund:N0} so'm", true);
            double refundedToClient = ret.CashRefund + ret.CardRefund;
            Row("Mijozga qaytarildi (jami):", $"{refundedToClient:N0} so'm", true,
                refundedToClient > 0.5 ? new SolidColorBrush(Color.FromRgb(0x16, 0xA3, 0x4A)) : black);
            Dashed();

            Center("Tushunganingiz uchun rahmat! 🙏", 12, FontWeights.SemiBold);
            Center("www.jesko.uz", 10, FontWeights.Normal, gray);

            paper.Child = sp;
            return paper;
        }

        // ════════════════════════════════════════════════════
        //  WINDOW CONTROLS
        // ════════════════════════════════════════════════════
        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            _refreshTimer.Stop();
            new LoginWindow().Show();
            Close();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            _refreshTimer.Stop();
            Close();
        }

        private void BtnMinimize_Click(object sender, RoutedEventArgs e) =>
            WindowState = WindowState.Minimized;

        // Ekranni kattalashtirish / oldingi holatga tiklash
        private void BtnMaximize_Click(object sender, RoutedEventArgs e)
        {
            if (WindowState == WindowState.Normal)
            {
                this.MaxHeight = SystemParameters.MaximizedPrimaryScreenHeight;
                WindowState = WindowState.Maximized;
                BtnMaximizeCashier.Content = "🗗";
            }
            else
            {
                WindowState = WindowState.Normal;
                BtnMaximizeCashier.Content = "🗖";
            }
        }

        private void Border_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed) DragMove();
        }
    }
}