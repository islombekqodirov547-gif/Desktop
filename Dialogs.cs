using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Markup;

namespace StoreSystem.Desktop
{
    // ═══════════════════════════════════════════════════════════
    //  DIALOG KIT — umumiy, mustaqil (App.xaml'siz) dizayn yordamchisi
    // ═══════════════════════════════════════════════════════════
    internal static class DialogKit
    {
        // Mavzuga bog'liq brushlar — Mut() bilan yaratiladi (muzlatilmagan), shuning uchun
        // ThemeManager ularning rangini joyida o'zgartira oladi va barcha dialoglar
        // (hatto ochiq turganlari ham) avtomatik yangilanadi.
        public static readonly Brush BgDark = Mut(0x0B, 0x11, 0x20);      // dialog karta foni
        public static readonly Brush Panel = Mut(0x0F, 0x17, 0x2A);       // sarlavha paneli foni
        public static readonly Brush InputBg = Mut(0x1E, 0x29, 0x3B);
        public static readonly Brush InputBorder = Mut(0x33, 0x41, 0x55);
        public static readonly Brush Border2 = Mut(0x1F, 0x2A, 0x44);
        public static readonly Brush TextPrimary = Mut(0xF8, 0xFA, 0xFC);
        public static readonly Brush TextSecond = Mut(0x94, 0xA3, 0xB8);
        public static readonly Brush TextMuted = Mut(0x64, 0x74, 0x8B);
        public static readonly Brush Gold = Mut(0xF5, 0x9E, 0x0B);
        public static readonly Brush Red = Mut(0xF8, 0x71, 0x71);
        public static readonly Brush InfoBg = Mut(0x0D, 0x1F, 0x3A);

        // Doimiy (mavzudan mustaqil) urg'u ranglar — tugma fonlari va h.k.
        public static readonly Brush GoldDark = Frozen(0xD9, 0x77, 0x06);
        public static readonly Brush GoldHover = Frozen(0xFB, 0xBF, 0x24);
        public static readonly Brush Blue = Frozen(0x1D, 0x4E, 0xD8);
        public static readonly Brush BlueHover = Frozen(0x25, 0x63, 0xEB);
        public static readonly Brush Green = Frozen(0x16, 0xA3, 0x4A);
        public static readonly Brush GreenHover = Frozen(0x22, 0xC5, 0x5E);
        public static readonly Brush RedDim = Frozen(0x7F, 0x1D, 0x1D);
        public static readonly Brush Dark0F = Frozen(0x0F, 0x17, 0x2A); // gold tugma ustidagi quyuq matn — o'zgarmaydi

        private static Brush Frozen(byte r, byte g, byte b)
        {
            var br = new SolidColorBrush(Color.FromRgb(r, g, b));
            br.Freeze();
            return br;
        }

        // Muzlatilmagan brush — rangi keyin o'zgartirilishi mumkin.
        private static SolidColorBrush Mut(byte r, byte g, byte b)
            => new SolidColorBrush(Color.FromRgb(r, g, b));

        // ThemeManager chaqiradi: dialog ranglarini tungi/kunduzgi rejimga moslaydi.
        public static void ApplyTheme(bool light)
        {
            SetColor(BgDark, light ? "#FFFFFF" : "#0B1120");
            SetColor(Panel, light ? "#F1F5F9" : "#0F172A");
            SetColor(InputBg, light ? "#F1F5F9" : "#1E293B");
            SetColor(InputBorder, light ? "#CBD5E1" : "#334155");
            SetColor(Border2, light ? "#E2E8F0" : "#1F2A44");
            SetColor(TextPrimary, light ? "#0F172A" : "#F8FAFC");
            SetColor(TextSecond, light ? "#475569" : "#94A3B8");
            SetColor(TextMuted, light ? "#8A98AC" : "#64748B");
            SetColor(Gold, light ? "#C67C00" : "#F59E0B");
            SetColor(Red, light ? "#DC2626" : "#F87171");
            SetColor(InfoBg, light ? "#DBEAFE" : "#0D1F3A");
        }

        private static void SetColor(Brush b, string hex)
        {
            if (b is SolidColorBrush s && !s.IsFrozen)
                s.Color = (Color)ColorConverter.ConvertFromString(hex);
        }

        private static readonly Brush GhostHover = MakeArgb(0x22, 0xFF, 0xFF, 0xFF);
        private static Brush MakeArgb(byte a, byte r, byte g, byte b)
        {
            var br = new SolidColorBrush(Color.FromArgb(a, r, g, b));
            br.Freeze();
            return br;
        }

        public static LinearGradientBrush GoldGrad()
        {
            var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            g.GradientStops.Add(new GradientStop(Color.FromRgb(0xFB, 0xBF, 0x24), 0));
            g.GradientStops.Add(new GradientStop(Color.FromRgb(0xD9, 0x77, 0x06), 1));
            g.Freeze();
            return g;
        }

        // ── Tugma shabloni ──────────────────────────────────
        private static ControlTemplate RoundTemplate(double radius)
        {
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            border.SetBinding(Border.BackgroundProperty,
                new Binding(nameof(Control.Background))
                { RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent) });
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(cp);
            return new ControlTemplate(typeof(Button)) { VisualTree = border };
        }

        public static Button MakeButton(string content, Brush bg, Brush hover, Brush fg,
                                        double w, double h, double fontSize = 14, double radius = 10)
        {
            var b = new Button
            {
                Content = content,
                Width = w,
                Height = h,
                Background = bg,
                Foreground = fg,
                FontSize = fontSize,
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand,
                Template = RoundTemplate(radius),
                SnapsToDevicePixels = true
            };
            b.MouseEnter += (_, _) => b.Background = hover;
            b.MouseLeave += (_, _) => b.Background = bg;
            return b;
        }

        public static Button GoldButton(string content, double w, double h)
        {
            var b = new Button
            {
                Content = content,
                Width = w,
                Height = h,
                Background = GoldGrad(),
                Foreground = Dark0F,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand,
                Template = RoundTemplate(10)
            };
            b.MouseEnter += (_, _) => b.Background = GoldHover;
            b.MouseLeave += (_, _) => b.Background = GoldGrad();
            return b;
        }

        // Hover handlersiz oddiy yumaloq tugma (chip / toggle uchun)
        public static Button PlainButton(string content, double h, double fontSize = 13)
        {
            return new Button
            {
                Content = content,
                Height = h,
                Cursor = Cursors.Hand,
                FontSize = fontSize,
                FontWeight = FontWeights.SemiBold,
                Template = RoundTemplate(10),
                SnapsToDevicePixels = true
            };
        }

        // ── Label ───────────────────────────────────────────
        public static TextBlock Label(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextSecond,
                Margin = new Thickness(2, 14, 0, 7)
            };
        }

        // Ixcham yorliq (modallarni siqib, qulayroq ko'rinish uchun)
        public static TextBlock LabelCompact(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextSecond,
                Margin = new Thickness(2, 9, 0, 4)
            };
        }

        // ── Uslublangan ComboBox (qorong'i fon, OQ matn, qorong'i ro'yxat) ──
        //  WPF default ComboBox mavzusi och fon beradi va oq matn ko'rinmaydi.
        //  Shuning uchun to'liq custom shablon beramiz: qorong'i input, oq tanlangan
        //  matn, qorong'i ochiluvchi ro'yxat; ustiga kelganda ajralib turadi.
        //  IsTextSearchEnabled — firma nomini yozib tez topish uchun.
        public static ComboBox MakeComboBox(double height = 46, string placeholder = "Tanlang...")
        {
            var cb = new ComboBox
            {
                Height = height,
                FontSize = 14,
                IsEditable = true,
                IsTextSearchEnabled = false,
                StaysOpenOnEdit = true,
                IsReadOnly = false,
                Foreground = TextPrimary,
                VerticalContentAlignment = VerticalAlignment.Center
            };

            // Yorug' va tungi rejim ranglarini XAML ichidan o'qish imkonini beramiz
            cb.Resources.Add("CbBg", InputBg);
            cb.Resources.Add("CbBorder", InputBorder);
            cb.Resources.Add("CbText", TextPrimary);
            cb.Resources.Add("CbMuted", TextMuted);
            cb.Resources.Add("CbIcon", TextSecond);
            cb.Resources.Add("CbPanel", Panel);
            cb.Resources.Add("CbHover", Border2);
            cb.Resources.Add("CbGold", Gold);

            TextSearch.SetTextPath(cb, "Name");

            cb.AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent,
                new System.Windows.Controls.TextChangedEventHandler((_, _) => ComboFilter(cb)));
            cb.DropDownOpened += (_, _) => ComboShowAll(cb);

            string itemTpl = @"
<DataTemplate xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"">
  <TextBlock Text=""{Binding Name}"" Foreground=""{DynamicResource CbText}"" FontSize=""14""
             VerticalAlignment=""Center"" TextTrimming=""CharacterEllipsis""/>
</DataTemplate>";
            cb.ItemTemplate = (DataTemplate)XamlReader.Parse(itemTpl);

            string tpl = @"
<ControlTemplate TargetType=""ComboBox""
    xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <Grid>
    <Grid.ColumnDefinitions>
      <ColumnDefinition Width=""*""/>
      <ColumnDefinition Width=""34""/>
    </Grid.ColumnDefinitions>
    <Border x:Name=""Bd"" Grid.ColumnSpan=""2"" Background=""{DynamicResource CbBg}"" BorderBrush=""{DynamicResource CbBorder}""
            BorderThickness=""1.5"" CornerRadius=""10""/>
    <TextBox x:Name=""PART_EditableTextBox"" Grid.Column=""0"" Margin=""13,0,2,0""
             VerticalAlignment=""Stretch"" VerticalContentAlignment=""Center""
             Background=""Transparent"" BorderThickness=""0"" Foreground=""{DynamicResource CbText}""
             CaretBrush=""{DynamicResource CbGold}"" IsReadOnly=""{TemplateBinding IsReadOnly}""/>
    <TextBlock x:Name=""Ph"" Grid.Column=""0"" Text=""" + System.Security.SecurityElement.Escape(placeholder) + @"""
        Foreground=""{DynamicResource CbMuted}"" Margin=""15,0,2,0"" VerticalAlignment=""Center""
        IsHitTestVisible=""False"" Visibility=""Collapsed""/>
    <ToggleButton Grid.Column=""1"" Focusable=""False"" ClickMode=""Press""
        IsChecked=""{Binding Path=IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}"">
      <ToggleButton.Template>
        <ControlTemplate TargetType=""ToggleButton"">
          <Border Background=""Transparent"">
            <Path HorizontalAlignment=""Center"" VerticalAlignment=""Center""
                  Data=""M0,0 L8,0 L4,5 Z"" Fill=""{DynamicResource CbIcon}""/>
          </Border>
        </ControlTemplate>
      </ToggleButton.Template>
    </ToggleButton>
    <Popup x:Name=""Popup"" Grid.ColumnSpan=""2"" Placement=""Bottom"" Focusable=""False""
        AllowsTransparency=""True"" IsOpen=""{TemplateBinding IsDropDownOpen}"" PopupAnimation=""Slide"">
      <Border Background=""{DynamicResource CbPanel}"" BorderBrush=""{DynamicResource CbBorder}"" BorderThickness=""1"" CornerRadius=""8""
          MinWidth=""{TemplateBinding ActualWidth}"" Margin=""0,4,0,6"">
        <ScrollViewer MaxHeight=""260"">
          <ItemsPresenter/>
        </ScrollViewer>
      </Border>
    </Popup>
  </Grid>
  <ControlTemplate.Triggers>
    <Trigger Property=""Text"" Value="""">
      <Setter TargetName=""Ph"" Property=""Visibility"" Value=""Visible""/>
    </Trigger>
    <Trigger Property=""IsMouseOver"" Value=""True"">
      <Setter TargetName=""Bd"" Property=""BorderBrush"" Value=""{DynamicResource CbGold}""/>
    </Trigger>
    <Trigger Property=""IsKeyboardFocusWithin"" Value=""True"">
      <Setter TargetName=""Bd"" Property=""BorderBrush"" Value=""{DynamicResource CbGold}""/>
    </Trigger>
  </ControlTemplate.Triggers>
</ControlTemplate>";

            string itemStyle = @"
<Style TargetType=""ComboBoxItem""
    xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <Setter Property=""Foreground"" Value=""{DynamicResource CbText}""/>
  <Setter Property=""Background"" Value=""Transparent""/>
  <Setter Property=""FontSize"" Value=""14""/>
  <Setter Property=""Cursor"" Value=""Hand""/>
  <Setter Property=""Template"">
    <Setter.Value>
      <ControlTemplate TargetType=""ComboBoxItem"">
        <Border x:Name=""Bd"" Background=""{TemplateBinding Background}""
                Padding=""12,9"" CornerRadius=""6"" Margin=""4,2"">
          <ContentPresenter/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property=""IsMouseOver"" Value=""True"">
            <Setter TargetName=""Bd"" Property=""Background"" Value=""{DynamicResource CbHover}""/>
          </Trigger>
          <Trigger Property=""IsHighlighted"" Value=""True"">
            <Setter TargetName=""Bd"" Property=""Background"" Value=""{DynamicResource CbHover}""/>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>";

            cb.Template = (ControlTemplate)XamlReader.Parse(tpl);
            cb.ItemContainerStyle = (Style)XamlReader.Parse(itemStyle);
            return cb;
        }

        // Element "Name" xossasini reflektsiya orqali oladi.
        private static string ComboItemName(object? o)
    => o?.GetType().GetProperty("Name")?.GetValue(o) as string ?? "";

        // Yozilgan matn bo'yicha ro'yxatni filtrlaydi (faqat mos elementlar qoladi).
        private static void ComboFilter(ComboBox cb)
        {
            if (cb.ItemsSource == null) return;
            var view = System.Windows.Data.CollectionViewSource.GetDefaultView(cb.ItemsSource);
            if (view == null) return;

            string q = cb.Text ?? "";
            string selName = ComboItemName(cb.SelectedItem);

            if (string.IsNullOrEmpty(q) || string.Equals(q, selName, StringComparison.Ordinal))
            {
                if (view.Filter != null) { view.Filter = null; view.Refresh(); }
                return;
            }

            view.Filter = o => ComboItemName(o).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
            view.Refresh();
            if (!cb.IsDropDownOpen) cb.IsDropDownOpen = true;
        }

        // Dropdown ochilganda — foydalanuvchi yozayotgan bo'lmasa — barchasini ko'rsatamiz.
        private static void ComboShowAll(ComboBox cb)
        {
            if (cb.ItemsSource == null) return;
            string q = cb.Text ?? "";
            string selName = ComboItemName(cb.SelectedItem);
            if (!string.IsNullOrEmpty(q) && !string.Equals(q, selName, StringComparison.Ordinal)) return;

            var view = System.Windows.Data.CollectionViewSource.GetDefaultView(cb.ItemsSource);
            if (view?.Filter != null) { view.Filter = null; view.Refresh(); }
        }


        // ── TextField (FIX: matn to'liq ko'rinadi) ──────────
        // ── TextField (FIX: matn to'liq ko'rinadi) ──────────
        public static (Border border, TextBox box) TextField(string val, double height = 48)
        {
            var box = new TextBox
            {
                Text = val,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = TextPrimary, // <-- Mavzuga moslashuvchi matn rangi
                FontSize = 15,
                FontWeight = FontWeights.Normal,
                Padding = new Thickness(0),
                VerticalAlignment = VerticalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                CaretBrush = Gold, // <-- Kursor rangi
                SelectionBrush = new SolidColorBrush(Color.FromArgb(0x55, 0xF5, 0x9E, 0x0B))
            };
            var bd = WrapInput(box, height);
            box.GotFocus += (_, _) => { bd.BorderBrush = Gold; bd.BorderThickness = new Thickness(2); };
            box.LostFocus += (_, _) => { bd.BorderBrush = InputBorder; bd.BorderThickness = new Thickness(1.5); };
            return (bd, box);
        }

        // ── PasswordField (FIX: to'liq ko'rinadi) ───────────
        public static (Border border, PasswordBox box) PasswordField(double height = 48)
        {
            var box = new PasswordBox
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = TextPrimary, // <-- Mavzuga moslashuvchi matn rangi
                FontSize = 15,
                Padding = new Thickness(0),
                VerticalAlignment = VerticalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                CaretBrush = Gold
            };
            var bd = WrapInput(box, height);
            box.GotFocus += (_, _) => { bd.BorderBrush = Gold; bd.BorderThickness = new Thickness(2); };
            box.LostFocus += (_, _) => { bd.BorderBrush = InputBorder; bd.BorderThickness = new Thickness(1.5); };
            return (bd, box);
        }

        // ── WrapInput (FIX: Padding va ClipToBounds) ────────
        private static Border WrapInput(UIElement inner, double height)
        {
            return new Border
            {
                Background = InputBg,
                BorderBrush = InputBorder,
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(10),
                Height = height,
                Padding = new Thickness(16, 0, 16, 0),
                ClipToBounds = true,
                Child = inner
            };
        }

        // ── ReadonlyField (lock ko'rinishidagi maydon) ───────
        public static Border ReadonlyField(string val, double height = 48)
        {
            var box = new TextBox
            {
                Text = val,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = Gold,
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(0),
                VerticalAlignment = VerticalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                IsReadOnly = true
            };
            return new Border
            {
                Background = InfoBg, // <-- Mavzuga mos fon
                BorderBrush = Border2,
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(10),
                Height = height,
                Padding = new Thickness(16, 0, 16, 0),
                ClipToBounds = true,
                Child = box
            };
        }

        // ── Info kartochka (hisob-kitob ko'rsatish) ─────────
        public static Border InfoCard(string icon, string label, string val, Brush valColor)
        {
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextMuted,
                Margin = new Thickness(0, 0, 0, 3)
            });
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(new TextBlock { Text = icon + " ", FontSize = 13, Foreground = valColor });
            row.Children.Add(new TextBlock
            {
                Text = val,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = valColor
            });
            sp.Children.Add(row);
            return new Border
            {
                Background = InfoBg,
                BorderBrush = Border2,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 8, 12, 8),
                Child = sp
            };
        }

        // ── Oyna qobig'ini quradi ────────────────────────────
        public static StackPanel BuildShell(Window w, string icon, string title, double width)
        {
            w.WindowStyle = WindowStyle.None;
            w.AllowsTransparency = true;
            w.Background = Brushes.Transparent;
            w.ResizeMode = ResizeMode.NoResize;
            w.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            w.SizeToContent = SizeToContent.Height;
            w.Width = width;
            w.FontFamily = new FontFamily("Segoe UI");

            var card = new Border
            {
                Background = BgDark,
                CornerRadius = new CornerRadius(18),
                BorderBrush = Border2,
                BorderThickness = new Thickness(1),
                Margin = new Thickness(14),
                Effect = new DropShadowEffect { BlurRadius = 34, ShadowDepth = 0, Opacity = 0.55, Color = Colors.Black }
            };

            var dock = new DockPanel();

            // Header
            var header = new Border
            {
                Background = Panel,
                CornerRadius = new CornerRadius(18, 18, 0, 0),
                Height = 58,
                Padding = new Thickness(20, 0, 12, 0)
            };
            DockPanel.SetDock(header, Dock.Top);
            header.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) w.DragMove(); };

            var hg = new Grid();
            var titleSp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            titleSp.Children.Add(new TextBlock { Text = icon, FontSize = 18, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
            titleSp.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.Bold, Foreground = TextPrimary, VerticalAlignment = VerticalAlignment.Center });
            hg.Children.Add(titleSp);

            var close = MakeButton("✕", Brushes.Transparent, GhostHover, TextSecond, 32, 32, 14, 8);
            close.HorizontalAlignment = HorizontalAlignment.Right;
            close.Click += (_, _) => { w.DialogResult = false; w.Close(); };
            hg.Children.Add(close);

            header.Child = hg;

            var body = new StackPanel { Margin = new Thickness(28, 20, 28, 26) };

            // Kichik monitorlarda baland modal kesilmasligi uchun — scroll qo'shamiz
            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = body
            };

            dock.Children.Add(header);
            dock.Children.Add(scroll);
            card.Child = dock;
            w.Content = card;

            // Modalni ham ekran (ish maydoni) balandligiga moslaymiz
            w.SourceInitialized += (_, _) =>
            {
                var wa = SystemParameters.WorkArea;
                w.MaxWidth = wa.Width;
                w.MaxHeight = wa.Height; // bundan baland bo'lsa, ichki scroll ishlaydi
                if (!double.IsNaN(w.Width) && w.Width > wa.Width) w.Width = wa.Width;
            };

            // Yumshoq kirish animatsiyasi + ish maydoni ichida markazlash
            w.Opacity = 0;
            w.Loaded += (_, _) =>
            {
                var wa = SystemParameters.WorkArea;
                if (w.ActualHeight > wa.Height) w.Height = wa.Height;
                w.Left = wa.Left + Math.Max(0, (wa.Width - w.ActualWidth) / 2);
                w.Top = wa.Top + Math.Max(0, (wa.Height - w.ActualHeight) / 2);

                w.BeginAnimation(UIElement.OpacityProperty,
                    new DoubleAnimation(0, 1, new Duration(TimeSpan.FromMilliseconds(180))));
            };

            return body;
        }

        public static StackPanel ButtonRow()
        {
            return new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 22, 0, 0)
            };
        }

        public static Button CancelButton(Window w)
        {
            var c = MakeButton("Bekor qilish", InputBg, InputBorder, TextSecond, 130, 44, 13);
            c.Margin = new Thickness(0, 0, 10, 0);
            c.Click += (_, _) => { w.DialogResult = false; w.Close(); };
            return c;
        }

        // ── Ajratuvchi chiziq ────────────────────────────────
        public static Border Divider()
        {
            return new Border
            {
                Height = 1,
                Background = Border2,
                Margin = new Thickness(0, 18, 0, 18)
            };
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  IOS-USLUBIDAGI SWITCH (yonga suriladigan toggle)
    //  Eski "check / ✅ Yoqilgan" tugma o'rniga — chiroyli, animatsiyali,
    //  iPhone'dagidek tugma. Bosilganda yumaloq "knob" yonga siljiydi va
    //  fon rangi yashil/kulrang bo'ladi. IsOn — holat, Toggled — o'zgarish.
    // ═══════════════════════════════════════════════════════════
    public class IosSwitch : Border
    {
        private const double TrackW = 52;
        private const double TrackH = 30;
        private const double ThumbSize = 24;
        private const double Pad = 3;
        private static readonly double Travel = TrackW - ThumbSize - Pad * 2; // 22

        private static readonly Color OnColor = Color.FromRgb(0x22, 0xC5, 0x5E);   // yashil
        private static readonly Color OffColor = Color.FromRgb(0x33, 0x41, 0x55);  // kulrang

        private readonly Border _thumb;
        private readonly TranslateTransform _move = new();
        private bool _isOn;

        // Holat o'zgarganda (foydalanuvchi bosganda) chaqiriladi.
        public event EventHandler? Toggled;

        public IosSwitch(bool initial = false)
        {
            Width = TrackW;
            Height = TrackH;
            CornerRadius = new CornerRadius(TrackH / 2);
            Cursor = Cursors.Hand;
            SnapsToDevicePixels = true;
            VerticalAlignment = VerticalAlignment.Center;
            Background = new SolidColorBrush(OffColor);

            _thumb = new Border
            {
                Width = ThumbSize,
                Height = ThumbSize,
                CornerRadius = new CornerRadius(ThumbSize / 2),
                Background = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(Pad, 0, 0, 0),
                RenderTransform = _move,
                Effect = new DropShadowEffect { BlurRadius = 5, ShadowDepth = 1, Opacity = 0.4, Color = Colors.Black }
            };
            Child = _thumb;

            MouseLeftButtonDown += (_, e) => { e.Handled = true; SetOn(!_isOn, raise: true, animate: true); };

            SetOn(initial, raise: false, animate: false);
        }

        // Kod orqali holatni o'rnatadi (Toggled hodisasi chaqirilmaydi).
        public bool IsOn
        {
            get => _isOn;
            set => SetOn(value, raise: false, animate: true);
        }

        public void SetOn(bool on, bool raise, bool animate)
        {
            bool changed = on != _isOn;
            _isOn = on;

            double toX = on ? Travel : 0;
            Color toColor = on ? OnColor : OffColor;

            if (animate)
            {
                var ease = new CubicEase { EasingMode = EasingMode.EaseInOut };
                _move.BeginAnimation(TranslateTransform.XProperty,
                    new DoubleAnimation(toX, TimeSpan.FromMilliseconds(170)) { EasingFunction = ease });

                // Fon brushini animatsiya qilish uchun "muzlatilmagan" SolidColorBrush kerak.
                if (Background is not SolidColorBrush sb || sb.IsFrozen)
                {
                    var cur = (Background as SolidColorBrush)?.Color ?? OffColor;
                    sb = new SolidColorBrush(cur);
                    Background = sb;
                }
                sb.BeginAnimation(SolidColorBrush.ColorProperty,
                    new ColorAnimation(toColor, TimeSpan.FromMilliseconds(170)));
            }
            else
            {
                _move.BeginAnimation(TranslateTransform.XProperty, null);
                _move.X = toX;
                Background = new SolidColorBrush(toColor);
            }

            if (raise && changed) Toggled?.Invoke(this, EventArgs.Empty);
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  PRODUCT DIALOG  —  Aqlli mahsulot qo'shish / tahrirlash
    // ═══════════════════════════════════════════════════════════
    public class ProductDialog : Window
    {
        private readonly ProductDto? _existing;

        // Asosiy maydonlar
        private readonly TextBox _name;

        // Barkodlar (bir mahsulot — ko'p shtrix-kod)
        private readonly System.Collections.Generic.List<string> _barcodes = new();      // joriy kodlar
        private readonly System.Collections.Generic.Dictionary<string, int> _originalBarcodes
            = new(StringComparer.OrdinalIgnoreCase);   // tahrirlashda: kod -> server Id (o'chirish uchun)
        private System.Windows.Controls.WrapPanel? _chipsPanel;
        private TextBox? _scanBox;
        private TextBlock? _barcodeEmptyHint;

        // Tur: Blok yoki Dona
        private string _unitType = "Blok";   // "Blok" | "Dona" | "Kg"
        private readonly System.Collections.Generic.List<Button> _unitChips = new();

        // Avtomatik unikal kod (faqat yangi mahsulot uchun).
        //  • dona/blok → "piece" seriyasi (1001, 1002 ...)
        //  • kg        → "kg" seriyasi (28001, 28002 ...)
        // Tur o'zgarganda (kg <-> dona/blok) kod mos seriyaga qayta yaratiladi.
        private string? _autoCode;                 // joriy avtomatik kod (chip)
        private string _autoCodeKind = "piece";    // "piece" | "kg"
        private readonly bool _autoCodeEnabled;

        // Blok-ga oid maydonlar (ularga ega panel)
        private Border? _blockPanel;
        private TextBox? _qtyInBlock;   // 1 blokda necha dona
        private TextBox? _buyPriceBlock; // 1 blok kelish narxi
        private TextBox? _sellPriceBlock; // 1 blok (optom) sotish narxi
        private TextBox? _sellPricePieceBlock; // 1 dona (chakana) sotish narxi — optomdan qimmat
        private TextBlock? _blockPriceInfo;    // optom/chakana taqqoslash va chegirma %
        private TextBox? _blockCount;   // necha blok keldi (prixod)

        // Dona-ga oid maydonlar
        private Border? _donaPanel;
        private TextBox? _donaBuyPrice;  // 1 dona kelish narxi
        private TextBox? _donaSellPrice; // 1 dona sotish narxi
        private TextBox? _donaCount;     // necha dona keldi

        // Hisob-kitob ko'rsatgichlari
        private TextBlock? _txtProfit;
        private TextBlock? _txtTanNarxi;
        private TextBlock? _txtJamiDona;
        private TextBlock? _txtJamiBlok;
        private Border? _calcSection;

        // Yangi mahsulot uchun: firma + to'lov bloki (kirim bilan birga yaratiladi)
        private FirmPaymentPanel? _firmPay;

        public ProductDialog(ProductDto? p = null, string initialBarcode = "", string? initialUnit = null)
        {
            _existing = p;

            bool isNew = p == null;

            // Yangi mahsulotda kod maydoni avtomatik to'ldiriladi — AGAR foydalanuvchi
            // skaner orqali tayyor kod bilan kelmagan bo'lsa. Skaner kodi kelsa, o'sha
            // kod ishlatiladi (avtomatik kod bermaymiz).
            _autoCodeEnabled = isNew && string.IsNullOrWhiteSpace(initialBarcode);

            // Ctrl+2 (Dona) / Ctrl+3 (Kg) yoki oddiy "Yangi mahsulot" (Blok) bilan
            // ochilganda — boshlang'ich turni tanlaymiz.
            if (isNew && !string.IsNullOrWhiteSpace(initialUnit))
                _unitType = initialUnit;

            var body = DialogKit.BuildShell(this,
                isNew ? "📦" : "✏️",
                isNew ? "Yangi mahsulot qo'shish" : "Mahsulotni tahrirlash",
                540);

            // ── 1. Shtrix-kodlar (yangi va tahrirlashda ham) ─────────
            // Bir mahsulotga bir nechta kod biriktirish mumkin. Masalan
            // "Yogurt 200gr" ning qulupnay/banan turlari — bir narx, turli kod.
            body.Children.Add(DialogKit.Label("🔖 SHTRIX-KODLAR  (bir mahsulot — ko'p kod)"));

            // Mavjud kodlarni yuklab olamiz (tahrirlash) yoki skaner kodini (yangi)
            if (p?.Barcodes != null)
            {
                foreach (var b in p.Barcodes)
                {
                    var c = (b.Code ?? "").Trim();
                    if (c.Length == 0) continue;
                    if (!_barcodes.Contains(c, StringComparer.OrdinalIgnoreCase))
                        _barcodes.Add(c);
                    _originalBarcodes[c] = b.Id;
                }
            }
            if (!string.IsNullOrWhiteSpace(initialBarcode)
                && !_barcodes.Contains(initialBarcode.Trim(), StringComparer.OrdinalIgnoreCase))
            {
                _barcodes.Add(initialBarcode.Trim());
            }

            // Skaner qatori: kod yozish/skaner qilish maydoni + "Kod qo'shish" tugmasi
            var scanRow = new Grid();
            scanRow.ColumnDefinitions.Add(new ColumnDefinition());
            scanRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var (scanBd, scanBox) = DialogKit.TextField("");
            _scanBox = scanBox;
            scanBox.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Enter) { AddBarcodeFromBox(); e.Handled = true; }
            };
            Grid.SetColumn(scanBd, 0);
            scanRow.Children.Add(scanBd);

            var addCodeBtn = DialogKit.MakeButton("➕ Kod qo'shish", DialogKit.Blue, DialogKit.BlueHover,
                Brushes.White, 150, 48, 13);
            addCodeBtn.Margin = new Thickness(10, 0, 0, 0);
            addCodeBtn.Click += (_, _) => AddBarcodeFromBox();
            Grid.SetColumn(addCodeBtn, 1);
            scanRow.Children.Add(addCodeBtn);

            body.Children.Add(scanRow);

            // Skaner qilingach yoki yozgach kodlar shu yerda "chip" bo'lib chiqadi
            _chipsPanel = new System.Windows.Controls.WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            body.Children.Add(_chipsPanel);

            _barcodeEmptyHint = new TextBlock
            {
                Text = "📷  Skanerni yoqib, mahsulot turlarini birma-bir o'qiting "
                       + "yoki kodni qo'lda kiriting va Enter bosing.",
                FontSize = 11,
                Foreground = DialogKit.TextMuted,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(2, 8, 0, 0)
            };
            body.Children.Add(_barcodeEmptyHint);

            // Yangi mahsulotda kod avtomatik beriladi — foydalanuvchiga tushuntiramiz.
            if (_autoCodeEnabled)
            {
                body.Children.Add(new TextBlock
                {
                    Text = "💡 Kod avtomatik berildi (dona/blok → 1001…, kg → 28001…). "
                         + "O'zingiznikini ishlatmoqchi bo'lsangiz — kodni ✕ bilan o'chirib, qo'lda kiriting.",
                    FontSize = 11,
                    Foreground = DialogKit.GoldHover,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(2, 6, 0, 0)
                });
            }

            RefreshBarcodeChips();

            // ── 2. Mahsulot nomi ──────────────────────────────
            body.Children.Add(DialogKit.Label("MAHSULOT NOMI"));
            var (nameBd, nameBox) = DialogKit.TextField(p?.Name ?? "");
            _name = nameBox;
            body.Children.Add(nameBd);

            // ── 3. Tur tanlash (Blok | Dona | Kg) ────────────
            body.Children.Add(DialogKit.Label("MAHSULOT TURI"));

            // Mavjud mahsulotning turini aniqlash
            if (p != null)
            {
                if (p.Unit == "kg") _unitType = "Kg";
                else if (p.QuantityInBlock <= 1 && p.Unit == "dona") _unitType = "Dona";
                else _unitType = "Blok";
            }

            var unitRow = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var ut in new[] { ("📦 Blok", "Blok"), ("🔢 Dona", "Dona"), ("⚖️ Kg", "Kg") })
            {
                var chip = new Button
                {
                    Content = ut.Item1,
                    Tag = ut.Item2,
                    Height = 42,
                    Cursor = Cursors.Hand,
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 10, 0),
                    Padding = new Thickness(18, 0, 18, 0),
                    Template = MakeChipTemplate()
                };
                chip.Click += UnitChip_Click;
                _unitChips.Add(chip);
                unitRow.Children.Add(chip);
            }
            body.Children.Add(unitRow);
            RefreshChips();

            // ── 4. Blok paneli ────────────────────────────────
            _blockPanel = new Border { Margin = new Thickness(0, 4, 0, 0) };
            var blockSp = new StackPanel();

            // 1 blokda necha dona
            blockSp.Children.Add(DialogKit.Label("1 BLOKDA NECHA DONA BOR?"));
            var (qibBd, qibBox) = DialogKit.TextField(p?.QuantityInBlock.ToString() ?? "12");
            _qtyInBlock = qibBox;
            blockSp.Children.Add(qibBd);

            // Narxlar — ikki ustun
            var priceRow1 = new Grid { Margin = new Thickness(0, 0, 0, 0) };
            priceRow1.ColumnDefinitions.Add(new ColumnDefinition());
            priceRow1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            priceRow1.ColumnDefinitions.Add(new ColumnDefinition());

            var col1 = new StackPanel();
            col1.Children.Add(DialogKit.Label("1 BLOK KELISH NARXI (so'm)"));
            var (bpBd, bpBox) = DialogKit.TextField(p?.BuyPriceBlock.ToString("F0") ?? "");
            _buyPriceBlock = bpBox;
            bpBox.TextChanged += Recalc;
            col1.Children.Add(bpBd);
            Grid.SetColumn(col1, 0); priceRow1.Children.Add(col1);

            var col2 = new StackPanel();
            col2.Children.Add(DialogKit.Label("1 BLOK SOTISH NARXI — optom (so'm)"));
            var (spBd, spBox) = DialogKit.TextField(p?.SellPriceBlock.ToString("F0") ?? "");
            _sellPriceBlock = spBox;
            spBox.TextChanged += Recalc;
            col2.Children.Add(spBd);
            Grid.SetColumn(col2, 2); priceRow1.Children.Add(col2);

            blockSp.Children.Add(priceRow1);

            // 1 DONA (CHAKANA) sotish narxi — bu optom (blok ichidagi) narxdan QIMMAT bo'lishi kerak.
            // Optom (blok) oluvchi mijoz arzonroq, dona (chakana) oluvchi qimmatroq to'laydi.
            blockSp.Children.Add(DialogKit.Label("1 DONA SOTISH NARXI — chakana (so'm)"));
            var (sppBd, sppBox) = DialogKit.TextField(
                p != null && p.QuantityInBlock > 1 ? p.SellPricePiece.ToString("F0") : "");
            _sellPricePieceBlock = sppBox;
            sppBox.TextChanged += Recalc;
            blockSp.Children.Add(sppBd);

            // Optom vs chakana taqqoslash va chegirma % (jonli ko'rinadi)
            _blockPriceInfo = new TextBlock
            {
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Foreground = DialogKit.TextMuted,
                Margin = new Thickness(2, 6, 0, 2)
            };
            blockSp.Children.Add(_blockPriceInfo);

            // Omborga necha blok keldi
            blockSp.Children.Add(DialogKit.Label("OMBORGA NECHA BLOK KELDI?"));
            var (bcBd2, bcBox2) = DialogKit.TextField(
                p != null ? (p.TotalPieces / Math.Max(1, p.QuantityInBlock)).ToString() : "");
            _blockCount = bcBox2;
            bcBox2.TextChanged += Recalc;
            blockSp.Children.Add(bcBd2);

            _blockPanel.Child = blockSp;
            body.Children.Add(_blockPanel);

            // ── 5. Dona paneli ────────────────────────────────
            _donaPanel = new Border { Margin = new Thickness(0, 4, 0, 0) };
            var donaSp = new StackPanel();

            var priceRow2 = new Grid();
            priceRow2.ColumnDefinitions.Add(new ColumnDefinition());
            priceRow2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            priceRow2.ColumnDefinitions.Add(new ColumnDefinition());

            var dCol1 = new StackPanel();
            dCol1.Children.Add(DialogKit.Label("1 DONA KELISH NARXI (so'm)"));
            var (dBuyBd, dBuyBox) = DialogKit.TextField(
                p != null && p.QuantityInBlock <= 1 ? p.BuyPriceBlock.ToString("F0") : "");
            _donaBuyPrice = dBuyBox;
            dBuyBox.TextChanged += Recalc;
            dCol1.Children.Add(dBuyBd);
            Grid.SetColumn(dCol1, 0); priceRow2.Children.Add(dCol1);

            var dCol2 = new StackPanel();
            dCol2.Children.Add(DialogKit.Label("1 DONA SOTISH NARXI (so'm)"));
            var (dSellBd, dSellBox) = DialogKit.TextField(
                p != null && p.QuantityInBlock <= 1 ? p.SellPricePiece.ToString("F0") : "");
            _donaSellPrice = dSellBox;
            dSellBox.TextChanged += Recalc;
            dCol2.Children.Add(dSellBd);
            Grid.SetColumn(dCol2, 2); priceRow2.Children.Add(dCol2);

            donaSp.Children.Add(priceRow2);

            donaSp.Children.Add(DialogKit.Label("OMBORGA NECHA DONA KELDI?"));
            var (dcBd, dcBox) = DialogKit.TextField(
                p != null && p.QuantityInBlock <= 1 ? p.TotalPieces.ToString() : "");
            _donaCount = dcBox;
            dcBox.TextChanged += Recalc;
            donaSp.Children.Add(dcBd);

            _donaPanel.Child = donaSp;
            body.Children.Add(_donaPanel);

            // ── 6. Hisob-kitob kartochkalar ───────────────────
            body.Children.Add(DialogKit.Divider());

            _calcSection = new Border { Margin = new Thickness(0, 0, 0, 0) };
            var calcSp = new StackPanel();

            var calcGrid = new Grid();
            for (int i = 0; i < 4; i++)
                calcGrid.ColumnDefinitions.Add(new ColumnDefinition());

            _txtTanNarxi = MakeCalcLabel();
            _txtProfit = MakeCalcLabel();
            _txtJamiDona = MakeCalcLabel();
            _txtJamiBlok = MakeCalcLabel();

            var c0 = BuildCalcCard("💰", "TAN NARXI (dona)", _txtTanNarxi);
            var c1 = BuildCalcCard("📈", "FOYDA %", _txtProfit);
            var c2 = BuildCalcCard("🔢", "JAMI DONA", _txtJamiDona);
            var c3 = BuildCalcCard("📦", "JAMI BLOK", _txtJamiBlok);

            c0.Margin = new Thickness(0, 0, 8, 0);
            c1.Margin = new Thickness(0, 0, 8, 0);
            c2.Margin = new Thickness(0, 0, 8, 0);

            Grid.SetColumn(c0, 0); calcGrid.Children.Add(c0);
            Grid.SetColumn(c1, 1); calcGrid.Children.Add(c1);
            Grid.SetColumn(c2, 2); calcGrid.Children.Add(c2);
            Grid.SetColumn(c3, 3); calcGrid.Children.Add(c3);

            calcSp.Children.Add(calcGrid);
            _calcSection.Child = calcSp;
            body.Children.Add(_calcSection);

            // ── 6.5 KIRIM: firma + to'lov (faqat yangi mahsulotda) ─────────────
            // Yangi mahsulot kelganda u qaysi firmadan kelgani, naqtmi yoki qarzmi —
            // shu yerda darhol qayd etiladi (alohida "kirim" qilish shart emas).
            if (isNew)
            {
                body.Children.Add(DialogKit.Divider());
                body.Children.Add(new TextBlock
                {
                    Text = "📥 KIRIM — firma va to'lov",
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    Foreground = DialogKit.TextPrimary,
                    Margin = new Thickness(2, 0, 0, 2)
                });
                body.Children.Add(new TextBlock
                {
                    Text = "Mahsulot qaysi firmadan keldi va qanday to'landi. "
                         + "Firma tanlansa — kirim avtomatik qayd etiladi.",
                    FontSize = 11,
                    Foreground = DialogKit.TextMuted,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(2, 0, 0, 4)
                });
                _firmPay = new FirmPaymentPanel(this);
                body.Children.Add(_firmPay.Root);
            }

            // ── 7. Tugmalar ───────────────────────────────────
            var row = DialogKit.ButtonRow();
            row.Children.Add(DialogKit.CancelButton(this));
            var save = DialogKit.GoldButton(
                isNew ? "✅  Saqlash" : "💾  Yangilash", 160, 44);
            save.Click += Save_Click;
            row.Children.Add(save);
            body.Children.Add(row);

            // Boshlang'ich ko'rinish
            RefreshPanels();
            Recalc(null, null);

            // Joriy turga mos kod seriyasini aniqlaymiz
            _autoCodeKind = _unitType == "Kg" ? "kg" : "piece";

            // Firmalarni yuklaymiz (yangi mahsulot kirimi uchun) va
            // avtomatik unikal kodni serverdan olib, kod maydoniga qo'yamiz.
            Loaded += async (_, _) =>
            {
                if (_firmPay != null) await _firmPay.LoadSuppliersAsync();
                if (_autoCodeEnabled) await RegenerateAutoCodeAsync();
            };
        }

        // ── Avtomatik unikal kod ────────────────────────────
        // Joriy tur (dona/blok yoki kg) uchun serverdan keyingi bo'sh kodni
        // oladi, eski avtomatik kodni almashtiradi (qo'lda qo'shilganlarga tegmaydi).
        private async Task RegenerateAutoCodeAsync()
        {
            if (!_autoCodeEnabled) return;
            string kind = _unitType == "Kg" ? "kg" : "piece";

            var res = await ApiClient.GetAsync<NextCodeDto>($"api/Products/next-code?kind={kind}");
            string newCode = (res?.Code ?? "").Trim();
            if (newCode.Length == 0) return;

            // Eski avtomatik kodni olib tashlaymiz (faqat o'zimiz qo'ygan kodni)
            if (!string.IsNullOrEmpty(_autoCode))
            {
                var old = _barcodes.FirstOrDefault(c =>
                    string.Equals(c, _autoCode, StringComparison.OrdinalIgnoreCase));
                if (old != null) _barcodes.Remove(old);
            }

            _autoCode = newCode;
            _autoCodeKind = kind;
            if (!_barcodes.Contains(newCode, StringComparer.OrdinalIgnoreCase))
                _barcodes.Insert(0, newCode);

            RefreshBarcodeChips();
        }

        // ── Barkod (chip) yordamchilari ─────────────────────
        private async void AddBarcodeFromBox()
        {
            if (_scanBox == null) return;
            var code = (_scanBox.Text ?? "").Trim();
            _scanBox.Clear();
            // Skaner uchun fokusni shu maydonda saqlaymiz — keyingi turni darhol o'qiy oladi
            _scanBox.Focus();
            if (code.Length == 0) return;
            await AddBarcodeAsync(code);
        }

        private async Task AddBarcodeAsync(string code)
        {
            code = code.Trim();
            if (code.Length == 0) return;

            // 1) Shu oynaning ichida takror kiritilmasin
            if (_barcodes.Contains(code, StringComparer.OrdinalIgnoreCase))
            {
                MessageBox.Show($"Bu kod allaqachon ro'yxatda:\n\n🔖 {code}",
                    "Takroriy kod", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // 2) Bazada BOSHQA mahsulotga biriktirilgan bo'lsa — qabul qilmaymiz.
            //    (Masalan 7707 kod boshqa mahsulotda band bo'lsa — ogohlantiramiz.)
            var owner = await ApiClient.GetAsync<ProductDto>(
                $"api/Products/barcode/{Uri.EscapeDataString(code)}");
            if (owner != null && (_existing == null || owner.Id != _existing.Id))
            {
                MessageBox.Show(
                    $"❌ Bu kod band!\n\n🔖 {code}\n\nAllaqachon '{owner.Name}' mahsulotiga biriktirilgan.\n" +
                    "Iltimos, boshqa (bo'sh) kod kiriting.",
                    "Kod band", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _barcodes.Add(code);
            RefreshBarcodeChips();
        }

        private void RemoveBarcode(string code)
        {
            var match = _barcodes.FirstOrDefault(c => string.Equals(c, code, StringComparison.OrdinalIgnoreCase));
            if (match != null) _barcodes.Remove(match);
            RefreshBarcodeChips();
        }

        private void RefreshBarcodeChips()
        {
            if (_chipsPanel == null) return;
            _chipsPanel.Children.Clear();

            foreach (var code in _barcodes)
            {
                var chip = new Border
                {
                    Background = DialogKit.InfoBg,
                    BorderBrush = DialogKit.Blue,
                    BorderThickness = new Thickness(1.2),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 5, 6, 5),
                    Margin = new Thickness(0, 0, 8, 8)
                };
                var sp = new StackPanel { Orientation = Orientation.Horizontal };
                sp.Children.Add(new TextBlock
                {
                    Text = "🔖 " + code,
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = DialogKit.TextPrimary,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 6, 0)
                });
                var del = new Button
                {
                    Content = "✕",
                    Width = 20,
                    Height = 20,
                    FontSize = 11,
                    Cursor = Cursors.Hand,
                    Background = DialogKit.RedDim,
                    Foreground = Brushes.White,
                    BorderThickness = new Thickness(0),
                    Tag = code
                };
                del.Click += (s, _) => RemoveBarcode((string)((Button)s).Tag);
                sp.Children.Add(del);
                chip.Child = sp;
                _chipsPanel.Children.Add(chip);
            }

            if (_barcodeEmptyHint != null)
                _barcodeEmptyHint.Visibility = _barcodes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        // ── Tur-chip template ───────────────────────────────
        private static ControlTemplate MakeChipTemplate()
        {
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
            border.SetBinding(Border.BackgroundProperty,
                new Binding(nameof(Control.Background))
                { RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent) });
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(cp);
            return new ControlTemplate(typeof(Button)) { VisualTree = border };
        }

        private static TextBlock MakeCalcLabel()
        {
            return new TextBlock
            {
                Text = "—",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = DialogKit.TextPrimary
            };
        }

        private static Border BuildCalcCard(string icon, string labelText, TextBlock valBlock)
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = icon + " " + labelText,
                FontSize = 9,
                FontWeight = FontWeights.SemiBold,
                Foreground = DialogKit.TextMuted,
                Margin = new Thickness(0, 0, 0, 4)
            });
            sp.Children.Add(valBlock);
            return new Border
            {
                Background = DialogKit.InfoBg,
                BorderBrush = DialogKit.Border2,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10, 12, 10),
                Child = sp
            };
        }

        private async void UnitChip_Click(object sender, RoutedEventArgs e)
        {
            _unitType = ((Button)sender).Tag as string ?? "Blok";
            RefreshChips();
            RefreshPanels();
            Recalc(null, null);

            // Tur o'zgarganda kod seriyasi ham o'zgarishi mumkin (kg <-> dona/blok):
            //   dona/blok → 1001, 1002 ...   kg → 28001, 28002 ...
            if (_autoCodeEnabled)
            {
                string newKind = _unitType == "Kg" ? "kg" : "piece";
                if (newKind != _autoCodeKind)
                    await RegenerateAutoCodeAsync();
            }
        }

        private void RefreshChips()
        {
            foreach (var chip in _unitChips)
            {
                bool sel = (chip.Tag as string) == _unitType;
                chip.Background = sel ? DialogKit.GoldGrad() : DialogKit.InputBg;
                chip.Foreground = sel
                    ? DialogKit.Dark0F
                    : DialogKit.TextSecond;
            }
        }

        private void RefreshPanels()
        {
            bool isBlok = _unitType == "Blok";
            if (_blockPanel != null) _blockPanel.Visibility = isBlok ? Visibility.Visible : Visibility.Collapsed;
            if (_donaPanel != null) _donaPanel.Visibility = !isBlok ? Visibility.Visible : Visibility.Collapsed;

            // Kg va Dona uchun Blok kartochkasini yashiramiz
            if (_txtJamiBlok != null)
            {
                var parent = _txtJamiBlok.Parent as FrameworkElement;
                if (parent?.Parent is Border bc) bc.Visibility = isBlok ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void Recalc(object? s, TextChangedEventArgs? e)
        {
            if (_txtProfit == null) return;

            if (_unitType == "Blok")
            {
                double.TryParse(_buyPriceBlock?.Text, out double buy);
                double.TryParse(_sellPriceBlock?.Text, out double sell);
                int.TryParse(_qtyInBlock?.Text, out int qib);
                int.TryParse(_blockCount?.Text, out int blokCount);
                if (qib <= 0) qib = 1;

                double tanNarxi = qib > 0 ? buy / qib : 0;
                double foydaPct = buy > 0 ? (sell - buy) / buy * 100 : 0;
                int jamiDona = blokCount * qib;
                int jamiBlok = blokCount;

                _txtTanNarxi!.Text = tanNarxi > 0 ? $"{tanNarxi:N0} so'm" : "—";
                _txtTanNarxi.Foreground = tanNarxi > 0
                    ? new SolidColorBrush(Color.FromRgb(0xFB, 0xBF, 0x24))
                    : DialogKit.TextMuted;

                _txtProfit!.Text = buy > 0 ? $"{foydaPct:+0.0;-0.0;0} %" : "—";
                _txtProfit.Foreground = foydaPct > 0
                    ? new SolidColorBrush(Color.FromRgb(0x22, 0xC5, 0x5E))
                    : foydaPct < 0
                        ? new SolidColorBrush(Color.FromRgb(0xF8, 0x71, 0x71))
                        : DialogKit.TextMuted;

                _txtJamiDona!.Text = jamiDona > 0 ? $"{jamiDona:N0} ta" : "—";
                _txtJamiDona.Foreground = jamiDona > 0
                    ? new SolidColorBrush(Color.FromRgb(0x38, 0xBD, 0xF8))
                    : DialogKit.TextMuted;

                _txtJamiBlok!.Text = jamiBlok > 0 ? $"{jamiBlok:N0} blok" : "—";
                _txtJamiBlok.Foreground = jamiBlok > 0
                    ? new SolidColorBrush(Color.FromRgb(0xFB, 0xBF, 0x24))
                    : DialogKit.TextMuted;

                // ── Optom (blok) vs chakana (dona) taqqoslash ──
                if (_blockPriceInfo != null)
                {
                    double.TryParse(_sellPricePieceBlock?.Text, out double retailPiece);
                    double optomPerPiece = qib > 0 ? sell / qib : 0;     // blok ichidagi 1 dona narxi
                    if (retailPiece <= 0) retailPiece = optomPerPiece;   // kiritilmasa optom narx olinadi

                    if (optomPerPiece > 0 && retailPiece > 0)
                    {
                        double disc = (retailPiece - optomPerPiece) / retailPiece * 100;
                        string discText = disc > 0.5
                            ? $"optomda {disc:N0}% arzon  ✅"
                            : (disc < -0.5 ? "⚠️ optom narx chakanadan QIMMAT!" : "optom = chakana (chegirma yo'q)");
                        _blockPriceInfo.Text =
                            $"🛒 Chakana 1 dona: {retailPiece:N0}    📦 Optomda 1 dona: {optomPerPiece:N0}    →  {discText}";
                        _blockPriceInfo.Foreground = disc > 0.5
                            ? new SolidColorBrush(Color.FromRgb(0x22, 0xC5, 0x5E))
                            : disc < -0.5
                                ? new SolidColorBrush(Color.FromRgb(0xF8, 0x71, 0x71))
                                : DialogKit.TextMuted;
                    }
                    else
                    {
                        _blockPriceInfo.Text = "Optom (blok) va chakana (dona) narxlarini kiriting.";
                        _blockPriceInfo.Foreground = DialogKit.TextMuted;
                    }
                }
            }
            else
            {
                double.TryParse(_donaBuyPrice?.Text, out double buy);
                double.TryParse(_donaSellPrice?.Text, out double sell);
                int.TryParse(_donaCount?.Text, out int count);

                double foydaPct = buy > 0 ? (sell - buy) / buy * 100 : 0;

                _txtTanNarxi!.Text = buy > 0 ? $"{buy:N0} so'm" : "—";
                _txtTanNarxi.Foreground = buy > 0
                    ? new SolidColorBrush(Color.FromRgb(0xFB, 0xBF, 0x24))
                    : DialogKit.TextMuted;

                _txtProfit!.Text = buy > 0 ? $"{foydaPct:+0.0;-0.0;0} %" : "—";
                _txtProfit.Foreground = foydaPct > 0
                    ? new SolidColorBrush(Color.FromRgb(0x22, 0xC5, 0x5E))
                    : foydaPct < 0
                        ? new SolidColorBrush(Color.FromRgb(0xF8, 0x71, 0x71))
                        : DialogKit.TextMuted;

                _txtJamiDona!.Text = count > 0 ? $"{count:N0} ta" : "—";
                _txtJamiDona.Foreground = count > 0
                    ? new SolidColorBrush(Color.FromRgb(0x38, 0xBD, 0xF8))
                    : DialogKit.TextMuted;

                _txtJamiBlok!.Text = "—";
                _txtJamiBlok.Foreground = DialogKit.TextMuted;
            }

            // Kirim (firma + to'lov) bloki jami summasini yangilaymiz
            _firmPay?.SetTotal(ComputeIncomeTotal());
        }

        // Kirim summasi = kelgan miqdor × xarid narxi (tanlangan turga qarab).
        private double ComputeIncomeTotal()
        {
            if (_unitType == "Blok")
            {
                double.TryParse(_buyPriceBlock?.Text, out double buy);
                int.TryParse(_blockCount?.Text, out int blokCount);
                return buy * blokCount;
            }
            double.TryParse(_donaBuyPrice?.Text, out double dBuy);
            int.TryParse(_donaCount?.Text, out int count);
            return dBuy * count;
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_name.Text))
            { MessageBox.Show("Mahsulot nomini kiriting!", "Xato", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            // Qiymatlarni yig'ish
            int qib, totalPieces;
            double buyBlock, sellBlock, sellPiece;
            string unit;
            // Kirim (Purchase) uchun: necha birlik (blok/dona/kg) va har biri necha dona
            int purchaseQty = 0, purchasePpb = 1;

            if (_unitType == "Blok")
            {
                int.TryParse(_qtyInBlock?.Text, out qib);
                if (qib <= 0) qib = 1;
                int.TryParse(_blockCount?.Text, out int blockCount);
                double.TryParse(_buyPriceBlock?.Text, out buyBlock);
                double.TryParse(_sellPriceBlock?.Text, out sellBlock);
                // Chakana (dona) narxi alohida kiritiladi — optomdan qimmat bo'lsin.
                // Agar kiritilmagan bo'lsa, eski mantiq (blok narxi / dona soni) ishlaydi.
                double.TryParse(_sellPricePieceBlock?.Text, out double retailPiece);
                sellPiece = retailPiece > 0 ? retailPiece : (qib > 0 ? sellBlock / qib : 0);
                totalPieces = blockCount * qib;
                purchaseQty = blockCount;   // necha blok keldi
                purchasePpb = qib;          // 1 blok = qib dona
                unit = "blok";
            }
            else if (_unitType == "Kg")
            {
                qib = 1;
                double.TryParse(_donaBuyPrice?.Text, out buyBlock);
                double.TryParse(_donaSellPrice?.Text, out sellBlock);
                int.TryParse(_donaCount?.Text, out int dc);
                sellPiece = sellBlock;
                totalPieces = dc;
                purchaseQty = dc;
                purchasePpb = 1;
                unit = "kg";
            }
            else // Dona
            {
                qib = 1;
                double.TryParse(_donaBuyPrice?.Text, out buyBlock);
                double.TryParse(_donaSellPrice?.Text, out sellBlock);
                int.TryParse(_donaCount?.Text, out int dc);
                sellPiece = sellBlock;
                totalPieces = dc;
                purchaseQty = dc;
                purchasePpb = 1;
                unit = "dona";
            }

            // Mavjud mahsulotda TotalPieces ni saqlaymiz (stock keyinroq qo'shiladi)
            if (_existing != null) totalPieces = _existing.TotalPieces;

            var data = new
            {
                Name = _name.Text.Trim(),
                Unit = unit,
                QuantityInBlock = qib,
                BuyPriceBlock = buyBlock,
                SellPriceBlock = sellBlock,
                SellPricePiece = sellPiece,
                // MUHIM: yangi mahsulot 0 zaxira bilan yaratiladi, so'ng kirim (addstock)
                // orqali bir marta qo'shiladi. Aks holda zaxira ikki barobar bo'lib ketardi.
                TotalPieces = _existing == null ? 0 : totalPieces
            };

            bool ok;
            int productId;
            if (_existing == null)
            {
                // Yangi mahsulot
                var created = await ApiClient.PostAsync<ProductDto>("api/Products", data);
                ok = created != null;
                productId = created?.Id ?? 0;

                // Agar yangi mahsulot va ombor soni kiritilgan bo'lsa — kirim qilamiz.
                // Firma tanlangan bo'lsa: to'liq KIRIM (Purchase) sifatida — firma, to'lov,
                // qarz va muddat bilan. Firma tanlanmasa: oddiy boshlang'ich prixod.
                if (ok && created != null && totalPieces > 0)
                {
                    if (_firmPay != null && _firmPay.HasSupplier && purchaseQty > 0)
                    {
                        var purchaseReq = new
                        {
                            SupplierId = _firmPay.SupplierId,
                            PaidSum = _firmPay.PaidSum,
                            DueDate = _firmPay.DueDate,
                            Note = "Yangi mahsulot kirimi",
                            Items = new[]
                            {
                                new
                                {
                                    ProductId = created.Id,
                                    Quantity = purchaseQty,
                                    PiecesPerBlock = purchasePpb,
                                    UnitCost = buyBlock,
                                    BuyPriceBlock = buyBlock,
                                    UpdateBuyPrice = true
                                }
                            }
                        };
                        var (pok, _, pbody) = await ApiClient.PostDetailedAsync("api/Purchases", purchaseReq);
                        if (!pok)
                            MessageBox.Show(
                                "Mahsulot saqlandi, ammo kirim (firma/to'lov) yozilmadi:\n" +
                                (string.IsNullOrWhiteSpace(pbody) ? "Noma'lum xato." : pbody),
                                "Diqqat", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                    else
                    {
                        await ApiClient.PostAsync<object>($"api/Products/{created.Id}/addstock", new
                        {
                            QuantityPieces = totalPieces,
                            BuyPriceBlock = buyBlock,
                            Note = "Boshlang'ich prixod"
                        });
                    }
                }
            }
            else
            {
                ok = await ApiClient.PutAsync<object>($"api/Products/{_existing.Id}", data) != null;
                productId = _existing.Id;
            }

            if (!ok)
            {
                MessageBox.Show("Xatolik yuz berdi!", "Xato", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Shtrix-kodlarni serverga sinxronlash (qo'shish / o'chirish)
            var failed = await SyncBarcodesAsync(productId);
            if (failed.Count > 0)
            {
                MessageBox.Show(
                    "Mahsulot saqlandi, ammo quyidagi kodlar qo'shilmadi\n" +
                    "(ular boshqa mahsulotga biriktirilgan):\n\n" + string.Join("\n", failed),
                    "Diqqat", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            DialogResult = true;
            Close();
        }

        // Joriy kodlarni server bilan moslashtiradi:
        //  • ro'yxatda yangi bo'lganlarini qo'shadi (409 bo'lsa — failed ga yozadi)
        //  • avval bor bo'lib, endi olib tashlanganlarini o'chiradi (faqat tahrirlashda)
        private async Task<System.Collections.Generic.List<string>> SyncBarcodesAsync(int productId)
        {
            var failed = new System.Collections.Generic.List<string>();
            if (productId <= 0) return failed;

            // Qo'shish
            foreach (var code in _barcodes)
            {
                if (_originalBarcodes.ContainsKey(code)) continue; // allaqachon serverda bor
                var (okAdd, _, _) = await ApiClient.PostDetailedAsync(
                    $"api/Products/{productId}/barcodes", new { Code = code });
                if (!okAdd) failed.Add($"🔖 {code}");
            }

            // O'chirish (tahrirlashda olib tashlangan kodlar)
            foreach (var kv in _originalBarcodes)
            {
                if (!_barcodes.Contains(kv.Key, StringComparer.OrdinalIgnoreCase))
                    await ApiClient.DeleteAsync($"api/Products/barcodes/{kv.Value}");
            }

            return failed;
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  STOCK DIALOG  —  Omborga kirim qo'shish
    //  Mahsulot blokli bo'lsa, kirim BLOK yoki DONA da kelishi mumkin —
    //  buxgalter qaysi birini tanlasa, o'shanga qarab hisoblanadi.
    // ═══════════════════════════════════════════════════════════
    public class StockDialog : Window
    {
        private readonly ProductDto _product;
        private readonly TextBox _qty, _price, _note;

        private readonly bool _isBlockProduct;   // Blok/Dona tanlash kerakmi
        private readonly bool _isKg;
        private string _unitMode;                 // "Blok" | "Dona" | "Kg"
        private Button? _chipBlok, _chipDona;
        private readonly TextBlock _qtyLabel, _priceLabel;

        // Firma + to'lov bloki (kirim aniq firmaga va to'lovga bog'lanadi)
        private readonly FirmPaymentPanel _firmPay;

        public StockDialog(ProductDto p)
        {
            _product = p;
            _isKg = !string.IsNullOrEmpty(p.Unit) && p.Unit.Equals("kg", StringComparison.OrdinalIgnoreCase);
            _isBlockProduct = !_isKg && p.QuantityInBlock > 1;
            _unitMode = _isKg ? "Kg" : (_isBlockProduct ? "Blok" : "Dona");

            var body = DialogKit.BuildShell(this, "📥", "Omborga kirim qo'shish", 460);

            // Mahsulot nomi kartochka
            var nameCard = new Border
            {
                Background = DialogKit.InfoBg,
                BorderBrush = DialogKit.Border2,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 12, 16, 12),
                Margin = new Thickness(0, 0, 0, 6)
            };
            var nameSp = new StackPanel();
            nameSp.Children.Add(new TextBlock
            {
                Text = "📦  " + p.Name,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = DialogKit.TextPrimary
            });
            nameSp.Children.Add(new TextBlock
            {
                Text = _isKg
                    ? $"Joriy zaxira: {p.TotalPieces} kg"
                    : $"Joriy zaxira: {p.TotalPieces} dona  •  1 blok = {p.QuantityInBlock} dona",
                FontSize = 12,
                Foreground = DialogKit.TextMuted,
                Margin = new Thickness(0, 4, 0, 0)
            });
            nameCard.Child = nameSp;
            body.Children.Add(nameCard);

            // ── Blok / Dona tanlash (faqat blokli mahsulot uchun) ──
            if (_isBlockProduct)
            {
                body.Children.Add(DialogKit.Label("KIRIM QANDAY KELDI?"));
                var chipRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
                _chipBlok = MakeUnitChip("📦 Blok", "Blok");
                _chipDona = MakeUnitChip("🔢 Dona", "Dona");
                chipRow.Children.Add(_chipBlok);
                chipRow.Children.Add(_chipDona);
                body.Children.Add(chipRow);
            }

            // Miqdor
            _qtyLabel = DialogKit.Label(QtyLabelText());
            body.Children.Add(_qtyLabel);
            var f1 = DialogKit.TextField("");
            _qty = f1.box;
            _qty.Focus();
            body.Children.Add(f1.border);

            // Xarid narxi (tanlangan birlik uchun)
            _priceLabel = DialogKit.Label(PriceLabelText());
            body.Children.Add(_priceLabel);
            var f2 = DialogKit.TextField(DefaultPriceText());
            _price = f2.box;
            _price.TextChanged += (_, _) => UpdateIncomeTotal();
            body.Children.Add(f2.border);

            // ── Firma + to'lov (naqt/qarz/muddat) ──
            body.Children.Add(DialogKit.Divider());
            body.Children.Add(new TextBlock
            {
                Text = "📥 KIRIM — firma va to'lov",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = DialogKit.TextPrimary,
                Margin = new Thickness(2, 0, 0, 2)
            });
            _firmPay = new FirmPaymentPanel(this);
            body.Children.Add(_firmPay.Root);

            body.Children.Add(DialogKit.Label("IZOH (ixtiyoriy)"));
            var f3 = DialogKit.TextField("");
            _note = f3.box;
            body.Children.Add(f3.border);

            var row = DialogKit.ButtonRow();
            row.Children.Add(DialogKit.CancelButton(this));
            var save = DialogKit.MakeButton("📥  Kirim qo'shish", DialogKit.Blue, DialogKit.BlueHover,
                Brushes.White, 170, 44, 13);
            save.Click += Save_Click;
            row.Children.Add(save);
            body.Children.Add(row);

            RefreshUnitChips();

            // Miqdor o'zgarsa — jami summa yangilanadi
            _qty.TextChanged += (_, _) => UpdateIncomeTotal();

            // Firmalarni yuklaymiz va mahsulot oxirgi marta qaysi firmadan
            // kelgan bo'lsa — o'shani avtomatik tanlaymiz (buxgalter o'zgartirishi mumkin).
            Loaded += async (_, _) =>
            {
                int? lastSupplierId = null;
                var last = await ApiClient.GetAsync<SupplierDto>($"api/Products/{_product.Id}/last-supplier");
                if (last != null && last.Id > 0) lastSupplierId = last.Id;
                await _firmPay.LoadSuppliersAsync(lastSupplierId);
                UpdateIncomeTotal();
            };
        }

        // Jami kirim summasi = miqdor × kiritilgan birlik narxi
        private void UpdateIncomeTotal()
        {
            int.TryParse(_qty.Text, out int qty);
            double price = FirmPaymentPanel.ParseNum(_price.Text);
            _firmPay.SetTotal(qty * price);
        }

        private string CurrentUnitWord() => _unitMode switch
        {
            "Kg" => "kg",
            "Dona" => "dona",
            _ => "blok"
        };

        private string QtyLabelText() => $"QANCHA {CurrentUnitWord().ToUpper()} KELDI?";

        private string PriceLabelText() => $"XARID NARXI (1 {CurrentUnitWord()}, ixtiyoriy)";

        private string DefaultPriceText()
        {
            if (_unitMode == "Dona" && _product.QuantityInBlock > 1)
                return (_product.BuyPriceBlock / _product.QuantityInBlock).ToString("F0");
            return _product.BuyPriceBlock.ToString("F0");
        }

        private Button MakeUnitChip(string text, string mode)
        {
            var chip = new Button
            {
                Content = text,
                Tag = mode,
                Height = 40,
                Cursor = Cursors.Hand,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 10, 0),
                Padding = new Thickness(20, 0, 20, 0),
                BorderThickness = new Thickness(1),
                Foreground = DialogKit.TextPrimary
            };
            chip.Click += (_, _) =>
            {
                _unitMode = mode;
                _qtyLabel.Text = QtyLabelText();
                _priceLabel.Text = PriceLabelText();
                _price.Text = DefaultPriceText();
                RefreshUnitChips();
            };
            return chip;
        }

        private void RefreshUnitChips()
        {
            void Style(Button? b, bool active)
            {
                if (b == null) return;
                b.Background = active ? DialogKit.Blue : DialogKit.InputBg;
                b.BorderBrush = active ? DialogKit.Blue : DialogKit.Border2;
                b.Foreground = active ? Brushes.White : DialogKit.TextMuted;
            }
            Style(_chipBlok, _unitMode == "Blok");
            Style(_chipDona, _unitMode == "Dona");
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(_qty.Text, out int qty) || qty <= 0)
            { MessageBox.Show("Miqdorni to'g'ri kiriting!", "Xato", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            double.TryParse(_price.Text, out double enteredPrice);

            int totalPieces;
            double buyPriceBlock; // serverga doim BLOK narxi yuboriladi (izchillik uchun)
            int purchaseQty;      // kirim uchun: necha birlik (blok/dona/kg)
            int purchasePpb;      // har bir birlik necha dona

            if (_unitMode == "Blok" && _product.QuantityInBlock > 1)
            {
                totalPieces = qty * _product.QuantityInBlock;
                buyPriceBlock = enteredPrice; // allaqachon blok narxi
                purchaseQty = qty;
                purchasePpb = _product.QuantityInBlock;
            }
            else if (_unitMode == "Dona" && _product.QuantityInBlock > 1)
            {
                totalPieces = qty; // dona soni to'g'ridan-to'g'ri
                // dona narxini blok narxiga aylantiramiz (saqlash uchun)
                buyPriceBlock = enteredPrice > 0 ? enteredPrice * _product.QuantityInBlock : 0;
                purchaseQty = qty;
                purchasePpb = 1;   // dona rejimi: har bir birlik = 1 dona
            }
            else
            {
                // Kg yoki sof dona mahsulot
                totalPieces = qty;
                buyPriceBlock = enteredPrice;
                purchaseQty = qty;
                purchasePpb = 1;
            }

            // ── Firma tanlangan bo'lsa: to'liq KIRIM (Purchase) — firma + to'lov + qarz ──
            if (_firmPay.HasSupplier)
            {
                var purchaseReq = new
                {
                    SupplierId = _firmPay.SupplierId,
                    PaidSum = _firmPay.PaidSum,
                    DueDate = _firmPay.DueDate,
                    Note = string.IsNullOrWhiteSpace(_note.Text) ? "Kirim" : _note.Text.Trim(),
                    Items = new[]
                    {
                        new
                        {
                            ProductId = _product.Id,
                            Quantity = purchaseQty,
                            PiecesPerBlock = purchasePpb,
                            UnitCost = enteredPrice,
                            BuyPriceBlock = buyPriceBlock,
                            UpdateBuyPrice = true
                        }
                    }
                };
                var (pok, _, pbody) = await ApiClient.PostDetailedAsync("api/Purchases", purchaseReq);
                if (pok) { DialogResult = true; Close(); }
                else MessageBox.Show(
                    string.IsNullOrWhiteSpace(pbody) ? "Kirimni saqlashda xatolik." : pbody,
                    "Xato", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // ── Firma tanlanmagan: oddiy prixod (eski xatti-harakat) ──
            var ok = await ApiClient.PostAsync<object>($"api/Products/{_product.Id}/addstock", new
            {
                QuantityPieces = totalPieces,
                BuyPriceBlock = buyPriceBlock,
                Note = _note.Text.Trim()
            });

            if (ok != null) { DialogResult = true; Close(); }
            else MessageBox.Show("Xatolik!", "Xato", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  CLIENT DIALOG
    // ═══════════════════════════════════════════════════════════
    public class ClientDialog : Window
    {
        private readonly TextBox _name, _phone;
        private readonly ClientDto? _existing;

        // Boshlang'ich qarz bloki (iOS switch bilan ochiladi) — firma kabi
        private readonly IosSwitch _debtSwitch;
        private readonly Border _debtPanel;
        private readonly TextBox _debtAmount;
        private readonly DatePicker _debtDue;
        private bool _debtOn;
        private bool _formatting;

        public ClientDialog(ClientDto? c = null)
        {
            _existing = c;
            bool isNew = c == null;

            var body = DialogKit.BuildShell(this,
                isNew ? "👤" : "✏️",
                isNew ? "Yangi mijoz qo'shish" : "Mijozni tahrirlash", 460);

            body.Children.Add(DialogKit.Label("MIJOZ TO'LIQ ISMI"));
            var f1 = DialogKit.TextField(c?.Name ?? "");
            _name = f1.box;
            _name.Focus();
            body.Children.Add(f1.border);

            body.Children.Add(DialogKit.Label("TELEFON RAQAMI (ixtiyoriy)"));
            var f2 = DialogKit.TextField(c?.Phone ?? "");
            _phone = f2.box;
            body.Children.Add(f2.border);

            // ── SWITCH: boshlang'ich (ilovagacha bo'lgan) qarz — firma kabi ──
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
                Text = "Ilovagacha shu mijozda qolgan eski qarz bo'lsa — yoqing.",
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
                ? "MIJOZNING JAMI QARZI (so'm)"
                : "JORIY QARZ (nasiya/to'lov orqali o'zgaradi)"));
            var fa = DialogKit.TextField(isNew ? "" : ((long)Math.Round(c!.DebtBalance)).ToString("#,0",
                System.Globalization.CultureInfo.InvariantCulture).Replace(",", " "), 44);
            _debtAmount = fa.box;
            if (!isNew) _debtAmount.IsReadOnly = true;   // tahrirlashda qarz bevosita o'zgartirilmaydi
            else _debtAmount.TextChanged += DebtAmount_Changed;
            debtSp.Children.Add(fa.border);

            debtSp.Children.Add(DialogKit.LabelCompact("QARZNI ESLATISH SANASI (ixtiyoriy)"));
            _debtDue = new DatePicker { Height = 44, FontSize = 14, SelectedDate = c?.DebtDueDate };
            debtSp.Children.Add(_debtDue);

            debtSp.Children.Add(new TextBlock
            {
                Text = isNew
                    ? "💡 Bu summa mijoz qarzi sifatida yoziladi. Sana tanlasangiz — o'sha kuni eslatma chiqadi."
                    : "💡 Sana tanlasangiz — o'sha kuni undirish eslatmasi chiqadi.",
                FontSize = 11,
                Foreground = DialogKit.TextMuted,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(2, 8, 0, 2)
            });

            _debtPanel = new Border { Child = debtSp, Margin = new Thickness(0, 6, 0, 0) };
            body.Children.Add(_debtPanel);

            // Boshlang'ich holat: mavjud mijozda qarz yoki sana bo'lsa — yoqilgan
            _debtOn = !isNew && (c!.HasDebt || c.DebtDueDate.HasValue);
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
            if (digits.Length > 0 && double.TryParse(digits, System.Globalization.NumberStyles.Integer,
                    System.Globalization.CultureInfo.InvariantCulture, out double val))
            {
                string formatted = val.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", " ");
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
            { MessageBox.Show("Mijoz ismini kiriting!"); return; }

            // Boshlang'ich qarz (faqat yangi mijozda va switch yoqilgan bo'lsa)
            double openingDebt = (_debtOn && _existing == null)
                ? FirmPaymentPanel.ParseNum(_debtAmount.Text)
                : 0;
            if (openingDebt < 0) openingDebt = 0;
            DateTime? due = _debtOn ? _debtDue.SelectedDate : null;

            bool ok;
            if (_existing == null)
            {
                var data = new
                {
                    Name = _name.Text.Trim(),
                    Phone = _phone.Text.Trim(),
                    DebtBalance = openingDebt,
                    DebtDueDate = openingDebt > 0.5 ? due : null
                };
                ok = await ApiClient.PostAsync<object>("api/Clients", data) != null;
            }
            else
            {
                var data = new
                {
                    Name = _name.Text.Trim(),
                    Phone = _phone.Text.Trim(),
                    // Qarzning o'zi nasiya/to'lov orqali boshqariladi — bu yerda faqat
                    // eslatish sanasini yangilaymiz (qarz bo'lsa).
                    DebtDueDate = (_debtOn && _existing.HasDebt) ? due : (DateTime?)null
                };
                ok = await ApiClient.PutAsync<object>($"api/Clients/{_existing.Id}", data) != null;
            }

            if (ok) { DialogResult = true; Close(); }
            else MessageBox.Show("Xatolik!", "Xato", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  CLIENT DEBT DIALOG  —  Mijoz qarzini to'lash + to'lovlar tarixi
    // ═══════════════════════════════════════════════════════════
    public class ClientDebtDialog : Window
    {
        // MainWindow shu bayroq orqali ro'yxatni yangilashni biladi
        public bool PaymentMade { get; private set; }

        private readonly ClientDto _client;
        private readonly TextBox _amount;
        private readonly TextBlock _debtNow;
        private readonly TextBlock _remainPreview;
        private readonly StackPanel _historyPanel;
        private readonly Button _payBtn;
        private bool _formatting;
        private double _currentDebt;

        public ClientDebtDialog(ClientDto client)
        {
            _client = client;
            _currentDebt = client.DebtBalance;

            var body = DialogKit.BuildShell(this, "💵", $"Qarz to'lash — {client.Name}", 460);

            // Joriy qarz kartasi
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
                Text = "JORIY QARZ",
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

            // To'lov summasi
            body.Children.Add(DialogKit.Label("TO'LANAYOTGAN SUMMA"));
            var f = DialogKit.TextField("");
            _amount = f.box;
            _amount.TextChanged += Amount_Changed;
            body.Children.Add(f.border);

            // "Hammasini to'lash" tezkor tugmasi + qoladigan qarz ko'rsatkichi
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

            // To'lovlar tarixi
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

            // Tugmalar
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
            return double.TryParse(raw, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out double v) ? v : 0;
        }

        private void Amount_Changed(object sender, TextChangedEventArgs e)
        {
            if (!_formatting)
            {
                _formatting = true;
                // Minglik bo'shliqlar bilan formatlash
                string digits = new string((_amount.Text ?? "").Where(char.IsDigit).ToArray());
                if (digits.Length > 0 && double.TryParse(digits,
                        System.Globalization.NumberStyles.Integer,
                        System.Globalization.CultureInfo.InvariantCulture, out double val))
                {
                    string formatted = val.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture)
                        .Replace(",", " ");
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
            var list = await ApiClient.GetAsync<System.Collections.Generic.List<DebtPaymentDto>>(
                $"api/Clients/{_client.Id}/payments") ?? new();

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
                    Text = $"+ {p.AmountDisplay}",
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
                MessageBox.Show("Bu mijozda qarz yo'q.", "Diqqat",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            _payBtn.IsEnabled = false;
            var (ok, _, bodyText) = await ApiClient.PostDetailedAsync(
                $"api/Clients/{_client.Id}/payments", new { Amount = amount });

            if (ok)
            {
                // Qarz holatini yangilaymiz (bazadagi haqiqiy qiymat: min(amount, debt) qo'llaniladi)
                double applied = Math.Min(amount, _currentDebt);
                _currentDebt = Math.Round(_currentDebt - applied, 2);
                _client.DebtBalance = _currentDebt;
                _debtNow.Text = $"{_currentDebt:N0} so'm";
                _amount.Text = "";
                await LoadHistoryAsync();

                MessageBox.Show(
                    $"To'lov qabul qilindi: {applied:N0} so'm\nQolgan qarz: {_currentDebt:N0} so'm",
                    "✅ Bajarildi", MessageBoxButton.OK, MessageBoxImage.Information);

                PaymentMade = true;   // MainWindow yopilgach ro'yxatni yangilaydi
            }
            else
            {
                string msg = string.IsNullOrWhiteSpace(bodyText) ? "To'lovda xatolik." : bodyText;
                MessageBox.Show(msg, "Xato", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            _payBtn.IsEnabled = true;
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  USER DIALOG  —  Xodim qo'shish / tahrirlash
    // ═══════════════════════════════════════════════════════════
    public class UserDialog : Window
    {
        private readonly TextBox _fullName, _username;
        private readonly PasswordBox _password;
        private string _role;
        private bool _isActive;
        private readonly UserDto? _existing;

        private static readonly (string value, string label)[] Roles =
        {
            ("Admin",      "🔑 Admin"),
            ("Accountant", "📊 Buxgalter"),
            ("Seller",     "🛍 Sotuvchi"),
            ("Cashier",    "💵 Kassir")
        };

        public UserDialog(UserDto? u = null)
        {
            _existing = u;
            _role = u?.Role ?? "Seller";
            _isActive = u?.IsActive ?? true;

            var body = DialogKit.BuildShell(this,
                u == null ? "👤" : "✏️",
                u == null ? "Yangi xodim qo'shish" : "Xodimni tahrirlash", 500);

            body.Children.Add(DialogKit.Label("TO'LIQ ISM"));
            var f1 = DialogKit.TextField(u?.FullName ?? "");
            _fullName = f1.box;
            body.Children.Add(f1.border);

            body.Children.Add(DialogKit.Label("USERNAME (login nomi)"));
            var f2 = DialogKit.TextField(u?.Username ?? "");
            _username = f2.box;
            body.Children.Add(f2.border);

            body.Children.Add(DialogKit.Label(u == null
                ? "PAROL"
                : "YANGI PAROL (o'zgartirmasangiz bo'sh qoldiring)"));
            var f3 = DialogKit.PasswordField();
            _password = f3.box;
            body.Children.Add(f3.border);

            // Rol "chip"lari
            body.Children.Add(DialogKit.Label("LAVOZIM"));
            var chips = new WrapPanel { Orientation = Orientation.Horizontal };
            var chipButtons = new System.Collections.Generic.List<Button>();
            foreach (var (value, label) in Roles)
            {
                var chip = new Button
                {
                    Content = label,
                    Height = 42,
                    Tag = value,
                    Cursor = Cursors.Hand,
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 10, 6),
                    Padding = new Thickness(16, 0, 16, 0),
                    Template = MakeChipTemplate()
                };
                chip.Click += (s, _) =>
                {
                    _role = value;
                    RenderChips(chipButtons);
                };
                chipButtons.Add(chip);
                chips.Children.Add(chip);
            }
            body.Children.Add(chips);
            RenderChips(chipButtons);

            // Faollik toggle
            body.Children.Add(DialogKit.Label("HOLAT"));
            var toggle = new Button
            {
                Width = 180,
                Height = 44,
                HorizontalAlignment = HorizontalAlignment.Left,
                Cursor = Cursors.Hand,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Template = MakeChipTemplate()
            };
            void RenderToggle()
            {
                toggle.Content = _isActive ? "✅  Faol xodim" : "❌  Faol emas";
                toggle.Background = _isActive ? DialogKit.Green : DialogKit.RedDim;
                toggle.Foreground = Brushes.White;
            }
            toggle.Click += (_, _) => { _isActive = !_isActive; RenderToggle(); };
            RenderToggle();
            body.Children.Add(toggle);

            var row = DialogKit.ButtonRow();
            row.Children.Add(DialogKit.CancelButton(this));
            var save = DialogKit.GoldButton(u == null ? "➕  Saqlash" : "💾  Yangilash", 150, 44);
            save.Click += Save_Click;
            row.Children.Add(save);
            body.Children.Add(row);
        }

        private static ControlTemplate MakeChipTemplate()
        {
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
            border.SetBinding(Border.BackgroundProperty,
                new Binding(nameof(Control.Background))
                { RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent) });
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(cp);
            return new ControlTemplate(typeof(Button)) { VisualTree = border };
        }

        private void RenderChips(System.Collections.Generic.List<Button> chips)
        {
            foreach (var chip in chips)
            {
                bool sel = (chip.Tag as string) == _role;
                chip.Background = sel ? DialogKit.GoldGrad() : DialogKit.InputBg;
                chip.Foreground = sel ? DialogKit.Dark0F : DialogKit.TextSecond;
            }
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_fullName.Text) || string.IsNullOrWhiteSpace(_username.Text))
            { MessageBox.Show("Ism va username to'ldirilishi shart!"); return; }
            if (_existing == null && string.IsNullOrWhiteSpace(_password.Password))
            { MessageBox.Show("Yangi xodim uchun parol kerak!"); return; }

            var data = new
            {
                FullName = _fullName.Text.Trim(),
                Username = _username.Text.Trim(),
                Password = _password.Password,
                Role = _role,
                IsActive = _isActive
            };

            bool ok = _existing == null
                ? await ApiClient.PostAsync<object>("api/Users", data) != null
                : await ApiClient.PutAsync<object>($"api/Users/{_existing.Id}", data) != null;

            if (ok) { DialogResult = true; Close(); }
            else MessageBox.Show("Xatolik! Username allaqachon mavjud bo'lishi mumkin.", "Xato",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  DASHBOARD — STAT BREAKDOWN DIALOG
    //  (Daromad / Foyda / Naqd-Plastik kartochkalari uchun)
    // ═══════════════════════════════════════════════════════════
    public class StatBreakdownDialog : Window
    {
        public StatBreakdownDialog(string icon, string title,
                                   List<(string label, string val, Brush color)> rows,
                                   List<OrderDto>? orders = null)
        {
            var body = DialogKit.BuildShell(this, icon, title, 560);

            // Asosiy ko'rsatkichlar
            foreach (var (label, val, color) in rows)
            {
                var card = new Border
                {
                    Background = DialogKit.InfoBg,
                    BorderBrush = DialogKit.Border2,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(16, 12, 16, 12),
                    Margin = new Thickness(0, 0, 0, 8)
                };
                var g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition());
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var l = new TextBlock
                {
                    Text = label,
                    FontSize = 14,
                    Foreground = DialogKit.TextSecond,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var r = new TextBlock
                {
                    Text = val,
                    FontSize = 18,
                    FontWeight = FontWeights.Bold,
                    Foreground = color,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(r, 1);
                g.Children.Add(l);
                g.Children.Add(r);
                card.Child = g;
                body.Children.Add(card);
            }

            // Buyurtmalar ro'yxati (ixtiyoriy)
            if (orders != null && orders.Count > 0)
            {
                body.Children.Add(new TextBlock
                {
                    Text = "BUYURTMALAR",
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = DialogKit.TextMuted,
                    Margin = new Thickness(2, 12, 0, 8)
                });

                var listSp = new StackPanel();
                foreach (var o in orders.Take(200))
                {
                    var row = new Border
                    {
                        Background = DialogKit.InputBg,
                        CornerRadius = new CornerRadius(8),
                        Padding = new Thickness(12, 8, 12, 8),
                        Margin = new Thickness(0, 0, 0, 6)
                    };
                    var g = new Grid();
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(50) });
                    g.ColumnDefinitions.Add(new ColumnDefinition());
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    g.Children.Add(Cell($"#{o.Id}", DialogKit.TextMuted, 12, 0));
                    var nameSp = new StackPanel();
                    nameSp.Children.Add(new TextBlock { Text = o.ClientName, FontSize = 13, Foreground = DialogKit.TextPrimary, FontWeight = FontWeights.SemiBold });
                    nameSp.Children.Add(new TextBlock { Text = o.CreatedAt.ToString("dd.MM.yyyy HH:mm"), FontSize = 11, Foreground = DialogKit.TextMuted });
                    Grid.SetColumn(nameSp, 1);
                    g.Children.Add(nameSp);
                    var amt = new TextBlock
                    {
                        Text = $"{o.PaidSum:N0} so'm",
                        FontSize = 13,
                        FontWeight = FontWeights.Bold,
                        Foreground = DialogKit.GoldHover,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    Grid.SetColumn(amt, 2);
                    g.Children.Add(amt);
                    row.Child = g;
                    listSp.Children.Add(row);
                }
                body.Children.Add(new ScrollViewer
                {
                    MaxHeight = 320,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Content = listSp
                });
            }

            var close = DialogKit.GoldButton("Yopish", 130, 44);
            close.HorizontalAlignment = HorizontalAlignment.Right;
            close.Margin = new Thickness(0, 16, 0, 0);
            close.Click += (_, _) => { DialogResult = true; Close(); };
            body.Children.Add(close);
        }

        private static TextBlock Cell(string text, Brush color, double size, int col)
        {
            var t = new TextBlock { Text = text, FontSize = size, Foreground = color, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(t, col);
            return t;
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  DASHBOARD — QARZDORLAR DIALOGI (Umumiy qarz kartochkasi)
    // ═══════════════════════════════════════════════════════════
    public class DebtorsDialog : Window
    {
        public DebtorsDialog(List<ClientDto> clients)
        {
            var body = DialogKit.BuildShell(this, "⚠️", "Qarzdor mijozlar", 540);

            var debtors = clients.Where(c => c.DebtBalance > 0.01)
                                 .OrderByDescending(c => c.DebtBalance)
                                 .ToList();

            double total = debtors.Sum(c => c.DebtBalance);

            // Umumiy qarz kartasi
            var totalCard = new Border
            {
                Background = Frozen(0x2A, 0x10, 0x10),
                BorderBrush = Frozen(0x7F, 0x1D, 0x1D),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18, 14, 18, 14),
                Margin = new Thickness(0, 0, 0, 14)
            };
            var tg = new Grid();
            tg.ColumnDefinitions.Add(new ColumnDefinition());
            tg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            tg.Children.Add(new TextBlock { Text = $"Jami {debtors.Count} ta qarzdor mijoz", FontSize = 14, Foreground = DialogKit.TextSecond, VerticalAlignment = VerticalAlignment.Center });
            var tv = new TextBlock { Text = $"{total:N0} so'm", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = Frozen(0xF8, 0x71, 0x71), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(tv, 1);
            tg.Children.Add(tv);
            totalCard.Child = tg;
            body.Children.Add(totalCard);

            if (debtors.Count == 0)
            {
                body.Children.Add(new TextBlock
                {
                    Text = "Hozircha qarzdor mijoz yo'q. ✅",
                    FontSize = 13,
                    Foreground = DialogKit.TextMuted,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 10, 0, 10)
                });
            }
            else
            {
                var listSp = new StackPanel();
                foreach (var c in debtors)
                {
                    var row = new Border
                    {
                        Background = Frozen(0x24, 0x12, 0x12),
                        BorderBrush = Frozen(0x5A, 0x1F, 0x1F),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(8),
                        Padding = new Thickness(14, 10, 14, 10),
                        Margin = new Thickness(0, 0, 0, 6)
                    };
                    var g = new Grid();
                    g.ColumnDefinitions.Add(new ColumnDefinition());
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    var info = new StackPanel();
                    info.Children.Add(new TextBlock { Text = "👤 " + c.Name, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = DialogKit.TextPrimary });
                    info.Children.Add(new TextBlock { Text = string.IsNullOrWhiteSpace(c.Phone) ? "telefon yo'q" : "📞 " + c.Phone, FontSize = 11, Foreground = DialogKit.TextMuted, Margin = new Thickness(0, 3, 0, 0) });
                    g.Children.Add(info);
                    var debt = new TextBlock
                    {
                        Text = $"{c.DebtBalance:N0} so'm",
                        FontSize = 15,
                        FontWeight = FontWeights.Bold,
                        Foreground = Frozen(0xF8, 0x71, 0x71),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    Grid.SetColumn(debt, 1);
                    g.Children.Add(debt);
                    row.Child = g;
                    listSp.Children.Add(row);
                }
                body.Children.Add(new ScrollViewer
                {
                    MaxHeight = 360,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Content = listSp
                });
            }

            var close = DialogKit.GoldButton("Yopish", 130, 44);
            close.HorizontalAlignment = HorizontalAlignment.Right;
            close.Margin = new Thickness(0, 16, 0, 0);
            close.Click += (_, _) => { DialogResult = true; Close(); };
            body.Children.Add(close);
        }

        private static Brush Frozen(byte r, byte g, byte b)
        {
            var br = new SolidColorBrush(Color.FromRgb(r, g, b));
            br.Freeze();
            return br;
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  KIRIMLAR TARIXI DIALOGI (mahsulot bo'yicha)
    // ═══════════════════════════════════════════════════════════
    public class StockHistoryDialog : Window
    {
        public StockHistoryDialog(ProductDto product, List<StockEntryDto> entries)
        {
            var body = DialogKit.BuildShell(this, "📜", "Kirimlar tarixi", 540);

            body.Children.Add(new Border
            {
                Background = DialogKit.InfoBg,
                BorderBrush = DialogKit.Border2,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 12, 16, 12),
                Margin = new Thickness(0, 0, 0, 12),
                Child = new TextBlock
                {
                    Text = "📦  " + product.Name,
                    FontSize = 15,
                    FontWeight = FontWeights.Bold,
                    Foreground = DialogKit.TextPrimary
                }
            });

            if (entries == null || entries.Count == 0)
            {
                body.Children.Add(new TextBlock
                {
                    Text = "Bu mahsulot uchun kirimlar tarixi topilmadi.",
                    FontSize = 13,
                    Foreground = DialogKit.TextMuted,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 10, 0, 10)
                });
            }
            else
            {
                var listSp = new StackPanel();
                foreach (var s in entries)
                {
                    var row = new Border
                    {
                        Background = DialogKit.InputBg,
                        CornerRadius = new CornerRadius(8),
                        Padding = new Thickness(14, 10, 14, 10),
                        Margin = new Thickness(0, 0, 0, 6)
                    };
                    var g = new Grid();
                    g.ColumnDefinitions.Add(new ColumnDefinition());
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    var info = new StackPanel();
                    info.Children.Add(new TextBlock { Text = $"➕ {s.QuantityAdded:N0} dona qo'shildi", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = DialogKit.GreenHover });
                    var sub = "🕐 " + s.CreatedDisplay;
                    if (!string.IsNullOrWhiteSpace(s.Note)) sub += "   •   " + s.Note;
                    info.Children.Add(new TextBlock { Text = sub, FontSize = 11, Foreground = DialogKit.TextMuted, Margin = new Thickness(0, 3, 0, 0) });
                    g.Children.Add(info);
                    if (s.BuyPrice > 0)
                    {
                        var price = new TextBlock
                        {
                            Text = $"{s.BuyPrice:N0} so'm",
                            FontSize = 13,
                            Foreground = DialogKit.GoldHover,
                            VerticalAlignment = VerticalAlignment.Center
                        };
                        Grid.SetColumn(price, 1);
                        g.Children.Add(price);
                    }
                    row.Child = g;
                    listSp.Children.Add(row);
                }
                body.Children.Add(new ScrollViewer
                {
                    MaxHeight = 360,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Content = listSp
                });
            }

            var close = DialogKit.GoldButton("Yopish", 130, 44);
            close.HorizontalAlignment = HorizontalAlignment.Right;
            close.Margin = new Thickness(0, 16, 0, 0);
            close.Click += (_, _) => { DialogResult = true; Close(); };
            body.Children.Add(close);
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  MAHSULOT FIRMA TARIXI DIALOGI (mahsulot qaysi firmalardan kelgan)
    //  Mahsulotlar ro'yxatidagi "FIRMA" ustunining 🏢 tugmasi ochadi.
    //  Har bir kirim: firma nomi (+ tel), sana, soni (blok/dona), 1 birlik narxi.
    // ═══════════════════════════════════════════════════════════
    public class ProductSupplierHistoryDialog : Window
    {
        public ProductSupplierHistoryDialog(ProductDto product, List<ProductSupplierDto> rows)
        {
            var body = DialogKit.BuildShell(this, "🏢", "Mahsulot qaysi firmalardan kelgan", 560);

            body.Children.Add(new Border
            {
                Background = DialogKit.InfoBg,
                BorderBrush = DialogKit.Border2,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 12, 16, 12),
                Margin = new Thickness(0, 0, 0, 12),
                Child = new TextBlock
                {
                    Text = "📦  " + product.Name,
                    FontSize = 15,
                    FontWeight = FontWeights.Bold,
                    Foreground = DialogKit.TextPrimary
                }
            });

            if (rows == null || rows.Count == 0)
            {
                body.Children.Add(new TextBlock
                {
                    Text = "Bu mahsulot hali biror firmadan kirim qilinmagan.",
                    FontSize = 13,
                    Foreground = DialogKit.TextMuted,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 10, 0, 10)
                });
            }
            else
            {
                bool first = true;
                var listSp = new StackPanel();
                foreach (var s in rows)
                {
                    var row = new Border
                    {
                        Background = DialogKit.InputBg,
                        BorderBrush = first ? DialogKit.Gold : DialogKit.Border2,
                        BorderThickness = new Thickness(first ? 1.5 : 1),
                        CornerRadius = new CornerRadius(8),
                        Padding = new Thickness(14, 10, 14, 10),
                        Margin = new Thickness(0, 0, 0, 6)
                    };

                    var g = new Grid();
                    g.ColumnDefinitions.Add(new ColumnDefinition());
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    var info = new StackPanel();
                    var nameRow = new StackPanel { Orientation = Orientation.Horizontal };
                    nameRow.Children.Add(new TextBlock
                    {
                        Text = "🏢 " + s.SupplierName,
                        FontSize = 14,
                        FontWeight = FontWeights.Bold,
                        Foreground = DialogKit.TextPrimary
                    });
                    if (first)
                        nameRow.Children.Add(new TextBlock
                        {
                            Text = "  • oxirgi",
                            FontSize = 11,
                            FontWeight = FontWeights.SemiBold,
                            Foreground = DialogKit.Gold,
                            VerticalAlignment = VerticalAlignment.Center
                        });
                    info.Children.Add(nameRow);

                    var sub = "🕐 " + s.CreatedDisplay + "   •   📦 " + s.QtyDisplay;
                    if (!string.IsNullOrWhiteSpace(s.SupplierPhone))
                        sub += "   •   📞 " + s.SupplierPhone;
                    info.Children.Add(new TextBlock
                    {
                        Text = sub,
                        FontSize = 11.5,
                        Foreground = DialogKit.TextMuted,
                        Margin = new Thickness(0, 3, 0, 0)
                    });
                    g.Children.Add(info);

                    var priceSp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                    priceSp.Children.Add(new TextBlock
                    {
                        Text = $"{s.UnitCost:N0} so'm",
                        FontSize = 13,
                        FontWeight = FontWeights.Bold,
                        Foreground = DialogKit.GoldHover,
                        TextAlignment = TextAlignment.Right
                    });
                    priceSp.Children.Add(new TextBlock
                    {
                        Text = $"jami: {s.LineTotal:N0}",
                        FontSize = 10.5,
                        Foreground = DialogKit.TextMuted,
                        TextAlignment = TextAlignment.Right,
                        Margin = new Thickness(0, 2, 0, 0)
                    });
                    Grid.SetColumn(priceSp, 1);
                    g.Children.Add(priceSp);

                    row.Child = g;
                    listSp.Children.Add(row);
                    first = false;
                }
                body.Children.Add(new ScrollViewer
                {
                    MaxHeight = 380,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Content = listSp
                });
            }

            var close = DialogKit.GoldButton("Yopish", 130, 44);
            close.HorizontalAlignment = HorizontalAlignment.Right;
            close.Margin = new Thickness(0, 16, 0, 0);
            close.Click += (_, _) => { DialogResult = true; Close(); };
            body.Children.Add(close);
        }
    }
    // ═══════════════════════════════════════════════════════════
    public class OrderReceiptDialog : Window
    {
        public OrderReceiptDialog(OrderDto order)
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            SizeToContent = SizeToContent.Height;
            Width = 420;
            MaxHeight = 760;
            FontFamily = new FontFamily("Segoe UI");

            var card = new Border
            {
                Background = DialogKit.BgDark,
                CornerRadius = new CornerRadius(18),
                BorderBrush = DialogKit.Border2,
                BorderThickness = new Thickness(1),
                Margin = new Thickness(14),
                Effect = new DropShadowEffect { BlurRadius = 34, ShadowDepth = 0, Opacity = 0.55, Color = Colors.Black }
            };

            var dock = new DockPanel();

            // Header (drag + close)
            var header = new Border
            {
                Background = DialogKit.Panel,
                CornerRadius = new CornerRadius(18, 18, 0, 0),
                Height = 58,
                Padding = new Thickness(20, 0, 12, 0)
            };
            DockPanel.SetDock(header, Dock.Top);
            header.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
            var hg = new Grid();
            var titleSp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            titleSp.Children.Add(new TextBlock { Text = "🧾", FontSize = 18, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
            titleSp.Children.Add(new TextBlock { Text = $"Buyurtma #{order.Id} — chek", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = DialogKit.TextPrimary, VerticalAlignment = VerticalAlignment.Center });
            hg.Children.Add(titleSp);
            var close = DialogKit.MakeButton("✕", Brushes.Transparent, DialogKit.RedDim, DialogKit.TextSecond, 32, 32, 14, 8);
            close.HorizontalAlignment = HorizontalAlignment.Right;
            close.Click += (_, _) => Close();
            hg.Children.Add(close);
            header.Child = hg;
            dock.Children.Add(header);

            // Scrollable body with white receipt
            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Margin = new Thickness(20, 16, 20, 20),
                Content = BuildReceipt(order)
            };
            dock.Children.Add(scroll);

            card.Child = dock;
            Content = card;
        }

        private static FrameworkElement BuildReceipt(OrderDto order)
        {
            var black = Brushes.Black;
            var gray = new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55));

            var paper = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(20),
                SnapsToDevicePixels = true
            };
            var sp = new StackPanel();

            void Center(string text, double size, FontWeight w, Brush? c = null)
                => sp.Children.Add(new TextBlock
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

            void Dashed() => sp.Children.Add(new TextBlock
            {
                Text = new string('-', 40),
                Foreground = gray,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 12,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 4, 0, 4)
            });

            void Row(string left, string right, bool bold = false, Brush? c = null)
            {
                var g = new Grid { Margin = new Thickness(0, 1, 0, 1) };
                g.ColumnDefinitions.Add(new ColumnDefinition());
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.Children.Add(new TextBlock { Text = left, FontSize = 13, Foreground = c ?? black, FontFamily = new FontFamily("Consolas"), FontWeight = bold ? FontWeights.Bold : FontWeights.Normal });
                var r = new TextBlock { Text = right, FontSize = 13, Foreground = c ?? black, FontFamily = new FontFamily("Consolas"), TextAlignment = TextAlignment.Right, FontWeight = bold ? FontWeights.Bold : FontWeights.Normal };
                Grid.SetColumn(r, 1);
                g.Children.Add(r);
                sp.Children.Add(g);
            }

            Center("JESKO SAVDO", 21, FontWeights.Black);
            Center("Savdo cheki", 12, FontWeights.Normal, gray);
            Dashed();

            Row("Chek #:", order.Id.ToString(), true);
            Row("Sana:", order.CreatedAt.ToString("dd.MM.yyyy HH:mm"));
            Row("Sotuvchi:", order.SellerName);
            Row("Kassir:", order.CashierName);
            Row("Mijoz:", order.ClientName);
            Row("Holat:", order.Status == "Paid" ? "To'langan" : order.Status == "Debt" ? "Qarz" : order.Status);
            Dashed();

            Center("MAHSULOTLAR", 12, FontWeights.Bold, gray);
            foreach (var it in order.Items)
            {
                var name = it.Product?.Name ?? $"#{it.ProductId}";
                sp.Children.Add(new TextBlock
                {
                    Text = name,
                    FontSize = 13,
                    Foreground = black,
                    FontFamily = new FontFamily("Consolas"),
                    FontWeight = FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 3, 0, 0)
                });
                if (it.HasDiscount)
                    Row($"  asl: {it.EffectiveOriginalPrice:N0}", $"−{it.DiscountPercent:0.#}%", false, gray);
                Row($"  {it.Quantity} x {it.Price:N0}", $"{it.Total:N0}");
            }
            Dashed();

            // Chegirma jami (bo'lsa)
            double origTotal = order.Items.Sum(i => i.EffectiveOriginalPrice * i.Quantity);
            double discTotal = order.Items.Sum(i => i.LineDiscount);
            if (discTotal > 0.5)
            {
                Row("Chegirmasiz jami:", $"{origTotal:N0} so'm");
                Row("Chegirma (skidka):", $"−{discTotal:N0} so'm", true,
                    new SolidColorBrush(Color.FromRgb(0xC6, 0x7C, 0x00)));
            }

            Row("JAMI:", $"{order.TotalSum:N0} so'm", true);
            Row($"To'landi ({(IsCash(order.PaymentType) ? "Naqd" : "Plastik")}):", $"{order.PaidSum:N0} so'm", true);
            if (order.Debt > 0.01)
                Row("QARZ:", $"{order.Debt:N0} so'm", true, new SolidColorBrush(Color.FromRgb(0xC0, 0x20, 0x20)));
            // Vozvrat bo'lgan bo'lsa — qaytarilgan va sof savdo
            if (order.HasReturn)
            {
                Row("Qaytarilgan (vozvrat):", $"−{order.ReturnedSum:N0} so'm", true,
                    new SolidColorBrush(Color.FromRgb(0xC0, 0x20, 0x20)));
                Row("Sof savdo (qoldi):", $"{order.NetTotal:N0} so'm", true);
            }
            Dashed();

            Center("Xaridingiz uchun rahmat! 🙏", 13, FontWeights.SemiBold);
            Center("www.jesko.uz", 11, FontWeights.Normal, gray);

            paper.Child = sp;
            return paper;
        }

        private static bool IsCash(string? pt) =>
            pt != null && (pt.Equals("Cash", StringComparison.OrdinalIgnoreCase) || pt.StartsWith("Naq", StringComparison.OrdinalIgnoreCase));
    }

    // ═══════════════════════════════════════════════════════════
    //  BAZANI TOZALASH (Factory reset) — ko'p bosqichli tekshiruv
    //  Karra → robot tekshiruvi → yakuniy tasdiq → loading → natija
    // ═══════════════════════════════════════════════════════════
    public class DatabaseResetDialog : Window
    {
        public bool ResetCompleted { get; private set; }

        private readonly StackPanel _body;
        private readonly Random _rnd = new();
        private int _a, _b, _target;

        public DatabaseResetDialog()
        {
            _body = DialogKit.BuildShell(this, "🧹", "Bazani tozalash", 480);
            StepKarra();
        }

        // ── 1-bosqich: karra (ko'paytirish) ──
        private void StepKarra()
        {
            _a = _rnd.Next(6, 13);
            _b = _rnd.Next(4, 10);

            var q = new TextBlock
            {
                Text = $"{_a}  ×  {_b}  =  ?",
                FontSize = 30,
                FontWeight = FontWeights.Black,
                Foreground = DialogKit.GoldHover,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 12, 0, 14)
            };
            var (bd, box) = DialogKit.TextField("");
            var err = ErrLabel();

            void Go()
            {
                var digits = new string((box.Text ?? "").Where(char.IsDigit).ToArray());
                if (int.TryParse(digits, out int v) && v == _a * _b)
                    StepCaptcha();
                else
                {
                    err.Text = "❌ Noto'g'ri javob. Qaytadan urinib ko'ring.";
                    err.Visibility = Visibility.Visible;
                    box.Text = "";
                    box.Focus();
                }
            }

            var next = DialogKit.GoldButton("Davom etish  ▶", 170, 46);
            next.Click += (_, _) => Go();
            box.KeyDown += (_, e) => { if (e.Key == Key.Enter) Go(); };

            SetBody(
                StepBadge("1 / 3"),
                Head("Xavfsizlik tekshiruvi"),
                Para("Davom etish uchun quyidagi misolni yeching:"),
                q, bd, err,
                Row(DialogKit.CancelButton(this), next));

            Loaded += (_, _) => box.Focus();
        }

        // ── 2-bosqich: robot emasligini tasdiqlash (raqamni tanlash) ──
        private void StepCaptcha()
        {
            _target = _rnd.Next(11, 100);
            var set = new HashSet<int> { _target };
            while (set.Count < 6) set.Add(_rnd.Next(11, 100));
            var nums = set.OrderBy(_ => _rnd.Next()).ToList();

            var wrap = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 4) };
            foreach (var n in nums)
            {
                var b = DialogKit.MakeButton(n.ToString(), DialogKit.InputBg, DialogKit.BlueHover,
                    DialogKit.TextPrimary, 86, 58, 21, 12);
                b.Margin = new Thickness(6);
                int val = n;
                b.Click += (_, _) =>
                {
                    if (val == _target) StepConfirm();
                    else StepCaptcha();   // noto'g'ri — yangi misol
                };
                wrap.Children.Add(b);
            }

            SetBody(
                StepBadge("2 / 3"),
                Head("Robot emasligingizni tasdiqlang"),
                Para($"Quyidagi tugmalardan  {_target}  raqamini toping va bosing:"),
                wrap,
                Row(DialogKit.CancelButton(this)));
        }

        // ── 3-bosqich: yakuniy tasdiq ──
        private void StepConfirm()
        {
            var list = new StackPanel();
            list.Children.Add(new TextBlock
            {
                Text = "Quyidagi BARCHA ma'lumotlar butunlay o'chiriladi:",
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0xFC, 0xA5, 0xA5)),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8)
            });
            foreach (var item in new[]
            {
                "• Xodimlar (Admin, Buxgalter, Sotuvchi, Kassir)",
                "• Mijozlar va ularning qarzlari",
                "• Mahsulotlar va ombor (stok)",
                "• Kirimlar (prixod) tarixi",
                "• Barcha buyurtmalar va savdo tarixi"
            })
            {
                list.Children.Add(new TextBlock
                {
                    Text = item,
                    FontSize = 13,
                    Foreground = DialogKit.TextSecond,
                    Margin = new Thickness(0, 0, 0, 3)
                });
            }

            var warn = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x2A, 0x10, 0x10)),
                BorderBrush = DialogKit.RedDim,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(0, 6, 0, 10),
                Child = list
            };

            var note = new TextBlock
            {
                Text = "⚠️ Bu amalni ortga qaytarib bo'lmaydi!",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0xF8, 0x71, 0x71)),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(2, 0, 0, 4)
            };

            var no = DialogKit.MakeButton("Yo'q, bekor qilish", DialogKit.InputBg, DialogKit.InputBorder,
                DialogKit.TextSecond, 160, 48, 13);
            no.Click += (_, _) => { DialogResult = false; Close(); };

            var yes = DialogKit.MakeButton("🗑  Ha, hammasini tozalash",
                new SolidColorBrush(Color.FromRgb(0xB9, 0x1C, 0x1C)),
                new SolidColorBrush(Color.FromRgb(0xDC, 0x26, 0x26)),
                Brushes.White, 230, 48, 13);
            yes.Click += (_, _) => DoReset();

            SetBody(StepBadge("3 / 3"), Head("Yakuniy tasdiqlash"), warn, note, Row(no, yes));
        }

        // ── Loading + serverga so'rov ──
        private async void DoReset()
        {
            var grid = new Grid { Width = 64, Height = 64, HorizontalAlignment = HorizontalAlignment.Center };
            grid.Children.Add(new System.Windows.Shapes.Ellipse
            {
                Width = 64,
                Height = 64,
                Stroke = new SolidColorBrush(Color.FromRgb(0x23, 0x31, 0x4E)),
                StrokeThickness = 6
            });
            var rot = new RotateTransform(0);
            var arc = new System.Windows.Shapes.Ellipse
            {
                Width = 64,
                Height = 64,
                Stroke = DialogKit.Gold,
                StrokeThickness = 6,
                StrokeDashArray = new DoubleCollection(new double[] { 3, 1.2 }),
                StrokeDashCap = PenLineCap.Round,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = rot
            };
            grid.Children.Add(arc);

            var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 14, 0, 6) };
            sp.Children.Add(grid);
            sp.Children.Add(new TextBlock
            {
                Text = "Barcha ma'lumotlar o'chirilmoqda, iltimos kuting...",
                FontSize = 13,
                Foreground = DialogKit.TextSecond,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 18, 0, 0),
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center
            });

            SetBody(Head("Tozalanmoqda..."), sp);
            rot.BeginAnimation(RotateTransform.AngleProperty,
                new DoubleAnimation(0, 360, new Duration(TimeSpan.FromSeconds(0.9)))
                { RepeatBehavior = RepeatBehavior.Forever });

            bool ok;
            try { ok = await ApiClient.PostVoidAsync("api/Admin/reset", new { ConfirmKey = "7707" }); }
            catch { ok = false; }

            await System.Threading.Tasks.Task.Delay(900); // animatsiya ko'rinishi uchun

            if (ok) StepSuccess();
            else StepError();
        }

        // ── Muvaffaqiyat ──
        private void StepSuccess()
        {
            var ok = DialogKit.GoldButton("Tushunarli", 170, 46);
            ok.Click += (_, _) => { ResetCompleted = true; DialogResult = true; Close(); };

            SetBody(
                new TextBlock { Text = "✅", FontSize = 56, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 10) },
                new TextBlock
                {
                    Text = "Tayyor!",
                    FontSize = 20,
                    FontWeight = FontWeights.Bold,
                    Foreground = DialogKit.TextPrimary,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 8)
                },
                new TextBlock
                {
                    Text = "Barcha ma'lumotlar to'liq tozalandi — o'zingizning buyrug'ingiz bilan.",
                    FontSize = 13,
                    Foreground = DialogKit.TextSecond,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 6)
                },
                Row(ok));
        }

        // ── Xatolik ──
        private void StepError()
        {
            var close = DialogKit.MakeButton("Yopish", DialogKit.InputBg, DialogKit.InputBorder,
                DialogKit.TextSecond, 150, 46, 13);
            close.Click += (_, _) => { DialogResult = false; Close(); };

            SetBody(
                new TextBlock { Text = "❌", FontSize = 54, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 10) },
                new TextBlock
                {
                    Text = "Xatolik yuz berdi",
                    FontSize = 18,
                    FontWeight = FontWeights.Bold,
                    Foreground = DialogKit.TextPrimary,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 8)
                },
                new TextBlock
                {
                    Text = "Server bilan aloqa yo'q yoki ruxsat berilmadi. Iltimos, API ishlayotganini tekshirib qaytadan urinib ko'ring.",
                    FontSize = 13,
                    Foreground = DialogKit.TextSecond,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 6)
                },
                Row(close));
        }

        // ── Yordamchi metodlar ──
        private void SetBody(params UIElement[] items)
        {
            _body.Children.Clear();
            foreach (var i in items) _body.Children.Add(i);
        }

        private static TextBlock Head(string t) => new TextBlock
        {
            Text = t,
            FontSize = 17,
            FontWeight = FontWeights.Bold,
            Foreground = DialogKit.TextPrimary,
            Margin = new Thickness(0, 0, 0, 6),
            TextWrapping = TextWrapping.Wrap
        };

        private static TextBlock Para(string t) => new TextBlock
        {
            Text = t,
            FontSize = 13,
            Foreground = DialogKit.TextSecond,
            Margin = new Thickness(0, 0, 0, 4),
            TextWrapping = TextWrapping.Wrap
        };

        private static Border StepBadge(string t) => new Border
        {
            Background = DialogKit.InfoBg,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 4, 10, 4),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 0, 0, 12),
            Child = new TextBlock { Text = "Bosqich  " + t, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = DialogKit.Gold }
        };

        private static TextBlock ErrLabel() => new TextBlock
        {
            FontSize = 12,
            Foreground = DialogKit.Red,
            Margin = new Thickness(2, 8, 0, 0),
            Visibility = Visibility.Collapsed,
            TextWrapping = TextWrapping.Wrap
        };

        private static StackPanel Row(params Button[] btns)
        {
            var r = DialogKit.ButtonRow();
            foreach (var b in btns)
            {
                b.Margin = new Thickness(10, 0, 0, 0);
                r.Children.Add(b);
            }
            return r;
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  MIJOZ TARIXI / QARZLARI DIALOGI (Kassir uchun)
    //  Mijoz "men qachon nima olganman / qarzim qanaqa?" desa — kassir
    //  shu oynani ochib: joriy qarz, qarz to'lovlari tarixi va barcha
    //  buyurtmalarni (sana, vaqt, sotuvchi, kassir, mahsulotlar) ko'rsatadi.
    // ═══════════════════════════════════════════════════════════
    public class ClientHistoryDialog : Window
    {
        private readonly ClientDto _client;
        private readonly StackPanel _ordersPanel;
        private readonly StackPanel _paymentsPanel;

        public ClientHistoryDialog(ClientDto client)
        {
            _client = client;
            var body = DialogKit.BuildShell(this, "📜", $"Mijoz tarixi — {client.Name}", 600);

            // Joriy qarz kartasi
            var debtCard = new Border
            {
                Background = client.HasDebt ? DialogKit.RedDim : DialogKit.InfoBg,
                BorderBrush = DialogKit.Border2,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18, 14, 18, 14),
                Margin = new Thickness(0, 4, 0, 12)
            };
            var dg = new Grid();
            dg.ColumnDefinitions.Add(new ColumnDefinition());
            dg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            dg.Children.Add(new TextBlock
            {
                Text = "JORIY QARZ",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = DialogKit.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            });
            var dv = new TextBlock
            {
                Text = client.HasDebt ? $"{client.DebtBalance:N0} so'm" : "Qarzsiz ✅",
                FontSize = 20,
                FontWeight = FontWeights.Black,
                Foreground = client.HasDebt ? Brushes.White : DialogKit.GreenHover,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(dv, 1);
            dg.Children.Add(dv);
            debtCard.Child = dg;
            body.Children.Add(debtCard);

            // Qarz to'lovlari bo'limi
            body.Children.Add(DialogKit.Label("💵 QARZ TO'LOVLARI TARIXI"));
            _paymentsPanel = new StackPanel();
            _paymentsPanel.Children.Add(LoadingText());
            body.Children.Add(new ScrollViewer
            {
                MaxHeight = 170,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = _paymentsPanel
            });

            // Buyurtmalar bo'limi
            body.Children.Add(DialogKit.Label("🧾 OLINGAN BUYURTMALAR (qachon, nima, kim)"));
            _ordersPanel = new StackPanel();
            _ordersPanel.Children.Add(LoadingText());
            body.Children.Add(new ScrollViewer
            {
                MaxHeight = 280,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = _ordersPanel
            });

            var close = DialogKit.GoldButton("Yopish", 130, 44);
            close.HorizontalAlignment = HorizontalAlignment.Right;
            close.Margin = new Thickness(0, 16, 0, 0);
            close.Click += (_, _) => { DialogResult = true; Close(); };
            body.Children.Add(close);

            Loaded += async (_, _) => await LoadAsync();
        }

        private static TextBlock LoadingText() => new TextBlock
        {
            Text = "Yuklanmoqda...",
            FontSize = 12,
            Foreground = DialogKit.TextMuted,
            Margin = new Thickness(2, 4, 0, 0)
        };

        private async Task LoadAsync()
        {
            // ── Qarz to'lovlari ──
            var payments = await ApiClient.GetAsync<List<DebtPaymentDto>>(
                $"api/Clients/{_client.Id}/payments") ?? new();
            _paymentsPanel.Children.Clear();
            if (payments.Count == 0)
            {
                _paymentsPanel.Children.Add(EmptyText("Hozircha qarz to'lovlari yo'q."));
            }
            else
            {
                foreach (var p in payments)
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
                    left.Children.Add(new TextBlock { Text = $"+ {p.AmountDisplay}", FontSize = 14, FontWeight = FontWeights.Bold, Foreground = DialogKit.GreenHover });
                    left.Children.Add(new TextBlock { Text = p.DateDisplay, FontSize = 11, Foreground = DialogKit.TextMuted });
                    if (p.HasNote)
                        left.Children.Add(new TextBlock { Text = "📝 " + p.NoteDisplay, FontSize = 11, Foreground = DialogKit.TextSecond, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 8, 0) });
                    g.Children.Add(left);
                    var right = new TextBlock { Text = $"Qoldiq: {p.RemainingDisplay}", FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = p.RemainingAfter > 0.5 ? DialogKit.Red : DialogKit.TextMuted, VerticalAlignment = VerticalAlignment.Center };
                    Grid.SetColumn(right, 1);
                    g.Children.Add(right);
                    rowBd.Child = g;
                    _paymentsPanel.Children.Add(rowBd);
                }
            }

            // ── Buyurtmalar ──
            var orders = await ApiClient.GetAsync<List<OrderDto>>(
                $"api/Orders/client/{_client.Id}") ?? new();
            _ordersPanel.Children.Clear();
            if (orders.Count == 0)
            {
                _ordersPanel.Children.Add(EmptyText("Bu mijoz uchun buyurtmalar topilmadi."));
                return;
            }

            foreach (var o in orders)
            {
                var card = new Border
                {
                    Background = DialogKit.InputBg,
                    BorderBrush = DialogKit.Border2,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(14, 10, 14, 10),
                    Margin = new Thickness(0, 0, 0, 8)
                };
                var sp = new StackPanel();

                // Sarlavha qatori: #id + sana/vaqt + holat + summa
                var head = new Grid();
                head.ColumnDefinitions.Add(new ColumnDefinition());
                head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var hleft = new StackPanel();
                hleft.Children.Add(new TextBlock
                {
                    Text = $"🧾 #{o.Id}  •  {o.CreatedAt.ToLocalTime():dd.MM.yyyy  HH:mm}",
                    FontSize = 13,
                    FontWeight = FontWeights.Bold,
                    Foreground = DialogKit.TextPrimary
                });
                hleft.Children.Add(new TextBlock
                {
                    Text = $"🛍 Sotuvchi: {o.SellerName}   •   💳 Kassir: {o.CashierName}",
                    FontSize = 11,
                    Foreground = DialogKit.TextMuted,
                    Margin = new Thickness(0, 2, 0, 0)
                });
                head.Children.Add(hleft);
                var hright = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
                hright.Children.Add(new TextBlock
                {
                    Text = $"{o.TotalSum:N0} so'm",
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    Foreground = DialogKit.GoldHover,
                    HorizontalAlignment = HorizontalAlignment.Right
                });
                hright.Children.Add(new TextBlock
                {
                    Text = o.StatusDisplay + (o.Debt > 0.5 ? $"  ({o.Debt:N0})" : ""),
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = o.Status == "Debt" ? DialogKit.Red : DialogKit.GreenHover,
                    HorizontalAlignment = HorizontalAlignment.Right
                });
                Grid.SetColumn(hright, 1);
                head.Children.Add(hright);
                sp.Children.Add(head);

                // Mahsulotlar
                if (o.Items != null && o.Items.Count > 0)
                {
                    var itemsText = string.Join("\n", o.Items.Select(i =>
                        $"   • {(i.Product?.Name ?? $"#{i.ProductId}")}  —  {i.Quantity} x {i.Price:N0} = {i.Total:N0}"));
                    sp.Children.Add(new TextBlock
                    {
                        Text = itemsText,
                        FontSize = 11,
                        Foreground = DialogKit.TextSecond,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 6, 0, 0)
                    });
                }

                card.Child = sp;
                _ordersPanel.Children.Add(card);
            }
        }

        private static TextBlock EmptyText(string t) => new TextBlock
        {
            Text = t,
            FontSize = 12,
            Foreground = DialogKit.TextMuted,
            Margin = new Thickness(2, 4, 0, 6)
        };
    }

    // ═══════════════════════════════════════════════════════════
    //  SERVER SOZLAMALARI DIALOGI (Login oynasida)
    //  Foydalanuvchi server kompyuteri manzilini (IP yoki to'liq URL)
    //  kiritadi, "Tekshirish" bilan aloqani sinab ko'radi va saqlaydi.
    // ═══════════════════════════════════════════════════════════
    public class ServerSettingsDialog : Window
    {
        private readonly TextBox _url;
        private readonly TextBlock _status;
        private readonly Button _test;

        public bool Saved { get; private set; }

        public ServerSettingsDialog()
        {
            var body = DialogKit.BuildShell(this, "🖧", "Server manzili", 460);

            body.Children.Add(new TextBlock
            {
                Text = "Server o'rnatilgan kompyuter manzilini kiriting. Faqat IP yozsangiz ham bo'ladi " +
                       "(masalan 192.168.1.2) — port avtomatik 5050 bo'ladi.",
                FontSize = 12,
                Foreground = DialogKit.TextSecond,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            });

            body.Children.Add(DialogKit.Label("SERVER MANZILI"));
            var f = DialogKit.TextField(ApiClient.BaseUrl);
            _url = f.box;
            body.Children.Add(f.border);

            _status = new TextBlock
            {
                FontSize = 12,
                Margin = new Thickness(2, 4, 0, 0),
                TextWrapping = TextWrapping.Wrap,
                Foreground = DialogKit.TextMuted
            };
            body.Children.Add(_status);

            var row = DialogKit.ButtonRow();
            row.Children.Add(DialogKit.CancelButton(this));
            _test = DialogKit.MakeButton("🔌  Tekshirish", DialogKit.Blue, DialogKit.BlueHover,
                Brushes.White, 150, 44, 13);
            _test.Click += Test_Click;
            row.Children.Add(_test);
            var save = DialogKit.GoldButton("💾  Saqlash", 140, 44);
            save.Click += Save_Click;
            row.Children.Add(save);
            body.Children.Add(row);
        }

        private async void Test_Click(object sender, RoutedEventArgs e)
        {
            var url = ApiClient.Normalize(_url.Text);
            _status.Text = "Tekshirilmoqda: " + url;
            _status.Foreground = DialogKit.TextMuted;
            _test.IsEnabled = false;
            try
            {
                ApiClient.SetBaseUrl(url);
                var users = await ApiClient.GetAsync<System.Collections.Generic.List<UserDto>>("api/Users");
                if (users != null)
                {
                    _status.Text = $"✅ Aloqa muvaffaqiyatli! Serverda {users.Count} ta foydalanuvchi topildi.";
                    _status.Foreground = DialogKit.GreenHover;
                }
                else
                {
                    _status.Text = "⚠️ Server javob bermadi. Manzilni va serverni tekshiring.";
                    _status.Foreground = DialogKit.Red;
                }
            }
            catch (Exception ex)
            {
                _status.Text = "❌ Ulanib bo'lmadi: " + ex.Message;
                _status.Foreground = DialogKit.Red;
            }
            finally
            {
                _test.IsEnabled = true;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var url = ApiClient.Normalize(_url.Text);
            ApiClient.SetBaseUrl(url);
            new ClientConfig { ServerUrl = url }.Save();
            Saved = true;
            DialogResult = true;
            Close();
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  EKRAN O'LCHAMI SOZLAMASI DIALOGI (Login oynasida)
    //  ─────────────────────────────────────────────────────────
    //  Foydalanuvchi ilova oynasini monitoriga moslaydi. Kichik ekranlarda
    //  (masalan 1024×768 kassa monobloklari) "Avtomatik" rejim hamma narsani
    //  sig'diradi; yoki aniq foiz (masshtab) tanlash mumkin. Tanlov
    //  client-config.json'ga saqlanadi va keyingi safar ham o'shanday ochiladi.
    // ═══════════════════════════════════════════════════════════
    public class DisplaySettingsDialog : Window
    {
        public bool Saved { get; private set; }

        private string _mode;   // "Auto" | "Manual"
        private int _percent;   // 100, 90, 80, 75, 70 ...
        private readonly System.Collections.Generic.List<(Border row, string mode, int percent)> _rows = new();

        public DisplaySettingsDialog()
        {
            var cfg = ClientConfig.Load();
            _mode = string.Equals(cfg.DisplayMode, "Manual", StringComparison.OrdinalIgnoreCase) ? "Manual" : "Auto";
            _percent = cfg.UiScalePercent <= 0 ? 100 : cfg.UiScalePercent;

            var body = DialogKit.BuildShell(this, "🖥", "Ekran o'lchami", 480);

            body.Children.Add(new TextBlock
            {
                Text = "Ilova oynasini monitoringizga moslang. Kichik ekranlarda (masalan kassa " +
                       "monobloklari, 1024×768) «Avtomatik» rejim butun panelni sig'diradi — " +
                       "hech narsa kesilmaydi. Tanlov saqlanadi va keyingi safar ham shunday ochiladi.",
                FontSize = 12,
                Foreground = DialogKit.TextSecond,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 14)
            });

            AddOption(body, "Auto", 0, "🖥  Avtomatik", "Ekranga o'zi moslashadi — tavsiya etiladi");
            AddOption(body, "Manual", 100, "100%", "To'liq o'lcham (katta monitorlar uchun)");
            AddOption(body, "Manual", 90, "90%", "Biroz ixchamroq");
            AddOption(body, "Manual", 80, "80%", "Ixcham — kichik ekranlar uchun qulay");
            AddOption(body, "Manual", 75, "75%", "Yanada ixcham");
            AddOption(body, "Manual", 70, "70%", "Eng ixcham ko'rinish");

            body.Children.Add(new TextBlock
            {
                Text = "Eslatma: o'zgarish tizimga kirgandan keyin (asosiy / kassir oynasi ochilganda) qo'llanadi.",
                FontSize = 11,
                Foreground = DialogKit.TextMuted,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(2, 14, 0, 0)
            });

            var row = DialogKit.ButtonRow();
            row.Children.Add(DialogKit.CancelButton(this));
            var save = DialogKit.GoldButton("💾  Saqlash", 150, 44);
            save.Click += Save_Click;
            row.Children.Add(save);
            body.Children.Add(row);

            RefreshSelection();
        }

        private void AddOption(StackPanel body, string mode, int percent, string title, string subtitle)
        {
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Foreground = DialogKit.TextPrimary
            });
            sp.Children.Add(new TextBlock
            {
                Text = subtitle,
                FontSize = 11,
                Foreground = DialogKit.TextSecond,
                Margin = new Thickness(0, 2, 0, 0)
            });

            var check = new TextBlock
            {
                Text = "✓",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = DialogKit.Gold,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right,
                Visibility = Visibility.Collapsed
            };

            var grid = new Grid();
            grid.Children.Add(sp);
            grid.Children.Add(check);

            var border = new Border
            {
                Background = DialogKit.InputBg,
                BorderBrush = DialogKit.InputBorder,
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16, 12, 16, 12),
                Margin = new Thickness(0, 0, 0, 10),
                Cursor = Cursors.Hand,
                Child = grid,
                Tag = check // tanlov belgisini topish uchun
            };

            border.MouseLeftButtonDown += (_, _) =>
            {
                _mode = mode;
                if (mode == "Manual") _percent = percent;
                RefreshSelection();
            };

            _rows.Add((border, mode, percent));
            body.Children.Add(border);
        }

        private void RefreshSelection()
        {
            foreach (var (border, mode, percent) in _rows)
            {
                bool selected = mode == "Auto"
                    ? _mode == "Auto"
                    : (_mode == "Manual" && percent == _percent);

                border.BorderBrush = selected ? DialogKit.Gold : DialogKit.InputBorder;
                border.BorderThickness = new Thickness(selected ? 2 : 1.5);
                if (border.Tag is TextBlock check)
                    check.Visibility = selected ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var cfg = ClientConfig.Load();
            cfg.DisplayMode = _mode;
            if (_mode == "Manual") cfg.UiScalePercent = _percent;
            cfg.Save();
            DisplaySettings.Reload(); // keshni darhol yangilaymiz
            Saved = true;
            DialogResult = true;
            Close();
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  O'CHIRISH PAROLI — SO'ROV (Buxgalter uchun)
    //  Buxgalter mahsulot/mijoz/firma o'chirmoqchi bo'lsa, admin o'rnatgan
    //  parol so'raladi. To'g'ri kiritilsa — o'chirishga ruxsat beriladi.
    // ═══════════════════════════════════════════════════════════
    public class DeletePasswordDialog : Window
    {
        public bool Verified { get; private set; }

        private readonly string _expected;
        private readonly PasswordBox _pwd;
        private readonly TextBlock _err;

        public DeletePasswordDialog(string expected, string itemName = "")
        {
            _expected = expected ?? "";
            var body = DialogKit.BuildShell(this, "🔒", "O'chirish uchun parol", 420);

            body.Children.Add(new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(itemName)
                    ? "O'chirishni tasdiqlash uchun parolni kiriting."
                    : $"'{itemName}' o'chiriladi.\nTasdiqlash uchun parolni kiriting.",
                FontSize = 13,
                Foreground = DialogKit.TextSecond,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 4)
            });

            body.Children.Add(DialogKit.Label("PAROL"));
            var f = DialogKit.PasswordField();
            _pwd = f.box;
            _pwd.KeyDown += (_, e) => { if (e.Key == Key.Enter) Try(); };
            body.Children.Add(f.border);

            _err = new TextBlock
            {
                FontSize = 12,
                Foreground = DialogKit.Red,
                Margin = new Thickness(2, 8, 0, 0),
                Visibility = Visibility.Collapsed,
                TextWrapping = TextWrapping.Wrap
            };
            body.Children.Add(_err);

            var row = DialogKit.ButtonRow();
            row.Children.Add(DialogKit.CancelButton(this));
            var ok = DialogKit.MakeButton("🗑  Tasdiqlash",
                new SolidColorBrush(Color.FromRgb(0xB9, 0x1C, 0x1C)),
                new SolidColorBrush(Color.FromRgb(0xDC, 0x26, 0x26)),
                Brushes.White, 170, 44, 13);
            ok.Click += (_, _) => Try();
            row.Children.Add(ok);
            body.Children.Add(row);

            Loaded += (_, _) => _pwd.Focus();
        }

        private void Try()
        {
            if (_pwd.Password == _expected)
            {
                Verified = true;
                DialogResult = true;
                Close();
            }
            else
            {
                _err.Text = "❌ Parol noto'g'ri. Qaytadan urinib ko'ring.";
                _err.Visibility = Visibility.Visible;
                _pwd.Clear();
                _pwd.Focus();
            }
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  O'CHIRISH PAROLI — SOZLAMA (Admin uchun)
    //  Admin buxgalter o'chirish parolini o'rnatadi, o'zgartiradi yoki
    //  butunlay o'chirib qo'yadi (parolsiz qiladi). Parol serverda
    //  api/Settings/DeletePassword kalitida saqlanadi.
    // ═══════════════════════════════════════════════════════════
    public class DeletePasswordSettingsDialog : Window
    {
        private readonly PasswordBox _pwd, _pwd2;
        private readonly TextBlock _status;
        private readonly Button _save, _clear;

        public DeletePasswordSettingsDialog()
        {
            var body = DialogKit.BuildShell(this, "🔑", "Buxgalter o'chirish paroli", 470);

            body.Children.Add(new TextBlock
            {
                Text = "Bu parol Buxgalter panelida mahsulot, mijoz yoki firma o'chirilganda "
                     + "so'raladi. Shu sabab buxgalter beparvolik bilan ma'lumot o'chira olmaydi.",
                FontSize = 12,
                Foreground = DialogKit.TextSecond,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            });

            _status = new TextBlock
            {
                Text = "Yuklanmoqda...",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = DialogKit.TextMuted,
                Margin = new Thickness(2, 0, 0, 6),
                TextWrapping = TextWrapping.Wrap
            };
            body.Children.Add(_status);

            body.Children.Add(DialogKit.Label("YANGI PAROL"));
            var f1 = DialogKit.PasswordField();
            _pwd = f1.box;
            body.Children.Add(f1.border);

            body.Children.Add(DialogKit.Label("PAROLNI TAKRORLANG"));
            var f2 = DialogKit.PasswordField();
            _pwd2 = f2.box;
            _pwd2.KeyDown += (_, e) => { if (e.Key == Key.Enter) Save(); };
            body.Children.Add(f2.border);

            body.Children.Add(new TextBlock
            {
                Text = "💡 Maslahat: oddiy, eslab qolinadigan, ammo xodimlarga ma'lum bo'lmagan parol tanlang.",
                FontSize = 11,
                Foreground = DialogKit.TextMuted,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(2, 8, 0, 0)
            });

            // "Parolsiz qilish" — ALOHIDA, to'liq kenglikdagi tugma.
            // (Avval 3 tugma bitta qatorda sig'masdi va birinchisi yarim ko'rinardi.)
            _clear = DialogKit.MakeButton("🚫  Parolni o'chirib, parolsiz qilish",
                DialogKit.InputBg, DialogKit.InputBorder, DialogKit.TextSecond, 100, 42, 12.5);
            _clear.HorizontalAlignment = HorizontalAlignment.Stretch;
            _clear.Width = double.NaN;
            _clear.Margin = new Thickness(0, 16, 0, 0);
            _clear.Click += (_, _) => Clear();
            body.Children.Add(_clear);

            // Pastki qator: faqat 2 tugma — bemalol sig'adi.
            var row = DialogKit.ButtonRow();
            row.Children.Add(DialogKit.CancelButton(this));
            _save = DialogKit.GoldButton("💾  Saqlash", 150, 44);
            _save.Click += (_, _) => Save();
            row.Children.Add(_save);
            body.Children.Add(row);

            Loaded += async (_, _) => await LoadAsync();
        }

        private async Task LoadAsync()
        {
            var (ok, status, s) = await ApiClient.GetDetailedAsync<SettingDto>("api/Settings/DeletePassword");
            if (!ok)
            {
                _status.Text = status == 404
                    ? "⚠️ Server ESKI versiyada — \"Sozlamalar\" bo'limi yo'q. Iltimos JESKO Server dasturini ham yangi versiyaga qayta o'rnating."
                    : "⚠️ Serverga ulanib bo'lmadi. Server yoqilganini tekshiring.";
                _status.Foreground = DialogKit.Red;
                _save.IsEnabled = false;   // eski serverga saqlab bo'lmaydi
                return;
            }

            bool hasPwd = !string.IsNullOrEmpty(s?.Value);
            _status.Text = hasPwd
                ? "✅ Hozir parol o'rnatilgan — buxgalter o'chirishda parol so'raladi."
                : "⚪ Hozir parol o'rnatilmagan — buxgalter parolsiz o'chira oladi.";
            _status.Foreground = hasPwd ? DialogKit.GreenHover : DialogKit.TextMuted;
        }

        private async void Save()
        {
            if (_pwd.Password.Length == 0)
            {
                MessageBox.Show("Yangi parolni kiriting yoki 'Parolsiz qilish' tugmasini bosing.",
                    "Diqqat", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (_pwd.Password != _pwd2.Password)
            {
                MessageBox.Show("Parollar mos kelmadi. Ikkalasini bir xil kiriting.",
                    "Diqqat", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _save.IsEnabled = false;
            var (ok, status, _) = await ApiClient.PutDetailedAsync("api/Settings/DeletePassword",
                new { Value = _pwd.Password });
            _save.IsEnabled = true;

            if (ok)
            {
                MessageBox.Show("✅ O'chirish paroli saqlandi.", "Bajarildi",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true; Close();
            }
            else MessageBox.Show(DescribeError(status), "Xato", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private async void Clear()
        {
            if (MessageBox.Show(
                "Parol o'chirilsinmi? Shundan keyin buxgalter o'chirishda parol so'ralmaydi.",
                "Tasdiqlash", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            _clear.IsEnabled = false;
            var (ok, status, _) = await ApiClient.PutDetailedAsync("api/Settings/DeletePassword",
                new { Value = "" });
            _clear.IsEnabled = true;

            if (ok)
            {
                MessageBox.Show("Parol o'chirildi (talab qilinmaydi).", "Bajarildi",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true; Close();
            }
            else MessageBox.Show(DescribeError(status), "Xato", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        // HTTP holatига qarab tushunarli xabar.
        private static string DescribeError(int status)
        {
            if (status == 404)
                return "Server ESKI versiyada ishlayapti (\"Sozlamalar\" bo'limi yo'q).\n\n"
                     + "Iltimos JESKO Server dasturini ham yangi versiyaga qayta o'rnating, "
                     + "so'ng qaytadan urinib ko'ring.";
            if (status == -1)
                return "Serverga ulanib bo'lmadi.\n\nServer (JESKO Server) yoqilganini va "
                     + "manzil to'g'riligini tekshiring.";
            return $"Saqlab bo'lmadi (server xatosi, kod: {status}).";
        }
    }
}