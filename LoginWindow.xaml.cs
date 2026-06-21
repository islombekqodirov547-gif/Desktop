using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using Newtonsoft.Json;

namespace StoreSystem.Desktop
{
    public partial class LoginWindow : Window
    {
        private bool _isPasswordVisible;

        // MainWindow baza tozalangach buni true qiladi — login oynada eslatma ko'rsatiladi
        public static bool ShowResetNotice;

        public LoginWindow()
        {
            InitializeComponent();
            ThemeManager.ApplyToWindow(this);
            ThemeManager.HookToggleButton(BtnTheme);
            ScreenFit.Apply(this); // har qanday monitor o'lchamiga moslaydi
            this.Loaded += LoginWindow_Loaded; // Oyna ochilganda serverdan tortish uchun
        }

        private async void LoginWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadUsers();

            // Baza tozalangandan keyin: eslatmani ko'rsatamiz va Admin'ni avtomatik tanlaymiz
            if (ShowResetNotice)
            {
                ShowResetNotice = false;
                ResetNoticeBanner.Visibility = Visibility.Visible;
                TrySelectAdmin();
            }

            CmbUsers.Focus(); // Kursorni birinchi maydonga (foydalanuvchi) qo'yamiz
        }

        // Ro'yxatdan Admin foydalanuvchisini avtomatik tanlaydi
        private void TrySelectAdmin()
        {
            if (CmbUsers.ItemsSource is System.Collections.Generic.IEnumerable<UserDto> users)
            {
                var admin = users.FirstOrDefault(u =>
                    string.Equals(u.Role, "Admin", System.StringComparison.OrdinalIgnoreCase))
                    ?? users.FirstOrDefault(u =>
                    string.Equals(u.Username, "admin", System.StringComparison.OrdinalIgnoreCase));
                if (admin != null)
                {
                    CmbUsers.SelectedValue = admin.Username;
                    PbPassword.Focus();
                }
            }
        }

        // Serverdan foydalanuvchilar ro'yxatini olib kelish
        private async Task LoadUsers()
        {
            try
            {
                var users = await ApiClient.GetAsync<List<UserDto>>("api/Users");
                if (users != null)
                {
                    CmbUsers.ItemsSource = users;
                    TxtError.Text = "";
                    // Avtomatik tanlamaymiz — foydalanuvchi o'zi tanlaydi (placeholder ko'rinadi)
                }
                else
                {
                    // GetAsync endi xato otmaydi — null bo'lsa, server bilan aloqa yo'q degani
                    ShowError("Server bilan aloqa yo'q. «🖧 Server» tugmasi orqali manzilni tekshiring.");
                }
            }
            catch
            {
                ShowError("Serverdan foydalanuvchilarni yuklab bo'lmadi.");
            }
        }

        private async void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            await DoLogin();
        }

        private async void Input_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) await DoLogin();
        }

        private async Task DoLogin()
        {
            // Agar foydalanuvchi tanlanmagan bo'lsa
            if (CmbUsers.SelectedValue == null)
            {
                ShowError("Iltimos, ro'yxatdan foydalanuvchini tanlang!");
                return;
            }

            TxtError.Text = "";
            SetLoading(true);

            // 1-qadam: faqat server bilan aloqa (login). Bu yerdagi xato = server muammosi.
            UserDto? user;
            try
            {
                var raw = await ApiClient.PostRawAsync("api/Users/login", new
                {
                    Username = CmbUsers.SelectedValue.ToString(), // ComboBox'dan Username ni olamiz
                    Password = GetPassword()
                });

                user = JsonConvert.DeserializeObject<UserDto>(raw);
            }
            catch
            {
                ShowError("Server bilan aloqa yo'q. API ishlaydimi?");
                return;
            }
            finally
            {
                SetLoading(false);
            }

            if (user == null || user.Id == 0)
            {
                ShowError("Parol noto'g'ri!");
                return;
            }

            // 2-qadam: keyingi oynani ochamiz. Bu yerdagi xato (masalan oynaning
            // XAML xatosi) "server yo'q" deb YASHIRILMAYDI — global handler asl
            // sababni (InnerException) to'liq ko'rsatadi.
            Window next;
            if (user.Role == "Admin" || user.Role == "Accountant")
                next = new MainWindow(user);
            else if (user.Role == "Cashier")
                next = new CashierWindow(user);
            else
            {
                ShowError("Bu foydalanuvchi uchun Desktop ilova mavjud emas.");
                return;
            }

            next.Show();
            Close();
        }

        // ----------- UI yordamchi metodlari -----------

        // Joriy parolni qaytaradi (ko'rinadigan yoki yashirin maydondan)
        private string GetPassword()
        {
            return _isPasswordVisible ? TxtPasswordVisible.Text : PbPassword.Password;
        }

        // Yuklanish holatini boshqaradi (spinner + tugmani bloklash)
        private void SetLoading(bool isLoading)
        {
            BtnLogin.IsEnabled = !isLoading;
            CmbUsers.IsEnabled = !isLoading;
            PbPassword.IsEnabled = !isLoading;
            TxtPasswordVisible.IsEnabled = !isLoading;

            LoginContent.Visibility = isLoading ? Visibility.Collapsed : Visibility.Visible;
            LoginSpinner.Visibility = isLoading ? Visibility.Visible : Visibility.Collapsed;

            var spinner = (Storyboard)FindResource("SpinnerStoryboard");
            if (isLoading)
                spinner.Begin(this, true);
            else
                spinner.Stop(this);
        }

        // Xato xabarini ko'rsatadi va "shake" animatsiyasini ishga tushiradi
        private void ShowError(string message)
        {
            TxtError.Text = message;
            var shake = (Storyboard)FindResource("ShakeStoryboard");
            shake.Begin(this);
        }

        // Parolni ko'rsatish / yashirish
        private void BtnTogglePassword_Click(object sender, RoutedEventArgs e)
        {
            _isPasswordVisible = !_isPasswordVisible;

            if (_isPasswordVisible)
            {
                TxtPasswordVisible.Text = PbPassword.Password;
                TxtPasswordVisible.Visibility = Visibility.Visible;
                PbPassword.Visibility = Visibility.Collapsed;
                BtnTogglePassword.Content = "🙈";
                TxtPasswordVisible.Focus();
                TxtPasswordVisible.CaretIndex = TxtPasswordVisible.Text.Length;
            }
            else
            {
                PbPassword.Password = TxtPasswordVisible.Text;
                PbPassword.Visibility = Visibility.Visible;
                TxtPasswordVisible.Visibility = Visibility.Collapsed;
                BtnTogglePassword.Content = "👁";
                PbPassword.Focus();
            }
        }

        // ----------- Oyna boshqaruvi -----------

        private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed) DragMove();
        }

        private void BtnMinimize_Click(object sender, RoutedEventArgs e)
            => WindowState = WindowState.Minimized;

        private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();

        // Server manzilini sozlash oynasi. Saqlangach foydalanuvchilar ro'yxatini qayta yuklaymiz.
        private async void BtnServerSettings_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new ServerSettingsDialog { Owner = this };
            dlg.ShowDialog();
            if (dlg.Saved)
            {
                TxtError.Text = "";
                await LoadUsers();
            }
        }

        // Ekran o'lchami (masshtab) sozlash oynasi. Tanlov saqlanadi va keyingi
        // oynalar (asosiy / kassir) shu o'lchamda ochiladi.
        private void BtnDisplaySettings_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new DisplaySettingsDialog { Owner = this };
            dlg.ShowDialog();
        }
    }
}