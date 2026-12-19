using System;

namespace ProcurementLibrary
{
    public static class ProcurementCalculator
    {
        public static ProcurementCalculationResult Calculate(int count, ProcurementItem item)
        {
            if (count < 0)
                throw new ArgumentOutOfRangeException("count", "Количество не может быть отрицательным.");

            if (item == null)
                throw new ArgumentNullException("item");

            if (item.UnitsPerPackage <= 0)
                throw new ArgumentOutOfRangeException("item.UnitsPerPackage",
                    "Количество единиц в упаковке должно быть больше нуля.");

            if (item.ReservePercent < 0 || item.ReservePercent > 100)
                throw new ArgumentOutOfRangeException("item.ReservePercent",
                    "Процент страхового запаса должен находиться в диапазоне от 0 до 100.");

            decimal reserveCount = count * item.ReservePercent / 100m;
            decimal totalUnits = count + reserveCount;
            int packages = (int)Math.Ceiling(totalUnits / item.UnitsPerPackage);
            int purchaseUnits = checked(packages * item.UnitsPerPackage);

            return new ProcurementCalculationResult
            {
                RequiredCount = count,
                ReserveCount = reserveCount,
                TotalUnitsToCover = totalUnits,
                PackageCount = packages,
                PurchaseUnits = purchaseUnits,
                ProductName = item.ProductName,
                CategoryName = item.CategoryName,
                SupplierName = item.SupplierName,
                Unit = item.Unit
            };
        }
    }
}
