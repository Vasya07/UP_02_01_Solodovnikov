using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace UP_02_01_Construction_Materials.Pages
{
    public partial class ProductEditWindow : Window
    {
        private UP_02_01_Demo_BuildersEntities _db = new UP_02_01_Demo_BuildersEntities();
        private Products _currentProduct;
        private string _newPhotoPath;

        public ProductEditWindow(int productId)
        {
            InitializeComponent();

            try
            {
                CategoryCombo.ItemsSource = _db.Category.OrderBy(c => c.category_name).ToList();
                ManufactureCombo.ItemsSource = _db.Manufactures.OrderBy(m => m.manufacture_name).ToList();
                SupplierCombo.ItemsSource = _db.Suppliers.OrderBy(s => s.supplier_name).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки справочников: {ex.Message}\nОбратитесь к системному администратору!", "Критическая ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            if (productId > 0)
            {
                _currentProduct = _db.Products.FirstOrDefault(p => p.product_id == productId);
                if (_currentProduct == null)
                {
                    MessageBox.Show("Товар не найден!", "Неуспешный поиск товара", MessageBoxButton.OK, MessageBoxImage.Error);
                    Close();
                    return;
                }

                Title = "Редактирование товара";
                IdPanel.Visibility = Visibility.Visible;
                DeleteButton.Visibility = Visibility.Visible;
                IdBox.Text = _currentProduct.product_id.ToString();
                NameBox.Text = _currentProduct.product_name;
                DescBox.Text = _currentProduct.product_descr;
                PriceBox.Text = _currentProduct.price.ToString("0.00", CultureInfo.CurrentCulture);
                UnitBox.Text = _currentProduct.unit_name;
                QuantityBox.Text = _currentProduct.quantity.ToString();
                DiscountBox.Text = (_currentProduct.current_discount ?? 0).ToString();

                CategoryCombo.SelectedValue = _currentProduct.category_id;
                ManufactureCombo.SelectedValue = _currentProduct.manufacture_id;
                SupplierCombo.SelectedValue = _currentProduct.provider_id;

                ProductImage.Source = LoadProductImage(_currentProduct.photo);
            }
            else
            {
                _currentProduct = new Products();
                Title = "Добавление товара";
                IdPanel.Visibility = Visibility.Collapsed;
                DeleteButton.Visibility = Visibility.Collapsed;
                QuantityBox.Text = "0";
                DiscountBox.Text = "0";
                ProductImage.Source = LoadPlaceholder();
            }
        }

        private void UploadPhoto_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Изображения (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp|Все файлы (*.*)|*.*";

            if (openFileDialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                BitmapImage bitmap = LoadImageWithoutLock(openFileDialog.FileName);

                if (bitmap.PixelWidth > 300 || bitmap.PixelHeight > 200)
                {
                    MessageBox.Show(
                        "Разрешение фотографии слишком большое. Пожалуйста, выберите изображение с разрешением не более 300×200 пикселей",
                        "Слишком большое изображение",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                _newPhotoPath = openFileDialog.FileName;
                ProductImage.Source = bitmap;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось открыть выбранный файл как изображение: {ex.Message}\nОбратитесь к системному администратору!", "Критическая ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(NameBox.Text) ||
                    string.IsNullOrWhiteSpace(UnitBox.Text) ||
                    CategoryCombo.SelectedItem == null ||
                    ManufactureCombo.SelectedItem == null ||
                    SupplierCombo.SelectedItem == null)
                {
                    MessageBox.Show(
                        "Заполните обязательные поля: наименование, категория, производитель, поставщик и единица измерения",
                        "Проверка заполнения обязательных полей",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                decimal price;
                string priceText = PriceBox.Text.Trim();
                if (!decimal.TryParse(priceText, NumberStyles.Number, CultureInfo.CurrentCulture, out price) &&
                    !decimal.TryParse(priceText, NumberStyles.Number, CultureInfo.InvariantCulture, out price))
                {
                    MessageBox.Show("Введите корректную цену товара, например 440,00", "Неккоректная цена товара", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (price < 0)
                {
                    MessageBox.Show("Цена товара не может быть отрицательной", "Мы же на работаем в убыток, верно?", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                int quantity;
                if (!int.TryParse(QuantityBox.Text.Trim(), out quantity) || quantity < 0)
                {
                    MessageBox.Show("Количество на складе должно быть целым неотрицательным числом", "Количество всегда целое И неотрицательное",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                int discount = 0;
                if (!string.IsNullOrWhiteSpace(DiscountBox.Text.Trim()) &&
                    (!int.TryParse(DiscountBox.Text.Trim(), out discount) || discount < 0 || discount > 100))
                {
                    MessageBox.Show("Скидка должна быть целым числом от 0 до 100 процентов", "Неккоректная скидка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string oldPhoto = _currentProduct.photo;
                string createdPhoto = null;

                try
                {
                    if (_newPhotoPath != null)
                    {
                        string imagesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
                        Directory.CreateDirectory(imagesFolder);

                        string newFileName = Guid.NewGuid().ToString("N") + Path.GetExtension(_newPhotoPath);
                        string destinationPath = Path.Combine(imagesFolder, newFileName);
                        File.Copy(_newPhotoPath, destinationPath, true);

                        createdPhoto = newFileName;
                        _currentProduct.photo = newFileName;
                    }

                    if (string.IsNullOrWhiteSpace(_currentProduct.article))
                    {
                        _currentProduct.article = "ART-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper();
                    }

                    _currentProduct.product_name = NameBox.Text.Trim();
                    _currentProduct.product_descr = DescBox.Text;
                    _currentProduct.price = price;
                    _currentProduct.unit_name = UnitBox.Text.Trim();
                    _currentProduct.quantity = quantity;
                    _currentProduct.current_discount = discount;
                    _currentProduct.category_id = ((Category)CategoryCombo.SelectedItem).category_id;
                    _currentProduct.manufacture_id = ((Manufactures)ManufactureCombo.SelectedItem).manufacture_id;
                    _currentProduct.provider_id = ((Suppliers)SupplierCombo.SelectedItem).supplier_id;

                    if (_currentProduct.product_id == 0)
                    {
                        _db.Products.Add(_currentProduct);
                    }

                    _db.SaveChanges();

                    if (createdPhoto != null && !string.IsNullOrWhiteSpace(oldPhoto))
                    {
                        DeletePhotoFile(oldPhoto);
                    }

                    MessageBox.Show("Товар успешно сохранён!", "Сохранение", MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                }
                catch
                {
                    if (createdPhoto != null)
                    {
                        _currentProduct.photo = oldPhoto;
                        DeletePhotoFile(createdPhoto);
                    }

                    throw;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения товара: {ex.Message}\nОбратитесь к системному администратору!", "Критическая ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (_currentProduct == null || _currentProduct.product_id == 0)
            {
                return;
            }

            try
            {
                bool isInOrders = _db.OrderItems.Any(oi => oi.article == _currentProduct.article);
                if (isInOrders)
                {
                    MessageBox.Show("Этот товар нельзя удалить, так как он присутствует в заказах", "Неудаляемый товар", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (MessageBox.Show("Вы уверены, что хотите удалить товар?", "Подтверждение удаления товара",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning) != MessageBoxResult.Yes)
                {
                    return;
                }

                string photo = _currentProduct.photo;
                _db.Products.Remove(_currentProduct);
                _db.SaveChanges();
                DeletePhotoFile(photo);

                MessageBox.Show("Товар удалён!", "Удаление", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления товара: {ex.Message}\nОбратитесь к системному администратору!", "Критическая ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private BitmapImage LoadProductImage(string photoName)
        {
            if (string.IsNullOrWhiteSpace(photoName))
            {
                return LoadPlaceholder();
            }

            string fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", photoName);
            if (File.Exists(fullPath))
            {
                return LoadImageWithoutLock(fullPath);
            }

            try
            {
                var uri = new Uri($"pack://application:,,,/Images/{photoName}");
                if (Application.GetResourceStream(uri) != null)
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = uri;
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    bitmap.Freeze();
                    return bitmap;
                }
            }
            catch
            {
            }

            return LoadPlaceholder();
        }

        private BitmapImage LoadPlaceholder()
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri("pack://application:,,,/Images/picture.png");
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }

        private BitmapImage LoadImageWithoutLock(string path)
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(path, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }

        private void DeletePhotoFile(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return;
            }

            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", Path.GetFileName(fileName));
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
            }
        }
    }
}
