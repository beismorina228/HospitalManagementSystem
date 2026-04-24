using System;

namespace HospitalManagementSystem.WinForms.Models
{
    public sealed class Medicine
    {
        public int MedicineId { get; set; }
        public string Name { get; set; }
        public int StockQuantity { get; set; }
        public decimal UnitPrice { get; set; }
        public string Description { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
