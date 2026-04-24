using System;
using System.Collections.Generic;
using HospitalManagementSystem.WinForms.Data;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Services
{
    public sealed class PharmacyService
    {
        private readonly SqlDatabase _database;

        public PharmacyService(SqlDatabase database)
        {
            _database = database;
        }

        public List<Medicine> GetMedicines(string searchTerm = null)
        {
            return _database.Query(
                @"SELECT *
                FROM Medicines
                WHERE @SearchTerm IS NULL
                    OR Name LIKE '%' + @SearchTerm + '%'
                ORDER BY Name",
                reader => new Medicine
                {
                    MedicineId = reader.GetInt32Safe("MedicineId"),
                    Name = reader.GetStringSafe("Name"),
                    StockQuantity = reader.GetInt32Safe("StockQuantity"),
                    UnitPrice = reader.GetDecimalSafe("UnitPrice"),
                    Description = reader.GetStringSafe("Description"),
                    CreatedAt = reader.GetDateTimeSafe("CreatedAt")
                },
                SqlDatabase.Parameter("@SearchTerm", string.IsNullOrWhiteSpace(searchTerm) ? (object)null : searchTerm.Trim()));
        }

        public int SaveMedicine(Medicine medicine)
        {
            Validate(medicine);

            var duplicateCount = _database.ExecuteScalar<int>(
                @"SELECT COUNT(1)
                FROM Medicines
                WHERE Name = @Name
                    AND MedicineId <> @MedicineId",
                SqlDatabase.Parameter("@Name", medicine.Name.Trim()),
                SqlDatabase.Parameter("@MedicineId", medicine.MedicineId));

            if (duplicateCount > 0)
            {
                throw new InvalidOperationException("A medicine with the same name already exists.");
            }

            if (medicine.MedicineId == 0)
            {
                return _database.ExecuteScalar<int>(
                    @"INSERT INTO Medicines (Name, StockQuantity, UnitPrice, Description)
                    OUTPUT INSERTED.MedicineId
                    VALUES (@Name, @StockQuantity, @UnitPrice, @Description)",
                    SqlDatabase.Parameter("@Name", medicine.Name.Trim()),
                    SqlDatabase.Parameter("@StockQuantity", medicine.StockQuantity),
                    SqlDatabase.Parameter("@UnitPrice", medicine.UnitPrice),
                    SqlDatabase.Parameter("@Description", string.IsNullOrWhiteSpace(medicine.Description) ? (object)null : medicine.Description.Trim()));
            }

            _database.Execute(
                @"UPDATE Medicines
                SET Name = @Name,
                    StockQuantity = @StockQuantity,
                    UnitPrice = @UnitPrice,
                    Description = @Description
                WHERE MedicineId = @MedicineId",
                SqlDatabase.Parameter("@MedicineId", medicine.MedicineId),
                SqlDatabase.Parameter("@Name", medicine.Name.Trim()),
                SqlDatabase.Parameter("@StockQuantity", medicine.StockQuantity),
                SqlDatabase.Parameter("@UnitPrice", medicine.UnitPrice),
                SqlDatabase.Parameter("@Description", string.IsNullOrWhiteSpace(medicine.Description) ? (object)null : medicine.Description.Trim()));

            return medicine.MedicineId;
        }

        public void DeleteMedicine(int medicineId)
        {
            ValidationHelper.EnsureSelection(medicineId, "Medicine");
            _database.Execute("DELETE FROM Medicines WHERE MedicineId = @MedicineId", SqlDatabase.Parameter("@MedicineId", medicineId));
        }

        private static void Validate(Medicine medicine)
        {
            if (medicine == null)
            {
                throw new ArgumentNullException(nameof(medicine));
            }

            ValidationHelper.Required(medicine.Name, "Medicine Name");
            ValidationHelper.Positive(medicine.StockQuantity, "Stock Quantity");
            ValidationHelper.Positive(medicine.UnitPrice, "Unit Price");
        }
    }
}
