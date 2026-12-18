using Microsoft.EntityFrameworkCore;
using ShoeShop.Models;
using System.Diagnostics;
using System.Windows;

namespace ShoeShop.Windows
{
    public partial class OrderEditWindow : Window
    {
        private const int ClientRoleId = 1;

        private readonly int? _orderId;
        private readonly Order? _loadedOrder;
        public OrderEditWindow(int? orderId)
        {
            InitializeComponent();
            _orderId = orderId;

            App.Context.ChangeTracker.Clear();
            _loadedOrder = orderId == null
                ? null
                : App.Context.Orders
                    .AsNoTracking()
                    .Include(item => item.OrderProducts).ThenInclude(item => item.IdProductNavigation)
                    .First(item => item.Id == orderId.Value);

            Title = _loadedOrder == null ? "Обувь — Добавление заказа" : "Обувь — Редактирование заказа";
            LoadLookups();
            FillForm();
        }

        private void LoadLookups()
        {
            try
            {
                StatusComboBox.ItemsSource = App.Context.Statuses
                    .AsNoTracking().OrderBy(item => item.Id).ToList();
                PointComboBox.ItemsSource = App.Context.AdressPoints
                    .AsNoTracking().OrderBy(item => item.Adress).ToList();
                ClientComboBox.ItemsSource = App.Context.Users
                    .AsNoTracking()
                    .Where(item => item.RoleId == ClientRoleId)
                    .OrderBy(item => item.FullName)
                    .ToList();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка загрузки справочников: {ex}");
                MessageBox.Show(
                    "Не удалось загрузить справочники.\n\n" + GetErrorText(ex),
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FillForm()
        {
            if (_loadedOrder == null)
            {
                HeaderTextBlock.Text = "Добавление заказа";
                OrderDatePicker.SelectedDate = DateTime.Today;
                return;
            }

            HeaderTextBlock.Text = $"Редактирование заказа №{_loadedOrder.Id}";
            ItemsTextBox.Text = string.Join(
                Environment.NewLine,
                _loadedOrder.OrderProducts.Select(
                    item => $"{item.IdProductNavigation.Article}, {item.Quantity}"));
            ClientComboBox.SelectedValue = _loadedOrder.UserId;
            GetCodeTextBox.Text = _loadedOrder.GetCode.ToString();
            StatusComboBox.SelectedValue = _loadedOrder.StatusId;
            PointComboBox.SelectedValue = _loadedOrder.AdressPointId;
            OrderDatePicker.SelectedDate = _loadedOrder.DateOrder.ToDateTime(TimeOnly.MinValue);
            DeliveryDatePicker.SelectedDate = _loadedOrder.DateDelivery.ToDateTime(TimeOnly.MinValue);
        }
        private bool TryParseItems(out List<(int ProductId, int Quantity)> items, out string error)
        {
            items = new List<(int ProductId, int Quantity)>();
            error = "";
            var parsed = new List<(string Article, int Quantity)>();
            string[] lines = ItemsTextBox.Text.Split(
                new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            if (lines.Length == 0)
            {
                error = "• Укажите хотя бы одну позицию в формате: АРТИКУЛ, количество.";
                return false;
            }

            foreach (string line in lines)
            {
                string[] parts = line.Split(',');

                if (parts.Length != 2
                    || string.IsNullOrWhiteSpace(parts[0])
                    || !int.TryParse(parts[1].Trim(), out int quantity)
                    || quantity <= 0)
                {
                    error = $"• Строка «{line.Trim()}» заполнена неверно. Ожидается: АРТИКУЛ, количество (целое больше 0).";
                    return false;
                }

                parsed.Add((parts[0].Trim(), quantity));
            }

            string? duplicate = parsed
                .GroupBy(item => item.Article)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .FirstOrDefault();

            if (duplicate != null)
            {
                error = $"• Артикул «{duplicate}» указан несколько раз. Объедините позиции в одну строку.";
                return false;
            }

            List<string> articles = parsed.Select(item => item.Article).ToList();
            Dictionary<string, int> found = App.Context.Products
                .AsNoTracking()
                .Where(item => articles.Contains(item.Article))
                .ToDictionary(item => item.Article, item => item.Id);
            string? missing = articles.FirstOrDefault(article => !found.ContainsKey(article));

            if (missing != null)
            {
                error = $"• Товар с артикулом «{missing}» не найден в базе данных. Проверьте артикул.";
                return false;
            }

            items = parsed.Select(item => (found[item.Article], item.Quantity)).ToList();
            return true;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            var errors = new List<string>();

            if (!TryParseItems(out List<(int ProductId, int Quantity)> items, out string itemsError))
            {
                errors.Add(itemsError);
            }

            if (ClientComboBox.SelectedValue == null)
            {
                errors.Add("• Выберите клиента.");
            }

            if (!int.TryParse(GetCodeTextBox.Text.Trim(), out int getCode) || getCode <= 0)
            {
                errors.Add("• Код для получения должен быть целым числом больше 0.");
            }

            if (StatusComboBox.SelectedValue == null)
            {
                errors.Add("• Выберите статус заказа.");
            }

            if (PointComboBox.SelectedValue == null)
            {
                errors.Add("• Выберите адрес пункта выдачи.");
            }

            if (OrderDatePicker.SelectedDate == null)
            {
                errors.Add("• Укажите дату заказа.");
            }

            if (DeliveryDatePicker.SelectedDate == null)
            {
                errors.Add("• Укажите дату выдачи.");
            }

            if (OrderDatePicker.SelectedDate != null
                && DeliveryDatePicker.SelectedDate != null
                && DeliveryDatePicker.SelectedDate < OrderDatePicker.SelectedDate)
            {
                errors.Add("• Дата выдачи не может быть раньше даты заказа.");
            }

            if (errors.Count > 0)
            {
                MessageBox.Show(
                    "Исправьте ошибки и повторите сохранение:\n\n" + string.Join("\n", errors),
                    "Ошибка ввода данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                App.Context.ChangeTracker.Clear();

                using var transaction = App.Context.Database.BeginTransaction();
                Order order;

                if (_orderId == null)
                {
                    order = new Order
                    {
                        Id = App.Context.Orders.Any() ? App.Context.Orders.Max(item => item.Id) + 1 : 1
                    };
                    App.Context.Orders.Add(order);
                }
                else
                {
                    order = App.Context.Orders
                        .Include(item => item.OrderProducts)
                        .First(item => item.Id == _orderId.Value);
                }

                order.UserId = (int)ClientComboBox.SelectedValue;
                order.GetCode = getCode;
                order.StatusId = (int)StatusComboBox.SelectedValue;
                order.AdressPointId = (int)PointComboBox.SelectedValue;
                order.DateOrder = DateOnly.FromDateTime(OrderDatePicker.SelectedDate!.Value);
                order.DateDelivery = DateOnly.FromDateTime(DeliveryDatePicker.SelectedDate!.Value);
                App.Context.SaveChanges();

                if (_orderId != null)
                {
                    App.Context.OrderProducts.RemoveRange(order.OrderProducts.ToList());
                    App.Context.SaveChanges();
                }

                foreach ((int productId, int quantity) in items)
                {
                    App.Context.OrderProducts.Add(new OrderProduct
                    {
                        IdOrder = order.Id,
                        IdProduct = productId,
                        Quantity = quantity
                    });
                }

                App.Context.SaveChanges();
                transaction.Commit();
                App.Context.ChangeTracker.Clear();
                MessageBox.Show(
                    "Данные заказа сохранены.",
                    "Сохранение выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка сохранения заказа: {ex}");
                App.Context.ChangeTracker.Clear();
                MessageBox.Show(
                    "Не удалось сохранить заказ. Проверьте подключение к базе данных и повторите попытку.\n\n"
                    + GetErrorText(ex),
                    "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static string GetErrorText(Exception ex)
        {
            return ex.InnerException?.Message ?? ex.Message;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            App.Context.ChangeTracker.Clear();
            DialogResult = false;
        }
    }
}