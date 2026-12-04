using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace UP_02_01_Bicycles.Pages
{
    public partial class CatalogPage : Page
    {
        private string _currentUser;
        private int _roleId;
        private UP_02_01_Demo_BikesEntities _db = new UP_02_01_Demo_BikesEntities();

        public CatalogPage(string username, int roleId)
        {
            InitializeComponent();
            _currentUser = username;
            _roleId = roleId;
            UserNameTextBlock.Text = _currentUser;
            LoadData();
        }

        private void LoadData()
        {
            try
            {
                var products = _db.Products
                    .Include("Category")
                    .Include("Manufacture")
                    .Include("Supplier")
                    .ToList();
                List<ProductViewModel> viewModels = new List<ProductViewModel>();

                foreach (var p in products)
                {
                    viewModels.Add(new ProductViewModel
                    {
                        ProductName = p.product_name,
                        CategoryName = p.Category.category_name,
                        Description = p.product_descr,
                        ManufactureName = p.Manufacture.manufacture_name,
                        SupplierName = p.Supplier.supplier_name,
                        Price = p.price,
                        UnitName = p.unit_name,
                        Quantity = p.quantity,
                        Discount = p.current_discount,
                        ImagePath = string.IsNullOrEmpty(p.photo)
                            ? "/images/picture.png"
                            : "/images/" + p.photo
                    });
                }

                ProductsListBox.ItemsSource = viewModels;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Вы уверены, что хотите выйти?", "Подтверждение выхода", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                NavigationService?.Navigate(new AuthPage());
        }
    }
    public class ProductViewModel
    {
        public string ImagePath { get; set; }
        public string ProductName { get; set; }
        public string CategoryName { get; set; }
        public string Description { get; set; }
        public string ManufactureName { get; set; }
        public string SupplierName { get; set; }
        public int? Price { get; set; }
        public string UnitName { get; set; }
        public int? Quantity { get; set; }
        public int? Discount { get; set; }
    }
}