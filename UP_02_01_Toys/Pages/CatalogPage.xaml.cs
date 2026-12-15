using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace UP_02_01_Toys.Pages
{
    public partial class CatalogPage : Page
    {
        private string _currentUser;
        private int _roleId;
        private UP_02_01_Demo_ToysEntities _db = new UP_02_01_Demo_ToysEntities();
        private List<ProductViewModel> _allProducts = new List<ProductViewModel>();

        public CatalogPage(string username, int roleId)
        {
            InitializeComponent();

            // Защита от null (если ФИО не пришло)
            _currentUser = string.IsNullOrEmpty(username) ? "Пользователь" : username;
            _roleId = roleId;

            if (UserNameTextBlock != null) UserNameTextBlock.Text = _currentUser;
            // Работа наличия/отсутсвия сортировки по ролям
            if (ControlPanel != null)
            {
                if (_roleId == 1 || _roleId == 2) // Админ или Менеджер
                {
                    ControlPanel.Visibility = Visibility.Visible;
                }
                else // Гость и Авторизованный клиент
                {
                    ControlPanel.Visibility = Visibility.Collapsed;
                }
            }
            if (OrdersButton != null) OrdersButton.Visibility = (_roleId == 1 || _roleId == 2) ? Visibility.Visible : Visibility.Collapsed;
            if (AddProductButton != null) AddProductButton.Visibility = _roleId == 1 ? Visibility.Visible : Visibility.Collapsed;

            LoadData();

            // Фильтр по поставщикам: первый пункт сбрасывает фильтр
            var providerNames = _db.Providers
                .Select(p => p.provider_name)
                .OrderBy(n => n)
                .ToList();
            SupplierFilterComboBox.Items.Add("Все поставщики");
            foreach (string providerName in providerNames)
            {
                SupplierFilterComboBox.Items.Add(providerName);
            }
            SupplierFilterComboBox.SelectedIndex = 0;

            if (SearchTextBox != null && SupplierFilterComboBox != null && SortComboBox != null) ApplyFilters();
            else ProductsListBox.ItemsSource = _allProducts;
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new OrdersPage(_currentUser, _roleId));
        }

        private void LoadData()
        {
            try
            {
                var products = _db.Products
                    .AsNoTracking()
                    .Include("Category")
                    .Include("Manufactures")
                    .Include("Providers")
                    .ToList();

                _allProducts.Clear();

                foreach (var p in products)
                {
                    _allProducts.Add(new ProductViewModel
                    {
                        ProductId = p.product_id,
                        Article = p.article,
                        ProductName = p.name ?? "Без названия",
                        CategoryName = p.Category?.category_name ?? "Без категории",
                        Description = p.descr ?? "",
                        ManufactureName = p.Manufactures?.manufacture_name ?? "Неизвестно",
                        SupplierName = p.Providers?.provider_name ?? "Неизвестно",
                        Price = p.price,
                        UnitName = p.unit_name ?? "шт.",
                        Quantity = p.stock_count,
                        Discount = p.discount,
                        ImagePath = GetImagePath(p.photo)
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.GetBaseException().Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private string GetImagePath(string photoName)
        {
            if (string.IsNullOrEmpty(photoName))
                return "pack://application:,,,/images/picture.png";

            // Ищем картинку на диске
            string fullPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images", photoName);
            if (System.IO.File.Exists(fullPath))
            {
                return fullPath;
            }

            // Если на диске нет, пытаемся найти как ресурс (вшитую в exe)
            try
            {
                var uri = new Uri($"pack://application:,,,/images/{photoName}");
                var stream = System.Windows.Application.GetResourceStream(uri);
                if (stream != null) return uri.ToString();
            }
            catch
            {
            }

            // Если ничего не нашли, используем фотографию-заглушку
            return "pack://application:,,,/images/picture.png";
        }

        private void ApplyFilters()
        {
            if (_allProducts == null) return;
            var filtered = _allProducts.AsEnumerable();
            string searchText = SearchTextBox?.Text;
            if (!string.IsNullOrWhiteSpace(searchText))
            {
                string search = searchText.ToLower();
                filtered = filtered.Where(p =>
                    (p.Article != null && p.Article.ToLower().Contains(search)) ||
                    (p.ProductName != null && p.ProductName.ToLower().Contains(search)) ||
                    (p.CategoryName != null && p.CategoryName.ToLower().Contains(search)) ||
                    (p.Description != null && p.Description.ToLower().Contains(search)) ||
                    (p.ManufactureName != null && p.ManufactureName.ToLower().Contains(search)) ||
                    (p.SupplierName != null && p.SupplierName.ToLower().Contains(search)) ||
                    (p.UnitName != null && p.UnitName.ToLower().Contains(search)));

            }

            if (SupplierFilterComboBox?.SelectedIndex > 0 && SupplierFilterComboBox.SelectedItem != null)
            {
                string selectedProvider = SupplierFilterComboBox.SelectedItem.ToString();
                filtered = filtered.Where(p => p.SupplierName == selectedProvider);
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
            if (ProductsListBox != null) ProductsListBox.ItemsSource = filtered.ToList();
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilters();
        private void SupplierFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();
        private void SortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();

        private void Product_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (_roleId != 1) return;
            var selectedVm = (ProductViewModel)ProductsListBox.SelectedItem;
            if (selectedVm == null) return;

            ProductEditWindow editWindow = new ProductEditWindow(selectedVm.ProductId);
            if (editWindow.ShowDialog() == true)
            {
                LoadData();
                ApplyFilters();
            }
        }

        private void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            ProductEditWindow editWindow = new ProductEditWindow(0);
            if (editWindow.ShowDialog() == true)
            {
                LoadData();
                ApplyFilters();
            }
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
        public string Article { get; set; }

        // Признак сниженной цены и её расчёт
        public bool HasDiscount => Discount.HasValue && Discount.Value > 0;
        public decimal FinalPrice => Math.Round((Price ?? 0) * (100 - (Discount ?? 0)) / 100m, 2);
        public string OldPriceText => (Price ?? 0).ToString("0.00");
        public string FinalPriceText => FinalPrice.ToString("0.00");

        public Brush RowBackground // Определяет, какой цвет будет у карточки товара
        {
            get
            {
                // Товара нет на складе — голубой фон
                if (Quantity.HasValue && Quantity.Value == 0)
                {
                    return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ADD8E6"));
                }

                // Скидка больше 17% — фон #FFDEAD
                if (Discount.HasValue && Discount.Value > 17)
                {
                    return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFDEAD"));
                }

                return new SolidColorBrush(Colors.White);
            }
        }
    }
}