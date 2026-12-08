using Microsoft.Win32;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using UP_02_01_Toys;

namespace UP_02_01_Toys
{
    public partial class ProductEditWindow : Window
    {
        private UP_02_01_Demo_ToysEntities _db = new UP_02_01_Demo_ToysEntities();
        private Products _currentProduct;
        private string _newPhotoPath = null;

        public ProductEditWindow(int productId)
        {
            InitializeComponent();
            CategoryCombo.ItemsSource = _db.Category.ToList();
            ManufactureCombo.ItemsSource = _db.Manufactures.ToList();
            SupplierCombo.ItemsSource = _db.Providers.ToList();

            if (productId > 0)
            {
                _currentProduct = _db.Products.FirstOrDefault(p => p.product_id == productId);

                if (_currentProduct == null)
                {
                    MessageBox.Show("Товар не найден!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    Close();
                    return;
                }

                Title = "Редактирование товара";
                IdPanel.Visibility = Visibility.Visible;
                IdBox.Text = _currentProduct.product_id.ToString();
                NameBox.Text = _currentProduct.name;
                DescBox.Text = _currentProduct.descr;
                PriceBox.Text = _currentProduct.price.ToString();
                UnitBox.Text = _currentProduct.unit_name;
                QuantityBox.Text = _currentProduct.stock_count.ToString();
                DiscountBox.Text = _currentProduct.discount.ToString();

                CategoryCombo.SelectedValue = _currentProduct.category_id;
                CategoryCombo.SelectedValuePath = "category_id";
                ManufactureCombo.SelectedValue = _currentProduct.manufacture_id;
                ManufactureCombo.SelectedValuePath = "manufacture_id";
                SupplierCombo.SelectedValue = _currentProduct.provider_id;
                SupplierCombo.SelectedValuePath = "provider_id";

                if (!string.IsNullOrEmpty(_currentProduct.photo))
                {
                    string fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images", _currentProduct.photo);
                    if (File.Exists(fullPath))
                        ProductImage.Source = LoadImageWithoutLock(fullPath);
                    else
                        ProductImage.Source = new BitmapImage(new Uri("pack://application:,,,/images/picture.png"));
                }
                else
                {
                    ProductImage.Source = new BitmapImage(new Uri("pack://application:,,,/images/picture.png"));
                }
            }
            else
            {
                _currentProduct = new Products();
                Title = "Добавление товара";
                IdPanel.Visibility = Visibility.Collapsed;
                ProductImage.Source = new BitmapImage(new Uri("pack://application:,,,/images/picture.png"));
                DeleteButton.Visibility = Visibility.Collapsed;
            }
        }

        private void PriceBox_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            e.Handled = !char.IsDigit(e.Text, 0) && e.Text != "," && e.Text != ".";
        }

        private void UploadPhoto_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Image files (*.jpg, *.jpeg, *.png)|*.jpg;*.jpeg;*.png";

            if (openFileDialog.ShowDialog() == true)
            {
                BitmapImage bitmap = LoadImageWithoutLock(openFileDialog.FileName);
                if (bitmap.PixelWidth > 300 || bitmap.PixelHeight > 200)
                {
                    MessageBox.Show("Разрешение фотографии слишком большое. Пожалуйста, выберите изображение с разрешением не более 300x200", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                _newPhotoPath = openFileDialog.FileName;
                ProductImage.Source = bitmap;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(NameBox.Text) || CategoryCombo.SelectedItem == null ||
                    ManufactureCombo.SelectedItem == null || SupplierCombo.SelectedItem == null)
                {
                    MessageBox.Show("Пожалуйста заполните все обязательные поля", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!decimal.TryParse(PriceBox.Text, out decimal price) || price < 0)
                {
                    MessageBox.Show("Некорректная цена. Пожалуйста введите положительное число", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (!int.TryParse(QuantityBox.Text, out int quantity) || quantity < 0)
                {
                    MessageBox.Show("Некорректное количество. Пожалуйста введите целое положительное число", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (_newPhotoPath != null)
                {
                    string imagesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images");
                    if (!Directory.Exists(imagesFolder)) Directory.CreateDirectory(imagesFolder);
                    string newFileName = Guid.NewGuid().ToString() + Path.GetExtension(_newPhotoPath);
                    string destPath = Path.Combine(imagesFolder, newFileName);

                    // Копируем новый файл (он не занят процессом, так как выбран извне)
                    File.Copy(_newPhotoPath, destPath, true);

                    if (!string.IsNullOrEmpty(_currentProduct.photo))
                    {
                        string oldPath = Path.Combine(imagesFolder, _currentProduct.photo);
                        // Очищаем источник, чтобы попытаться освободить файл
                        ProductImage.Source = null;
                        ForceDeleteFile(oldPath);
                    }

                    _currentProduct.photo = newFileName;
                    ProductImage.Source = LoadImageWithoutLock(destPath);
                }

                _currentProduct.name = NameBox.Text;
                _currentProduct.descr = DescBox.Text;
                _currentProduct.price = price;
                _currentProduct.unit_name = UnitBox.Text;
                _currentProduct.stock_count = quantity;
                _currentProduct.discount = int.Parse(string.IsNullOrEmpty(DiscountBox.Text) ? "0" : DiscountBox.Text);

                _currentProduct.category_id = ((Category)CategoryCombo.SelectedItem).category_id;
                _currentProduct.manufacture_id = ((Manufactures)ManufactureCombo.SelectedItem).manufacture_id;
                _currentProduct.provider_id = ((Providers)SupplierCombo.SelectedItem).provider_id;

                if (string.IsNullOrWhiteSpace(_currentProduct.article))
                    _currentProduct.article = "ART-" + Guid.NewGuid().ToString().Substring(0, 8).ToUpper();

                if (_currentProduct.product_id == 0) _db.Products.Add(_currentProduct);

                _db.SaveChanges();
                MessageBox.Show("Товар успешно сохранен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (_currentProduct == null || _currentProduct.product_id == 0)
                return;

            if (MessageBox.Show("Вы уверены, что хотите удалить товар?", "Подтверждение",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            try
            {
                int productId = _currentProduct.product_id;
                bool isInOrders = _db.OrderItem.Any(oi => oi.product_id == productId);
                if (isInOrders)
                {
                    MessageBox.Show("Этот товар нельзя удалить, так как он присутствует в заказах!",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string photo = _currentProduct.photo;
                _db.Products.Remove(_currentProduct);
                _db.SaveChanges();

                if (!string.IsNullOrEmpty(photo))
                {
                    string imagesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images");
                    string oldPath = Path.Combine(imagesFolder, photo);
                    ProductImage.Source = null;   // отпускаем файл, если он был загружен в Image
                    ForceDeleteFile(oldPath);
                }

                MessageBox.Show("Товар удален!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Вспомогательный метод для загрузки картинки без блокировки файла
        private BitmapImage LoadImageWithoutLock(string path)
        {
            BitmapImage bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad; // Грузим в ОЗУ и отпускаем файл
            bitmap.UriSource = new Uri(path);
            bitmap.EndInit();
            return bitmap;
        }

        // Силовое удаление файла (через переименование, если файл заблокирован)
        private void ForceDeleteFile(string filePath)
        {
            if (!File.Exists(filePath)) return;

            try
            {
                File.Delete(filePath);
            }
            catch (IOException)
            {
                try
                {
                    string tempPath = filePath + ".old_" + Guid.NewGuid().ToString().Substring(0, 4);
                    File.Move(filePath, tempPath);
                    File.Delete(tempPath);
                }
                catch (Exception ex)
                {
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