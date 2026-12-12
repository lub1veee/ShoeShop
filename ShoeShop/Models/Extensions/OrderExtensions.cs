namespace ShoeShop.Models;

public partial class Order
{
    public string ItemsDisplay =>
        string.Join(", ", OrderProducts.Select(op => $"{op.IdProductNavigation?.Article}, {op.Quantity}"));

    public string StatusName => Status?.Name?.Trim() ?? "";

    public string AddressDisplay => AdressPoint?.Adress ?? "";

    public string OrderDateDisplay => DateOrder.ToString("dd.MM.yyyy");

    public string DeliveryDateDisplay => DateDelivery.ToString("dd.MM.yyyy");
}