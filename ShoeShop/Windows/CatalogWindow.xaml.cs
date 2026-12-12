using Microsoft.EntityFrameworkCore;
using ShoeShop.Models;
using ShoeShop.Services;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;

namespace ShoeShop.Windows
{
    public partial class CatalogWindow : Window
    {
        private const string AllSuppliersText = "Все поставщики";

        private List<Product> _allProducts = new List<Product>();
        private bool _isInitialized;

        public CatalogWindow()
        {
            InitializeComponent();
            UserNameTextBlock.Text = Session.DisplayName;
            ConfigureInterfaceByRole();
            LoadSuppliersFilter();
            _isInitialized = true;
            LoadProducts();
        }

        private void ConfigureInterfaceByRole()
        {
            SearchPanel.Visibility = Session.IsStaff ? Visibility.Visible : Visibility.Collapsed;
            AddButton.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            DeleteButton.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            OrdersButton.Visibility = Session.IsStaff ? Visibility.Visible : Visibility.Collapsed;
        }

        private void LoadSuppliersFilter()
        {
            if (!Session.IsStaff)
            {
                return;
            }

            try
            {
                var names = new List<string> { AllSuppliersText };
                names.AddRange(App.Context.Suppliers
                    .AsNoTracking()
                    .OrderBy(s => s.Name)
                    .Select(s => s.Name));
                SupplierComboBox.ItemsSource = names;
                SupplierComboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                ShowDatabaseError(ex);
            }
        }

        private void LoadProducts()
        {
            try
            {
                _allProducts = App.Context.Products
                    .Include(p => p.Category)
                    .Include(p => p.Manufacturer)
                    .Include(p => p.Supplier)
                    .Include(p => p.ProductSizeStocks)
                    .AsNoTracking()
                    .OrderBy(p => p.Id)
                    .ToList();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                ShowDatabaseError(ex);
            }
        }

        private void Filter_Changed(object sender, EventArgs e)
        {
            ApplyFilters();
        }
        private void ApplyFilters()
        {
            if (!_isInitialized)
            {
                return;
            }

            IEnumerable<Product> result = _allProducts;

            if (Session.IsStaff)
            {
                string search = SearchTextBox.Text.Trim();

                if (search.Length > 0)
                {
                    result = result.Where(product => MatchesSearch(product, search));
                }

                if (SupplierComboBox.SelectedIndex > 0)
                {
                    string supplier = (string)SupplierComboBox.SelectedItem;
                    result = result.Where(product => product.SupplierName == supplier);
                }

                result = ApplySort(result);
            }

            ProductsListBox.ItemsSource = result.ToList();
        }

        private static bool MatchesSearch(Product product, string search)
        {
            string[] textFields =
            {
                product.Article, product.NameProduct, product.CategoryName, product.Description,
                product.ManufacturerName, product.SupplierName, product.Unit, product.Size
            };

            return textFields.Any(field =>
                field.Contains(search, StringComparison.CurrentCultureIgnoreCase));
        }

        private IEnumerable<Product> ApplySort(IEnumerable<Product> products)
        {
            switch (SortComboBox.SelectedIndex)
            {
                case 1:
                    return products.OrderBy(product => product.Quantity);
                case 2:
                    return products.OrderByDescending(product => product.Quantity);
                default:
                    return products;
            }
        }

        private void ProductsListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (!Session.IsAdmin || ProductsListBox.SelectedItem is not Product selected)
            {
                return;
            }

            OpenEditWindow(selected.Id);
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            OpenEditWindow(null);
        }

        private void OpenEditWindow(int? productId)
        {
            var editWindow = new ProductEditWindow(productId)
            {
                Owner = this
            };

            if (editWindow.ShowDialog() == true)
            {
                LoadProducts();
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProductsListBox.SelectedItem is not Product selected)
            {
                MessageBox.Show(
                    "Выберите в списке товар, который нужно удалить.",
                    "Товар не выбран", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                if (App.Context.OrderProducts.Any(item => item.IdProduct == selected.Id))
                {
                    MessageBox.Show(
                        "Товар «" + selected.NameProduct + "» присутствует в заказах, поэтому его нельзя удалить. "
                        + "Сначала удалите или измените соответствующие заказы.",
                        "Удаление запрещено", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                MessageBoxResult answer = MessageBox.Show(
                    "Удалить товар «" + selected.NameProduct + "»? Это действие необратимо.",
                    "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (answer != MessageBoxResult.Yes)
                {
                    return;
                }

                App.Context.ChangeTracker.Clear();
                Product product = App.Context.Products
                    .Include(p => p.ProductSizeStocks)
                    .First(p => p.Id == selected.Id);

                App.Context.ProductSizeStocks.RemoveRange(product.ProductSizeStocks);
                App.Context.Products.Remove(product);
                App.Context.SaveChanges();
                App.Context.ChangeTracker.Clear();
                LoadProducts();
                MessageBox.Show(
                    "Товар удалён.",
                    "Удаление выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                App.Context.ChangeTracker.Clear();
                ShowDatabaseError(ex);
            }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            Session.CurrentUser = null;
            new AuthWndow().Show();
            Close();
        }

        private static void ShowDatabaseError(Exception ex)
        {
            Debug.WriteLine($"Ошибка работы с БД: {ex}");
            MessageBox.Show(
                "Ошибка при работе с базой данных. Проверьте подключение и повторите действие.\n\n"
                + (ex.InnerException?.Message ?? ex.Message),
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            new OrdersWindow { Owner = this }.ShowDialog();
        }
    }
}