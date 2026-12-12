using System.IO;
using System.Windows.Media.Imaging;

namespace ShoeShop.Models;
public partial class Product
{
    public const string ImagesFolder = "Resources";
    public const string PlaceholderFileName = "picture.png";

    private const string ResourcePackPrefix = "pack://application:,,,/Resources/";
    private const int HighDiscountThreshold = 15;
    private const string HighDiscountColor = "#2E8B57";
    private const string OutOfStockColor = "#ADD8E6";
    private const string DefaultRowColor = "#FFFFFF";

    public string CategoryName => Category?.Name ?? "";

    public string ManufacturerName => Manufacturer?.Name ?? "";

    public string SupplierName => Supplier?.Name ?? "";
    public int Quantity => ProductSizeStocks.Sum(item => item.Stock);

    public decimal FinalPrice => Math.Round(Price * (100 - Sale) / 100, 2);

    public bool HasDiscount => Sale > 0;

    public string RowBackground
    {
        get
        {
            if (Quantity == 0)
            {
                return OutOfStockColor;
            }

            if (Sale > HighDiscountThreshold)
            {
                return HighDiscountColor;
            }

            return DefaultRowColor;
        }
    }

    public string RowForeground =>
        Quantity > 0 && Sale > HighDiscountThreshold ? "White" : "Black";

    public static string GetImageFullPath(string fileName)
    {
        return Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, ImagesFolder, Path.GetFileName(fileName));
    }
    public BitmapImage? ImageSource
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(Image))
            {
                string fileName = Path.GetFileName(Image);
                string fullPath = GetImageFullPath(fileName);

                if (File.Exists(fullPath))
                {
                    return LoadBitmap(new Uri(fullPath));
                }

                BitmapImage? embedded = TryLoadEmbedded(fileName);

                if (embedded != null)
                {
                    return embedded;
                }
            }

            return TryLoadEmbedded(PlaceholderFileName);
        }
    }
    private static BitmapImage? TryLoadEmbedded(string fileName)
    {
        try
        {
            return LoadBitmap(new Uri(ResourcePackPrefix + fileName));
        }
        catch (IOException)
        {
            return null;
        }
    }

    private static BitmapImage LoadBitmap(Uri imageUri)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.UriSource = imageUri;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }
}