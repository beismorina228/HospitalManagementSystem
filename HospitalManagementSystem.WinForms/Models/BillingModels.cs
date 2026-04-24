using System;

namespace HospitalManagementSystem.WinForms.Models
{
    public sealed class Invoice
    {
        public int InvoiceId { get; set; }
        public int PatientId { get; set; }
        public int? AppointmentId { get; set; }
        public int? AdmissionId { get; set; }
        public DateTime InvoiceDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string PaymentStatus { get; set; }
        public DateTime? PaidDate { get; set; }
        public string Notes { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public sealed class InvoiceItem
    {
        public int InvoiceItemId { get; set; }
        public int InvoiceId { get; set; }
        public string ItemType { get; set; }
        public string Description { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
    }

    public sealed class InvoiceSummary
    {
        public int InvoiceId { get; set; }
        public int PatientId { get; set; }
        public int? AppointmentId { get; set; }
        public int? AdmissionId { get; set; }
        public string PatientName { get; set; }
        public DateTime InvoiceDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string PaymentStatus { get; set; }
        public DateTime? PaidDate { get; set; }
        public string Notes { get; set; }
    }
}
