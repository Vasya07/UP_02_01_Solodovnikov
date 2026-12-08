using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace UP_02_01_Toys.Pages
{
    public partial class OrdersPage : Page
    {
        private string _currentUser;
        private int _roleId;
        private UP_02_01_Demo_ToysEntities _db = new UP_02_01_Demo_ToysEntities();

        public OrdersPage(string username, int roleId)
        {
            InitializeComponent();
            _currentUser = username;
            _roleId = roleId;
            UserNameTextBlock.Text = _currentUser;

            if (_roleId == 1) AddOrderButton.Visibility = Visibility.Visible;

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
                    .Include("OrderItem.Products")
                    .Include("Users")
                    .ToList();

                List<OrderViewModel> viewModels = new List<OrderViewModel>();

                foreach (var o in orders)
                {
                    string articles = string.Join("; ", o.OrderItem.Select(oi => $"{oi.Products.article}, {oi.quantity} шт."));

                    string address = o.PickupPoint != null
                        ? $"{o.PickupPoint.postal_index}, г. {o.PickupPoint.city}, ул. {o.PickupPoint.street}, {o.PickupPoint.home_number}"
                        : "Адрес не указан";

                    viewModels.Add(new OrderViewModel
                    {
                        OrderId = o.order_id,
                        OrderNumberText = $"Заказ №{o.order_id}",
                        ClientFio = o.Users != null ? o.Users.user_fio : "Не указан",
                        ReceiveCodeText = o.receive_code.HasValue ? o.receive_code.Value.ToString() : "—",
                        OrderInfo = $"Артикул заказа: {articles}",
                        StatusName = o.OrderStatus?.order_status_name ?? "Неизвестно",
                        PickupAddress = address,
                        OrderDate = o.order_date,
                        DeliveryDate = o.delivery_date
                    });
                }

                OrdersListBox.ItemsSource = viewModels;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заказов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackToCatalog_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new CatalogPage(_currentUser, _roleId));
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Вы уверены, что хотите выйти?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                NavigationService?.Navigate(new AuthPage());
        }

        private void AddOrderButton_Click(object sender, RoutedEventArgs e)
        {
            OrderEditWindow editWindow = new OrderEditWindow(0);
            if (editWindow.ShowDialog() == true)
            {
                LoadOrders();
            }
        }

        private void Order_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (_roleId != 1) return;
            var selectedVm = (OrderViewModel)OrdersListBox.SelectedItem;
            if (selectedVm == null) return;

            OrderEditWindow editWindow = new OrderEditWindow(selectedVm.OrderId);
            if (editWindow.ShowDialog() == true)
            {
                LoadOrders();
            }
        }
    }

    public class OrderViewModel
    {
        public int OrderId { get; set; }
        public string OrderNumberText { get; set; }
        public string ClientFio { get; set; }
        public string ReceiveCodeText { get; set; }
        public string OrderInfo { get; set; }
        public string StatusName { get; set; }
        public string PickupAddress { get; set; }
        public DateTime? OrderDate { get; set; }
        public DateTime? DeliveryDate { get; set; }
    }
}