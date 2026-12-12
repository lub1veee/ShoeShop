using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using ShoeShop.Models;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ShoeShop.Windows
{
    public class SizeStockRow
    {
        public int Size { get; set; }

        public int Stock { get; set; }
    }

    public partial class ProductEditWindow : Window
    {
        private const int ImageWidth = 300;
        private const int ImageHeight = 200;
        private const int SizeColumnMaxLength = 50;

        private readonly int? _productId;
        private readonly bool _isNew;
        private readonly Product _loadedProduct;
        private readonly ObservableCollection<SizeStockRow> _sizeRows = new ObservableCollection<SizeStockRow>();
        private string? _selectedImageSourcePath;

        public ProductEditWindow(int? productId)
        {
            InitializeComponent();
            _productId = productId;
            _isNew = productId == null;
            App.Context.ChangeTracker.Clear();
            _loadedProduct = _isNew
                ? new Product()
                : App.Context.Products
                    .AsNoTracking()
                    .Include(p => p.Supplier)
                    .Include(p => p.ProductSizeStocks)
                    .First(p => p.Id == productId!.Value);

            Title = _isNew ? "Обувь — Добавление товара" : "Обувь — Редактирование товара";
            SizesDataGrid.ItemsSource = _sizeRows;
            LoadLookups();
            FillForm();
        }

        private void LoadLookups()
        {
            try
            {
                CategoryComboBox.ItemsSource = App.Context.Categories
                    .AsNoTracking().OrderBy(c => c.Name).ToList();
                ManufacturerComboBox.ItemsSource = App.Context.Manufacturers
                    .AsNoTracking().OrderBy(m => m.Name).ToList();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка загрузки справочников: {ex}");
                MessageBox.Show(
                    "Не удалось загрузить справочники из базы данных.\n\n" + GetErrorText(ex),
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FillForm()
        {
            HeaderTextBlock.Text = _isNew ? "Добавление товара" : "Редактирование товара";
            ProductImage.Source = _loadedProduct.ImageSource;
            IdPanel.Visibility = _isNew ? Visibility.Collapsed : Visibility.Visible;

            if (_isNew)
            {
                UpdateTotal();
                return;
            }

            IdTextBox.Text = _loadedProduct.Id.ToString();
            ArticleTextBox.Text = _loadedProduct.Article;
            NameTextBox.Text = _loadedProduct.NameProduct;
            CategoryComboBox.SelectedValue = _loadedProduct.CategoryId;
            DescriptionTextBox.Text = _loadedProduct.Description;
            ManufacturerComboBox.SelectedValue = _loadedProduct.ManufacturerId;
            SupplierTextBox.Text = _loadedProduct.Supplier?.Name ?? "";
            PriceTextBox.Text = _loadedProduct.Price.ToString("0.##", CultureInfo.InvariantCulture);
            UnitTextBox.Text = _loadedProduct.Unit;
            SaleTextBox.Text = _loadedProduct.Sale.ToString();

            foreach (ProductSizeStock stock in _loadedProduct.ProductSizeStocks.OrderBy(ps => ps.Size))
            {
                _sizeRows.Add(new SizeStockRow { Size = stock.Size, Stock = stock.Stock });
            }

            UpdateTotal();
        }

        private void UpdateTotal()
        {
            TotalTextBlock.Text = $"Всего на складе: {_sizeRows.Sum(s => s.Stock)}";
        }
        private void SizesDataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            Dispatcher.BeginInvoke(UpdateTotal, DispatcherPriority.Background);
        }

        private void AddSizeButton_Click(object sender, RoutedEventArgs e)
        {
            _sizeRows.Add(new SizeStockRow { Size = 0, Stock = 0 });
            SizesDataGrid.SelectedItem = _sizeRows.Last();
            SizesDataGrid.ScrollIntoView(_sizeRows.Last());
        }

        private void RemoveSizeButton_Click(object sender, RoutedEventArgs e)
        {
            if (SizesDataGrid.SelectedItem is not SizeStockRow selected)
            {
                MessageBox.Show(
                    "Выберите в таблице строку с размером, которую нужно удалить.",
                    "Строка не выбрана", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            _sizeRows.Remove(selected);
            UpdateTotal();
        }

        private void ChooseImageButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите изображение товара",
                Filter = "Изображения (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg"
            };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                var preview = new BitmapImage();
                preview.BeginInit();
                preview.CacheOption = BitmapCacheOption.OnLoad;
                preview.UriSource = new Uri(dialog.FileName);
                preview.EndInit();
                ProductImage.Source = preview;
                _selectedImageSourcePath = dialog.FileName;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка открытия изображения: {ex}");
                _selectedImageSourcePath = null;
                MessageBox.Show(
                    "Не удалось открыть выбранный файл. Выберите корректное изображение PNG или JPG.",
                    "Ошибка изображения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private string Validate(out decimal price, out int sale)
        {
            var errors = new StringBuilder();
            string article = ArticleTextBox.Text.Trim();
            int editedId = _productId ?? 0;

            if (article.Length == 0)
            {
                errors.AppendLine("• Укажите артикул товара.");
            }
            else if (App.Context.Products.AsNoTracking()
                .Any(p => p.Article == article && p.Id != editedId))
            {
                errors.AppendLine("• Товар с таким артикулом уже существует. Укажите другой артикул.");
            }

            if (string.IsNullOrWhiteSpace(NameTextBox.Text))
            {
                errors.AppendLine("• Укажите наименование товара.");
            }

            if (CategoryComboBox.SelectedValue == null)
            {
                errors.AppendLine("• Выберите категорию из списка.");
            }

            if (ManufacturerComboBox.SelectedValue == null)
            {
                errors.AppendLine("• Выберите производителя из списка.");
            }

            if (string.IsNullOrWhiteSpace(SupplierTextBox.Text))
            {
                errors.AppendLine("• Укажите поставщика.");
            }

            if (string.IsNullOrWhiteSpace(UnitTextBox.Text))
            {
                errors.AppendLine("• Укажите единицу измерения.");
            }

            bool isPriceValid = decimal.TryParse(
                PriceTextBox.Text.Trim().Replace(',', '.'),
                NumberStyles.Number, CultureInfo.InvariantCulture, out price);

            if (!isPriceValid || price < 0 || Math.Round(price, 2) != price)
            {
                errors.AppendLine("• Цена должна быть числом не меньше 0, не более двух знаков после запятой.");
            }

            if (!int.TryParse(SaleTextBox.Text.Trim(), out sale) || sale < 0 || sale > 100)
            {
                errors.AppendLine("• Скидка должна быть целым числом от 0 до 100.");
            }

            ValidateSizes(errors);
            return errors.ToString();
        }
        private void ValidateSizes(StringBuilder errors)
        {
            if (_sizeRows.Any(row => row.Size <= 0))
            {
                errors.AppendLine("• Размер в таблице должен быть целым числом больше 0.");
            }

            if (_sizeRows.GroupBy(row => row.Size).Any(group => group.Count() > 1))
            {
                errors.AppendLine("• Размеры в таблице не должны повторяться. Объедините одинаковые строки.");
            }

            if (_sizeRows.Any(row => row.Stock < 0))
            {
                errors.AppendLine("• Количество по размеру не может быть отрицательным.");
            }

            if (BuildSizeSummary().Length > SizeColumnMaxLength)
            {
                errors.AppendLine("• Слишком много размеров: их список не помещается в поле товара.");
            }
        }
        private string BuildSizeSummary()
        {
            return string.Join(", ", _sizeRows.Select(row => row.Size).OrderBy(size => size));
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            SizesDataGrid.CommitEdit(DataGridEditingUnit.Row, true);
            UpdateTotal();

            string errors = Validate(out decimal price, out int sale);

            if (errors.Length > 0)
            {
                MessageBox.Show(
                    "Исправьте следующие ошибки и повторите сохранение:\n\n" + errors,
                    "Ошибка ввода данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string? oldImage = null;
            string? newImage = null;
            bool isSaved = false;

            try
            {
                App.Context.ChangeTracker.Clear();
                int supplierId = GetOrCreateSupplierId(SupplierTextBox.Text.Trim());
                using var transaction = App.Context.Database.BeginTransaction();

                Product product = _isNew
                    ? new Product
                    {
                        Id = App.Context.Products.Any() ? App.Context.Products.Max(item => item.Id) + 1 : 1
                    }
                    : App.Context.Products
                        .Include(p => p.ProductSizeStocks)
                        .First(p => p.Id == _productId!.Value);

                oldImage = product.Image;

                if (_selectedImageSourcePath != null)
                {
                    newImage = SaveImageToAppFolder(_selectedImageSourcePath);
                    product.Image = newImage;
                }

                product.Article = ArticleTextBox.Text.Trim();
                product.NameProduct = NameTextBox.Text.Trim();
                product.CategoryId = (int)CategoryComboBox.SelectedValue;
                product.Description = DescriptionTextBox.Text.Trim();
                product.ManufacturerId = (int)ManufacturerComboBox.SelectedValue;
                product.SupplierId = supplierId;
                product.Price = price;
                product.Unit = UnitTextBox.Text.Trim();
                product.Sale = sale;
                product.Size = BuildSizeSummary();

                if (_isNew)
                {
                    App.Context.Products.Add(product);
                }

                App.Context.SaveChanges();

                if (!_isNew)
                {
                    App.Context.ProductSizeStocks.RemoveRange(product.ProductSizeStocks.ToList());
                    App.Context.SaveChanges();
                }

                foreach (SizeStockRow row in _sizeRows)
                {
                    App.Context.ProductSizeStocks.Add(new ProductSizeStock
                    {
                        ProductId = product.Id,
                        Size = row.Size,
                        Stock = row.Stock
                    });
                }

                App.Context.SaveChanges();
                transaction.Commit();
                isSaved = true;
                App.Context.ChangeTracker.Clear();
                if (newImage != null)
                {
                    TryDeleteImageFile(oldImage);
                }

                MessageBox.Show(
                    "Данные товара сохранены.",
                    "Сохранение выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка сохранения товара: {ex}");
                App.Context.ChangeTracker.Clear();

                if (!isSaved && newImage != null)
                {
                    TryDeleteImageFile(newImage);
                }

                MessageBox.Show(
                    "Не удалось сохранить товар. Проверьте подключение к базе данных и повторите попытку.\n\n"
                    + GetErrorText(ex),
                    "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static int GetOrCreateSupplierId(string name)
        {
            Supplier? existing = App.Context.Suppliers
                .AsNoTracking()
                .FirstOrDefault(s => s.Name == name);

            if (existing != null)
            {
                return existing.Id;
            }

            var supplier = new Supplier
            {
                Id = App.Context.Suppliers.Any() ? App.Context.Suppliers.Max(s => s.Id) + 1 : 1,
                Name = name
            };
            App.Context.Suppliers.Add(supplier);
            App.Context.SaveChanges();
            App.Context.ChangeTracker.Clear();
            return supplier.Id;
        }
        private static string SaveImageToAppFolder(string sourceFilePath)
        {
            var source = new BitmapImage();
            source.BeginInit();
            source.CacheOption = BitmapCacheOption.OnLoad;
            source.UriSource = new Uri(sourceFilePath);
            source.EndInit();

            double scale = Math.Min(
                (double)ImageWidth / source.PixelWidth,
                (double)ImageHeight / source.PixelHeight);
            double width = source.PixelWidth * scale;
            double height = source.PixelHeight * scale;
            var targetRect = new Rect(
                (ImageWidth - width) / 2, (ImageHeight - height) / 2, width, height);

            var visual = new DrawingVisual();
            using (DrawingContext drawing = visual.RenderOpen())
            {
                drawing.DrawRectangle(Brushes.White, null, new Rect(0, 0, ImageWidth, ImageHeight));
                drawing.DrawImage(source, targetRect);
            }

            var bitmap = new RenderTargetBitmap(ImageWidth, ImageHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));

            string fileName = $"{Guid.NewGuid():N}.png";
            string fullPath = Product.GetImageFullPath(fileName);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

            using (FileStream stream = File.Create(fullPath))
            {
                encoder.Save(stream);
            }

            return fileName;
        }
        private static void TryDeleteImageFile(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)
                || string.Equals(fileName, Product.PlaceholderFileName, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            try
            {
                string fullPath = Product.GetImageFullPath(fileName);

                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }
            }
            catch (IOException ex)
            {
                Debug.WriteLine($"Не удалось удалить файл {fileName}: {ex.Message}");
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