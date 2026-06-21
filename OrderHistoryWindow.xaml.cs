using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace StoreSystem.Desktop
{
    public partial class OrderHistoryWindow : Window
    {
        public OrderHistoryWindow()
        {
            InitializeComponent();
            ThemeManager.ApplyToWindow(this);
            ThemeManager.HookToggleButton(BtnTheme);
            ScreenFit.Apply(this); // har qanday monitor o'lchamiga moslaydi
            DpFrom.SelectedDate = DateTime.Today.AddDays(-30);
            DpTo.SelectedDate = DateTime.Today;
            LoadHistory();
        }

        private async void LoadHistory()
        {
            var from = DpFrom.SelectedDate ?? DateTime.Today.AddDays(-30);
            var to = DpTo.SelectedDate ?? DateTime.Today;

            var orders = await ApiClient.GetAsync<List<OrderDto>>(
                $"api/Orders/history?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? new List<OrderDto>();

            orders = orders.OrderByDescending(o => o.CreatedAt).ToList();
            dgHistory.ItemsSource = orders;
            TxtEmpty.Visibility = orders.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            // Summary
            TxtCount.Text = $"{orders.Count} ta";
            TxtTotal.Text = $"{orders.Sum(o => o.TotalSum):N0}";
            TxtPaid.Text = $"{orders.Sum(o => o.PaidSum):N0}";
            TxtDebt.Text = $"{orders.Sum(o => o.Debt):N0}";
        }

        private void BtnFilter_Click(object sender, RoutedEventArgs e) => LoadHistory();

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed) DragMove();
        }

        private void BtnMinimize_Click(object sender, RoutedEventArgs e) =>
            WindowState = WindowState.Minimized;

        private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
    }
}