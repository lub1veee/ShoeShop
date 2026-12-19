using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ProcurementLibrary
{
    public sealed class ProcurementCalculationResult
    {
        public int RequiredCount { get; set; }
        public decimal ReserveCount { get; set; }
        public decimal TotalUnitsToCover { get; set; }
        public int PackageCount { get; set; }
        public int PurchaseUnits { get; set; }
        public string ProductName { get; set; }
        public string CategoryName { get; set; }
        public string SupplierName { get; set; }
        public string Unit { get; set; }
    }
}
