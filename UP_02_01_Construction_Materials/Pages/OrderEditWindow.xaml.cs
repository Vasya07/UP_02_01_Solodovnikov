using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Windows;

namespace UP_02_01_Construction_Materials.Pages
{
    public partial class OrderEditWindow : Window
    {
        private UP_02_01_Demo_BuildersEntities _db = new UP_02_01_Demo_BuildersEntities();
        private Orders _currentOrder;

        public OrderEditWindow(int orderId)
        {
            InitializeComponent();

            try
            {
                StatusCombo.ItemsSource = _db.OrderStatus.OrderBy(s => s.order_status_id).ToList();

                var pickupPoints = _db.PickupPoint
                    .OrderBy(p => p.pickup_point_id)
                    .ToList()
                    .Select(p => new
                    {
                        p.pickup_point_id,
                        AddressText = FormatAddress(p)
                    })
                    .ToList();
                PickupCombo.ItemsSource = pickupPoints;

                var products = _db.Products
                    .OrderBy(p => p.product_name)
                    .ToList()
                    .Select(p => new
                    {
                        p.article,
                        DisplayName = p.article + " — " + p.product_name
                    })
                    .ToList();
                ProductCombo.ItemsSource = products;

                if (orderId > 0)
                {
                    _currentOrder = _db.Orders
                        .Include("OrderItems")
                        .FirstOrDefault(o => o.order_id == orderId);

                    if (_currentOrder == null)
                    {
                        MessageBox.Show("Заказ не найден!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        Close();
                        return;
                    }

                    Title = "Редактирование заказа";
                    IdPanel.Visibility = Visibility.Visible;
                    DeleteButton.Visibility = Visibility.Visible;
                    IdBox.Text = _currentOrder.order_id.ToString();

                    StatusCombo.SelectedValue = _currentOrder.order_status_id;
                    PickupCombo.SelectedValue = _currentOrder.pickup_point_id;
                    OrderDatePicker.SelectedDate = ParseDate(_currentOrder.order_date);
                    DeliveryDatePicker.SelectedDate = ParseDate(_currentOrder.delivery_date);

                    var firstItem = _currentOrder.OrderItems.FirstOrDefault();
                    if (firstItem != null)
                    {
                        ProductCombo.SelectedValue = firstItem.article;
                        QuantityBox.Text = firstItem.quantity.ToString();
                    }
                }
                else
                {
                    _currentOrder = new Orders();
                    Title = "Добавление заказа";
                    IdPanel.Visibility = Visibility.Collapsed;
                    DeleteButton.Visibility = Visibility.Collapsed;
                    StatusCombo.SelectedIndex = 0;
                    OrderDatePicker.SelectedDate = DateTime.Today;
                    DeliveryDatePicker.SelectedDate = DateTime.Today.AddDays(3);
                    QuantityBox.Text = "1";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных заказа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Loaded += (s, e) => Close();
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (StatusCombo.SelectedItem == null || PickupCombo.SelectedItem == null || ProductCombo.SelectedItem == null)
                {
                    MessageBox.Show(
                        "Выберите артикул (товар), статус заказа и адрес пункта выдачи.",
                        "Заполните обязательные поля",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                int quantity;
                if (!int.TryParse(QuantityBox.Text.Trim(), out quantity) || quantity <= 0)
                {
                    MessageBox.Show("Количество должно быть целым положительным числом.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!OrderDatePicker.SelectedDate.HasValue || !DeliveryDatePicker.SelectedDate.HasValue)
                {
                    MessageBox.Show("Укажите дату заказа и дату выдачи (доставки).", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (DeliveryDatePicker.SelectedDate.Value.Date < OrderDatePicker.SelectedDate.Value.Date)
                {
                    MessageBox.Show("Дата доставки не может быть раньше даты заказа!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _currentOrder.order_status_id = (int)StatusCombo.SelectedValue;
                _currentOrder.pickup_point_id = (int)PickupCombo.SelectedValue;
                _currentOrder.order_date = OrderDatePicker.SelectedDate.Value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
                _currentOrder.delivery_date = DeliveryDatePicker.SelectedDate.Value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

                // Для нового заказа назначаем клиента, чтобы не нарушить ссылочную целостность
                if (_currentOrder.user_id == 0)
                {
                    var client = _db.Users.FirstOrDefault(u => u.user_role_id == 3) ?? _db.Users.FirstOrDefault();
                    if (client == null)
                    {
                        MessageBox.Show("В базе данных нет пользователей, заказ нельзя сохранить.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    _currentOrder.user_id = client.user_id;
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

                string selectedArticle = ProductCombo.SelectedValue.ToString();
                var item = _db.OrderItems.FirstOrDefault(oi => oi.order_id == _currentOrder.order_id);

                if (item == null)
                {
                    item = new OrderItems
                    {
                        order_id = _currentOrder.order_id,
                        article = selectedArticle,
                        quantity = quantity
                    };
                    _db.OrderItems.Add(item);
                }
                else
                {
                    item.article = selectedArticle;
                    item.quantity = quantity;
                }

                _db.SaveChanges();
                MessageBox.Show("Заказ успешно сохранён!", "Сохранение", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения заказа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (_currentOrder == null || _currentOrder.order_id == 0)
            {
                return;
            }

            if (MessageBox.Show(
                    "Удалить этот заказ? Вместе с ним будут удалены его позиции.",
                    "Подтверждение удаления",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning) != MessageBoxResult.Yes)
            {
                return;
            }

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
                MessageBox.Show("Заказ удалён!", "Удаление", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления заказа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private static string FormatAddress(PickupPoint point)
        {
            var parts = new List<string>();
            parts.Add(point.postal_index.ToString());
            if (!string.IsNullOrWhiteSpace(point.city)) parts.Add("г. " + point.city);
            if (!string.IsNullOrWhiteSpace(point.street)) parts.Add("ул. " + point.street);
            if (point.home_number.HasValue) parts.Add(point.home_number.Value.ToString());
            return string.Join(", ", parts);
        }

        private static DateTime? ParseDate(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            DateTime date;
            if (DateTime.TryParseExact(value.Trim(), "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                return date;
            }

            if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                return date;
            }

            return null;
        }
    }
}
