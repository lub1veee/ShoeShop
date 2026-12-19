using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ProcurementLibrary
{
    public sealed class ProcurementItem
    {
        public string ProductName { get; set; }
        public string Article { get; set; }
        public string Unit { get; set; }
        public string CategoryName { get; set; }
        public string SupplierName { get; set; }
        public int UnitsPerPackage { get; set; }
        public decimal ReservePercent { get; set; }
    }
}
