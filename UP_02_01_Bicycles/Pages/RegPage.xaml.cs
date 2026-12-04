using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace UP_02_01_Bicycles.Pages
{
    public partial class RegPage : Page
    {
        private UP_02_01_Demo_BikesEntities _db = new UP_02_01_Demo_BikesEntities();

        public RegPage()
        {
            InitializeComponent();
        }

        private void Register_Button_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string fio = RegFioBox.Text.Trim();
                string login = RegLoginBox.Text.Trim();
                string password = RegPasswordBox.Password;
                string confirmpassword = RegConfirmPasswordBox.Password;
                if (string.IsNullOrEmpty(fio) || string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
                {
                    MessageBox.Show("Пожалуйста, заполните все поля!", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (_db.Users.Any(u => u.login == login))
                {
                    MessageBox.Show("Пользователь с таким логином уже существует!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                if (confirmpassword != password)
                {
                    MessageBox.Show("Пароли не совпадают!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                Users newUser = new Users
                {
                    user_name = fio,
                    login = login,
                    password = password,
                    user_role_id = 3
                };

                _db.Users.Add(newUser);
                _db.SaveChanges();

                MessageBox.Show("Регистрация выполнена успешна!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                NavigationService?.Navigate(new Pages.CatalogPage(newUser.user_name, newUser.user_role_id));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка регистрации: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Back_Button_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new AuthPage());
        }
    }
}