using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace UP_02_01_Bicycles
{
    public partial class OrderEditWindow : Window
    {
        private UP_02_01_Demo_BikesEntities _db = new UP_02_01_Demo_BikesEntities();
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
                p.article,
                DisplayName = p.article + " - " + p.product_name
            }).ToList();
            ProductCombo.ItemsSource = products;
            ProductCombo.SelectedValuePath = "article";
            ProductCombo.DisplayMemberPath = "DisplayName";

            if (orderId > 0)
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

                var firstItem = _db.OrderItems.FirstOrDefault(oi => oi.order_id == orderId);
                if (firstItem != null)
                {
                    ProductCombo.SelectedValue = firstItem.article;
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
                DeliveryDatePicker.SelectedDate = DateTime.Now.AddDays(3);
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
                if (OrderDatePicker.SelectedDate > DeliveryDatePicker.SelectedDate)
                {
                    MessageBox.Show("Дата доставки не может быть раньше даты заказа!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                _currentOrder.order_status_id = (int)StatusCombo.SelectedValue;
                _currentOrder.pickup_point_id = (int)PickupCombo.SelectedValue;
                _currentOrder.order_date = OrderDatePicker.SelectedDate;
                _currentOrder.delivery_date = DeliveryDatePicker.SelectedDate;

                // Если у заказа нет пользователя, ставим первого клиента (чтобы не нарушать целостность)
                if (_currentOrder.user_id == 0)
                {
                    var firstClient = _db.Users.FirstOrDefault(u => u.user_role_id == 3);
                    _currentOrder.user_id = firstClient != null ? firstClient.user_id : 10;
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

                var item = _db.OrderItems.FirstOrDefault(oi => oi.order_id == _currentOrder.order_id);
                string selectedArticle = ProductCombo.SelectedValue.ToString();

                if (item == null)
                {
                    item = new OrderItems { order_id = _currentOrder.order_id, article = selectedArticle, quantity = qty };
                    _db.OrderItems.Add(item);
                }
                else
                {
                    item.article = selectedArticle;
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
                    var items = _db.OrderItems
                        .Where(oi => oi.order_id == _currentOrder.order_id)
                        .ToList();
                    if (items.Count > 0)
                    {
                        _db.OrderItems.RemoveRange(items);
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