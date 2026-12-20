using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace UP_02_01_Construction_Materials.Pages
{
    public partial class CatalogPage : Page
    {
        private string _currentUser;
        private int _roleId;
        private UP_02_01_Demo_BuildersEntities _db = new UP_02_01_Demo_BuildersEntities();
        private List<ProductViewModel> _allProducts = new List<ProductViewModel>();

        public CatalogPage(string username, int roleId)
        {
            InitializeComponent();

            // Защита от null (если ФИО не пришло)
            _currentUser = string.IsNullOrEmpty(username) ? "Пользователь" : username;
            _roleId = roleId;

            if (UserNameTextBlock != null) UserNameTextBlock.Text = _currentUser;
            // Поиск, фильтрация и сортировка доступны менеджеру и администратору
            if (ControlPanel != null)
            {
                ControlPanel.Visibility = (_roleId == 1 || _roleId == 2)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }

            if (OrdersButton != null)
            {
                OrdersButton.Visibility = (_roleId == 1 || _roleId == 2)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }

            if (AddProductButton != null)
            {
                AddProductButton.Visibility = _roleId == 1 ? Visibility.Visible : Visibility.Collapsed;
            }

            LoadData();
            BuildManufacturerFilter();
            ApplyFilters();
        }

        private void LoadData()
        {
            try
            {
                var products = _db.Products
                    .AsNoTracking()
                    .Include("Category")
                    .Include("Manufactures")
                    .Include("Suppliers")
                    .ToList();

                _allProducts.Clear();

                foreach (var p in products)
                {
                    _allProducts.Add(new ProductViewModel
                    {
                        ProductId = p.product_id,
                        Article = p.article,
                        ProductName = p.product_name ?? "Без названия",
                        CategoryName = p.Category?.category_name ?? "Без категории",
                        Description = p.product_descr ?? "",
                        ManufactureName = p.Manufactures?.manufacture_name ?? "Неизвестно",
                        SupplierName = p.Suppliers?.supplier_name ?? "Неизвестно",
                        Price = p.price,
                        UnitName = p.unit_name ?? "шт.",
                        Quantity = p.quantity,
                        Discount = p.current_discount,
                        ImagePath = GetImagePath(p.photo)
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}\nОбратитесь к системному администратору", "Критическая ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BuildManufacturerFilter()
        {
            string selected = ManufacturerFilterComboBox.SelectedItem as string;

            ManufacturerFilterComboBox.Items.Clear();
            ManufacturerFilterComboBox.Items.Add("Все производители");

            var manufacturers = _allProducts
                .Select(p => p.ManufactureName)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct()
                .OrderBy(n => n)
                .ToList();

            foreach (var manufacturer in manufacturers)
            {
                ManufacturerFilterComboBox.Items.Add(manufacturer);
            }

            if (!string.IsNullOrWhiteSpace(selected) && ManufacturerFilterComboBox.Items.Contains(selected))
            {
                ManufacturerFilterComboBox.SelectedItem = selected;
            }
            else
            {
                ManufacturerFilterComboBox.SelectedIndex = 0;
            }
        }

        private string GetImagePath(string photoName)
        {
            if (string.IsNullOrEmpty(photoName))
                return "pack://application:,,,/Images/picture.png";

            // Новые изображения сохраняются в папку Images рядом с приложением
            string fullPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", photoName);
            if (System.IO.File.Exists(fullPath))
            {
                return fullPath;
            }

            // Изображения поставки встроены в приложение как ресурсы
            try
            {
                var uri = new Uri($"pack://application:,,,/Images/{photoName}");
                var stream = System.Windows.Application.GetResourceStream(uri);
                if (stream != null) return uri.ToString();
            }
            catch
            {
            }

            return "pack://application:,,,/Images/picture.png";
        }

        private void ApplyFilters()
        {
            if (_allProducts == null || ProductsListBox == null) return;

            var filtered = _allProducts.AsEnumerable();

            string searchText = SearchTextBox?.Text;
            if (!string.IsNullOrWhiteSpace(searchText))
            {
                string search = searchText.Trim().ToLower();
                filtered = filtered.Where(p =>
                    (p.Article != null && p.Article.ToLower().Contains(search)) ||
                    (p.ProductName != null && p.ProductName.ToLower().Contains(search)) ||
                    (p.CategoryName != null && p.CategoryName.ToLower().Contains(search)) ||
                    (p.Description != null && p.Description.ToLower().Contains(search)) ||
                    (p.ManufactureName != null && p.ManufactureName.ToLower().Contains(search)) ||
                    (p.SupplierName != null && p.SupplierName.ToLower().Contains(search)) ||
                    (p.UnitName != null && p.UnitName.ToLower().Contains(search)));
            }

            // Первый элемент — «Все производители» — сбрасывает фильтр
            if (ManufacturerFilterComboBox != null && ManufacturerFilterComboBox.SelectedIndex > 0)
            {
                string manufacturer = ManufacturerFilterComboBox.SelectedItem as string;
                filtered = filtered.Where(p => p.ManufactureName == manufacturer);
            }

            switch (SortComboBox?.SelectedIndex)
            {
                case 1: filtered = filtered.OrderBy(p => p.Price); break;
                case 2: filtered = filtered.OrderByDescending(p => p.Price); break;
                case 3: filtered = filtered.OrderBy(p => p.Quantity); break;
                case 4: filtered = filtered.OrderByDescending(p => p.Quantity); break;
                case 5: filtered = filtered.OrderBy(p => p.Discount); break;
                case 6: filtered = filtered.OrderByDescending(p => p.Discount); break;
            }

            ProductsListBox.ItemsSource = filtered.ToList();
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilters();
        private void ManufacturerFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();
        private void SortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();

        private void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (_roleId != 1) return;

            var editWindow = new ProductEditWindow(0);
            if (editWindow.ShowDialog() == true)
            {
                LoadData();
                BuildManufacturerFilter();
                ApplyFilters();
            }
        }

        private void Product_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (_roleId != 1) return;

            var product = ProductsListBox.SelectedItem as ProductViewModel;
            if (product == null) return;

            var editWindow = new ProductEditWindow(product.ProductId);
            if (editWindow.ShowDialog() == true)
            {
                LoadData();
                BuildManufacturerFilter();
                ApplyFilters();
            }
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new OrdersPage(_currentUser, _roleId));
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            // Для гостя можно сразу выходить из системы (без подтверждения)
            if (_roleId == 0)
            {
                NavigationService?.Navigate(new AuthPage());
                return;
            }

            if (MessageBox.Show("Вы уверены, что хотите выйти?", "Подтверждение выхода", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                NavigationService?.Navigate(new AuthPage());
        }
    }

    public class ProductViewModel
    {
        public int ProductId { get; set; }
        public string Article { get; set; }
        public string ImagePath { get; set; }
        public string ProductName { get; set; }
        public string CategoryName { get; set; }
        public string Description { get; set; }
        public string ManufactureName { get; set; }
        public string SupplierName { get; set; }
        public decimal? Price { get; set; }
        public string UnitName { get; set; }
        public int? Quantity { get; set; }
        public int? Discount { get; set; }

        public bool HasDiscount => Discount.HasValue && Discount.Value > 0;

        public decimal FinalPrice => Math.Round((Price ?? 0) * (100 - (Discount ?? 0)) / 100m, 2);

        public string OldPriceText => (Price ?? 0).ToString("0.00");

        public string FinalPriceText => FinalPrice.ToString("0.00");

        public string DiscountText => (Discount ?? 0) + "%";

        public Visibility OldPriceVisibility => HasDiscount ? Visibility.Visible : Visibility.Collapsed;

        public Brush DiscountBackground
        {
            get
            {
                // Товара нет на складе — голубая строка
                if (Quantity.HasValue && Quantity.Value == 0)
                {
                    return new SolidColorBrush(Colors.LightBlue);
                }

                // Скидка больше 12% — фон #F4A460
                if (Discount.HasValue && Discount.Value > 12)
                {
                    return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F4A460"));
                }

                return new SolidColorBrush(Colors.White);
            }
        }
    }
}
