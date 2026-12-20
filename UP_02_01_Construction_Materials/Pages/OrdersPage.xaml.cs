using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace UP_02_01_Construction_Materials.Pages
{
    public partial class OrdersPage : Page
    {
        private string _currentUser;
        private int _roleId;
        private UP_02_01_Demo_BuildersEntities _db = new UP_02_01_Demo_BuildersEntities();

        public OrdersPage(string username, int roleId)
        {
            InitializeComponent();
            _currentUser = username;
            _roleId = roleId;
            UserNameTextBlock.Text = _currentUser;

            if (_roleId == 1)
            {
                AddOrderButton.Visibility = Visibility.Visible;
            }

            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                var orders = _db.Orders
                    .AsNoTracking()
                    .Include("OrderStatus")
                    .Include("PickupPoint")
                    .Include("OrderItems")
                    .OrderBy(o => o.order_id)
                    .ToList();

                var viewModels = new List<OrderViewModel>();

                foreach (var order in orders)
                {
                    string articles = order.OrderItems.Any()
                        ? string.Join("; ", order.OrderItems.Select(oi => $"{oi.article}, {oi.quantity} шт."))
                        : "—";

                    var viewModel = new OrderViewModel
                    {
                        OrderId = order.order_id,
                        OrderInfo = "Артикул заказа: " + articles,
                        StatusName = order.OrderStatus?.order_status_name ?? "Не указан",
                        PickupAddress = FormatAddress(order.PickupPoint),
                        OrderDateText = string.IsNullOrWhiteSpace(order.order_date) ? "—" : order.order_date.Trim(),
                        DeliveryDateText = string.IsNullOrWhiteSpace(order.delivery_date) ? "—" : order.delivery_date.Trim()
                    };

                    viewModels.Add(viewModel);
                }

                OrdersListBox.ItemsSource = viewModels;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заказов: {ex.Message}\nОбратитесь к системному администратору", "Критическая ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string FormatAddress(PickupPoint point)
        {
            if (point == null)
            {
                return "Адрес не указан";
            }

            var parts = new List<string>();
            parts.Add(point.postal_index.ToString());
            if (!string.IsNullOrWhiteSpace(point.city)) parts.Add("г. " + point.city);
            if (!string.IsNullOrWhiteSpace(point.street)) parts.Add("ул. " + point.street);
            if (point.home_number.HasValue) parts.Add(point.home_number.Value.ToString());

            return string.Join(", ", parts);
        }

        private void BackToCatalog_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new CatalogPage(_currentUser, _roleId));
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Вы уверены, что хотите выйти?", "Подтверждение выхода", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                NavigationService?.Navigate(new AuthPage());
            }
        }

        private void AddOrderButton_Click(object sender, RoutedEventArgs e)
        {
            if (_roleId != 1) return;

            var editWindow = new OrderEditWindow(0);
            if (editWindow.ShowDialog() == true)
            {
                LoadOrders();
            }
        }

        private void Order_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (_roleId != 1) return;

            var order = OrdersListBox.SelectedItem as OrderViewModel;
            if (order == null) return;

            var editWindow = new OrderEditWindow(order.OrderId);
            if (editWindow.ShowDialog() == true)
            {
                LoadOrders();
            }
        }
    }

    public class OrderViewModel
    {
        public int OrderId { get; set; }
        public string OrderInfo { get; set; }
        public string StatusName { get; set; }
        public string PickupAddress { get; set; }
        public string OrderDateText { get; set; }
        public string DeliveryDateText { get; set; }
    }
}
