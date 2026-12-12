using Microsoft.EntityFrameworkCore;
using ShoeShop.Models;
using ShoeShop.Services;
using ShoeShop.Windows;
using System.Diagnostics;
using System.Windows;

namespace ShoeShop
{
    public partial class AuthWndow : Window
    {
        public AuthWndow()
        {
            InitializeComponent();
        }

        private void AuthClick(object sender, RoutedEventArgs e)
        {
            string loginUser = LoginBox.Text.Trim();
            string passUser = PasswordInput.Password;

            if (loginUser == "" || passUser == "")
            {
                MessageBox.Show(
                    "Введите логин и пароль либо нажмите «Войти как гость».",
                    "Не заполнены поля", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                User? user = App.Context.Users
                    .AsNoTracking()
                    .FirstOrDefault(item => item.Login == loginUser);

                if (user == null)
                {
                    MessageBox.Show(
                        "Пользователь с таким логином не найден. Проверьте логин и повторите ввод.",
                        "Ошибка авторизации", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (passUser != user.Password)
                {
                    MessageBox.Show(
                        "Неверный пароль. Проверьте раскладку клавиатуры и повторите ввод.",
                        "Ошибка авторизации", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                Session.CurrentUser = user;
                OpenCatalog();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка авторизации: {ex}");
                MessageBox.Show(
                    "Не удалось подключиться к базе данных. Убедитесь, что SQL Server запущен.\n\n"
                    + ex.Message,
                    "Ошибка подключения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GuestClick(object sender, RoutedEventArgs e)
        {
            Session.CurrentUser = null;
            OpenCatalog();
        }

        private void OpenCatalog()
        {
            new CatalogWindow().Show();
            Close();
        }
    }
}