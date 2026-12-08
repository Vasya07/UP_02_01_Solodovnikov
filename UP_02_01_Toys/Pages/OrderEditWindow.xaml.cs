using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace UP_02_01_Toys
{
    public partial class OrderEditWindow : Window
    {
        private UP_02_01_Demo_ToysEntities _db = new UP_02_01_Demo_ToysEntities();
        private Orders _currentOrder;

        public OrderEditWindow(int orderId)
        {
            InitializeComponent();
            StatusCombo.ItemsSource = _db.OrderStatus.ToList();
            StatusCombo.SelectedValuePath = "order_status_id";
            StatusCombo.DisplayMemberPath = "order_status_name";

            var pickupPoints = _db.PickupPoint.ToList().Select(p => new
            {
                p.pickup_point_id,
                AddressText = $"{p.postal_index}, г. {p.city}, ул. {p.street}, {p.home_number}"
            }).ToList();
            PickupCombo.ItemsSource = pickupPoints;
            PickupCombo.SelectedValuePath = "pickup_point_id";
            PickupCombo.DisplayMemberPath = "AddressText";

            var products = _db.Products.Select(p => new
            {
                p.product_id,
                p.article,
                DisplayName = p.article + " - " + p.name
            }).ToList();
            ProductCombo.ItemsSource = products;
            ProductCombo.SelectedValuePath = "product_id";
            ProductCombo.DisplayMemberPath = "DisplayName";

            var clients = _db.Users
                .Where(u => u.user_role_id == 3)
                .Select(u => new { u.user_id, u.user_fio })
                .ToList();
            ClientCombo.ItemsSource = clients;

            if (orderId > 0) // Если заказ есть (ID заказа по любому будет больше 0)
            {
                _currentOrder = _db.Orders.FirstOrDefault(o => o.order_id == orderId);
                if (_currentOrder == null) { Close(); return; }

                Title = "Редактирование заказа";
                IdPanel.Visibility = Visibility.Visible;
                IdBox.Text = _currentOrder.order_id.ToString();
                StatusCombo.SelectedValue = _currentOrder.order_status_id;
                PickupCombo.SelectedValue = _currentOrder.pickup_point_id;
                OrderDatePicker.SelectedDate = _currentOrder.order_date;
                DeliveryDatePicker.SelectedDate = _currentOrder.delivery_date;

                ClientCombo.SelectedValue = _currentOrder.user_id;
                RecieveCode.Text = _currentOrder.receive_code.HasValue
                    ? _currentOrder.receive_code.Value.ToString()
                    : "";

                var firstItem = _db.OrderItem.FirstOrDefault(oi => oi.order_id == orderId);
                if (firstItem != null)
                {
                    ProductCombo.SelectedValue = firstItem.product_id;
                    QuantityBox.Text = firstItem.quantity.ToString();
                }

                DeleteButton.Visibility = Visibility.Visible;
            }
            else
            {
                _currentOrder = new Orders();
                Title = "Добавление заказа";
                IdPanel.Visibility = Visibility.Collapsed;
                OrderDatePicker.SelectedDate = DateTime.Now;
                DeliveryDatePicker.SelectedDate = DateTime.Now.AddDays(3); // По умолчанию ставим дату заказа на три дня вперёд

                var client = _db.Users.FirstOrDefault(u => u.user_role_id == 3);
                if (client != null)
                {
                    _currentOrder.user_id = client.user_id;
                    ClientCombo.SelectedValue = client.user_id;
                }

                int nextCode = (_db.Orders.Max(o => o.receive_code) ?? 0) + 1;
                if (nextCode < 901) nextCode = 901;
                _currentOrder.receive_code = nextCode;
                RecieveCode.Text = nextCode.ToString();
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (StatusCombo.SelectedItem == null || PickupCombo.SelectedItem == null ||
                    ProductCombo.SelectedItem == null || string.IsNullOrWhiteSpace(QuantityBox.Text))
                {
                    MessageBox.Show("Пожалуйста, заполните все поля!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!int.TryParse(QuantityBox.Text, out int qty) || qty <= 0)
                {
                    MessageBox.Show("Количество должно быть целым положительным числом!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                if (OrderDatePicker.SelectedDate == null || DeliveryDatePicker.SelectedDate == null)
                {
                    MessageBox.Show("У заказа должна быть дата создания и дата его доставки!    ", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (OrderDatePicker.SelectedDate > DeliveryDatePicker.SelectedDate)
                {
                    MessageBox.Show("Дата доставки не может быть раньше даты заказа!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                _currentOrder.order_status_id = (int)StatusCombo.SelectedValue;
                _currentOrder.pickup_point_id = (int)PickupCombo.SelectedValue;
                _currentOrder.order_date = OrderDatePicker.SelectedDate;
                _currentOrder.delivery_date = DeliveryDatePicker.SelectedDate;

                if (ClientCombo.SelectedValue != null)
                {
                    _currentOrder.user_id = (int)ClientCombo.SelectedValue;
                }

                if (_currentOrder.user_id == null)
                {
                    MessageBox.Show("Не найден ни один авторизированный клиент. Добавьте клиента в таблицу Users.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }


                if (_currentOrder.order_id == 0)
                {
                    _db.Orders.Add(_currentOrder);
                    _db.SaveChanges();
                }
                else
                {
                    _db.SaveChanges();
                }

                var item = _db.OrderItem.FirstOrDefault(oi => oi.order_id == _currentOrder.order_id);
                int selectedProductId = (int)ProductCombo.SelectedValue;

                if (item == null)
                {
                    item = new OrderItem { order_id = _currentOrder.order_id, product_id = selectedProductId, quantity = qty };
                    _db.OrderItem.Add(item);
                }
                else
                {
                    item.product_id = selectedProductId;
                    item.quantity = qty;
                }

                _db.SaveChanges();
                MessageBox.Show("Заказ сохранен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void NumberValidation(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !char.IsDigit(e.Text, 0);
        }
        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Удалить этот заказ?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    var items = _db.OrderItem
                        .Where(oi => oi.order_id == _currentOrder.order_id)
                        .ToList();
                    if (items.Count > 0)
                    {
                        _db.OrderItem.RemoveRange(items);
                    }

                    _db.Orders.Remove(_currentOrder);
                    _db.SaveChanges();
                    MessageBox.Show("Заказ удален!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}