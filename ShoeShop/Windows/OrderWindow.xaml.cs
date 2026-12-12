using Microsoft.EntityFrameworkCore;
using ShoeShop.Models;
using ShoeShop.Services;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;

namespace ShoeShop.Windows
{
    public partial class OrdersWindow : Window
    {
        public OrdersWindow()
        {
            InitializeComponent();
            UserNameTextBlock.Text = Session.DisplayName;
            AddButton.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            DeleteButton.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                OrdersListBox.ItemsSource = App.Context.Orders
                    .Include(o => o.AdressPoint)
                    .Include(o => o.Status)
                    .Include(o => o.OrderProducts).ThenInclude(op => op.IdProductNavigation)
                    .AsNoTracking()
                    .OrderBy(o => o.Id)
                    .ToList();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка загрузки заказов: {ex}");
                MessageBox.Show(
                    "Не удалось загрузить заказы из базы данных.\n\n" + GetErrorText(ex),
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OrdersListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (!Session.IsAdmin || OrdersListBox.SelectedItem is not Order selected)
            {
                return;
            }

            OpenEditWindow(selected.Id);
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            OpenEditWindow(null);
        }

        private void OpenEditWindow(int? orderId)
        {
            var editWindow = new OrderEditWindow(orderId)
            {
                Owner = this
            };

            if (editWindow.ShowDialog() == true)
            {
                LoadOrders();
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersListBox.SelectedItem is not Order selected)
            {
                MessageBox.Show(
                    "Выберите в списке заказ, который нужно удалить.",
                    "Заказ не выбран", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            MessageBoxResult answer = MessageBox.Show(
                $"Удалить заказ №{selected.Id}? Это действие необратимо.",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                App.Context.ChangeTracker.Clear();
                Order order = App.Context.Orders
                    .Include(o => o.OrderProducts)
                    .First(o => o.Id == selected.Id);

                App.Context.OrderProducts.RemoveRange(order.OrderProducts);
                App.Context.Orders.Remove(order);
                App.Context.SaveChanges();
                App.Context.ChangeTracker.Clear();
                LoadOrders();
                MessageBox.Show(
                    "Заказ удалён.",
                    "Удаление выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка удаления заказа: {ex}");
                App.Context.ChangeTracker.Clear();
                MessageBox.Show(
                    "Не удалось удалить заказ.\n\n" + GetErrorText(ex),
                    "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static string GetErrorText(Exception ex)
        {
            return ex.InnerException?.Message ?? ex.Message;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}