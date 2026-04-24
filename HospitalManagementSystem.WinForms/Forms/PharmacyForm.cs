using System;
using System.Collections.Generic;
using System.Windows.Forms;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Services;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Forms
{
    public sealed class PharmacyForm : ModuleFormBase
    {
        private readonly TextBox _searchTextBox;
        private readonly DataGridView _grid;
        private readonly TextBox _nameTextBox;
        private readonly NumericUpDown _stockInput;
        private readonly NumericUpDown _priceInput;
        private readonly TextBox _descriptionTextBox;
        private List<Medicine> _medicines;
        private int _selectedMedicineId;

        public PharmacyForm(ServiceRegistry services, SessionUser currentUser, Action<AppModule, int?> navigator)
            : base(services, currentUser, navigator, "Pharmacy", "Track medicine catalog, stock availability, and unit pricing.")
        {
            _medicines = new List<Medicine>();
            _searchTextBox = ControlFactory.CreateTextBox();
            _grid = ControlFactory.CreateGrid();
            _nameTextBox = ControlFactory.CreateTextBox();
            _stockInput = ControlFactory.CreateNumericInput(decimals: 0, increment: 1, maximum: 100000);
            _priceInput = ControlFactory.CreateNumericInput(decimals: 2, increment: 1, maximum: 10000);
            _descriptionTextBox = ControlFactory.CreateTextBox(multiline: true);

            BuildLayout();
            LoadMedicines();
        }

        private void BuildLayout()
        {
            var splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                SplitterDistance = 760,
                FixedPanel = FixedPanel.Panel2
            };

            var listPanel = ControlFactory.CreateSurface(new Padding(12));
            listPanel.Dock = DockStyle.Fill;
            _grid.Dock = DockStyle.Fill;
            listPanel.Controls.Add(_grid);
            listPanel.Controls.Add(ControlFactory.CreateSectionTitle("Medicines", "Search by medicine name and keep inventory ready for prescriptions."));

            var editorPanel = ControlFactory.CreateSurface(new Padding(14));
            editorPanel.Dock = DockStyle.Fill;

            var buttonBar = ControlFactory.CreateButtonBar();
            var newButton = ControlFactory.CreateSecondaryButton("New");
            var saveButton = ControlFactory.CreatePrimaryButton("Save");
            var deleteButton = ControlFactory.CreateDangerButton("Delete");
            var refreshButton = ControlFactory.CreateSecondaryButton("Refresh");
            newButton.Click += (_, __) => ClearForm();
            saveButton.Click += (_, __) => ExecuteSafely(SaveMedicine, "Medicine saved.");
            deleteButton.Click += (_, __) => ExecuteSafely(DeleteMedicine);
            refreshButton.Click += (_, __) => ExecuteSafely(LoadMedicines);
            buttonBar.Controls.AddRange(new Control[] { newButton, saveButton, deleteButton, refreshButton });

            var editorLayout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
            editorLayout.Controls.Add(buttonBar);
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Medicine Name", _nameTextBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Stock Quantity", _stockInput));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Unit Price", _priceInput));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Description", _descriptionTextBox, 110));

            var editorScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            editorScroll.Controls.Add(editorLayout);
            editorPanel.Controls.Add(editorScroll);
            editorPanel.Controls.Add(ControlFactory.CreateSectionTitle("Medicine Details"));

            splitContainer.Panel1.Controls.Add(listPanel);
            splitContainer.Panel2.Controls.Add(editorPanel);

            var searchPanel = ControlFactory.CreateSurface(new Padding(12));
            searchPanel.Dock = DockStyle.Top;
            searchPanel.Height = 70;

            var searchLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4 };
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var searchLabel = new Label { Text = "Search", Anchor = AnchorStyles.Left, AutoSize = true, ForeColor = UiTheme.MutedText };
            var searchButton = ControlFactory.CreatePrimaryButton("Apply");
            var clearButton = ControlFactory.CreateSecondaryButton("Clear");
            searchButton.Click += (_, __) => ExecuteSafely(LoadMedicines);
            clearButton.Click += (_, __) =>
            {
                _searchTextBox.Clear();
                ExecuteSafely(LoadMedicines);
            };

            searchLayout.Controls.Add(searchLabel, 0, 0);
            searchLayout.Controls.Add(_searchTextBox, 1, 0);
            searchLayout.Controls.Add(searchButton, 2, 0);
            searchLayout.Controls.Add(clearButton, 3, 0);
            searchPanel.Controls.Add(searchLayout);

            BodyPanel.Controls.Add(splitContainer);
            BodyPanel.Controls.Add(searchPanel);

            _grid.SelectionChanged += (_, __) => LoadSelectedMedicine();
        }

        private void LoadMedicines()
        {
            _medicines = Services.PharmacyService.GetMedicines(_searchTextBox.Text);
            _grid.DataSource = null;
            _grid.DataSource = _medicines;
            ControlFactory.HideColumns(_grid, "CreatedAt");
            if (_grid.Columns.Contains("MedicineId"))
            {
                _grid.Columns["MedicineId"].Visible = false;
            }

            if (_grid.Rows.Count > 0)
            {
                _grid.Rows[0].Selected = true;
            }

            SetStatus($"{_medicines.Count} medicine record(s) loaded.");
        }

        private void LoadSelectedMedicine()
        {
            if (_grid.CurrentRow?.DataBoundItem is Medicine medicine)
            {
                _selectedMedicineId = medicine.MedicineId;
                _nameTextBox.Text = medicine.Name;
                _stockInput.Value = medicine.StockQuantity;
                _priceInput.Value = medicine.UnitPrice;
                _descriptionTextBox.Text = medicine.Description;
            }
        }

        private void SaveMedicine()
        {
            var medicine = new Medicine
            {
                MedicineId = _selectedMedicineId,
                Name = _nameTextBox.Text,
                StockQuantity = Convert.ToInt32(_stockInput.Value),
                UnitPrice = _priceInput.Value,
                Description = _descriptionTextBox.Text
            };

            _selectedMedicineId = Services.PharmacyService.SaveMedicine(medicine);
            LoadMedicines();
        }

        private void DeleteMedicine()
        {
            if (_selectedMedicineId == 0)
            {
                throw new InvalidOperationException("Select a medicine before deleting.");
            }

            if (MessageBox.Show(this, "Delete the selected medicine?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            Services.PharmacyService.DeleteMedicine(_selectedMedicineId);
            ClearForm();
            LoadMedicines();
        }

        private void ClearForm()
        {
            _selectedMedicineId = 0;
            _nameTextBox.Clear();
            _stockInput.Value = 0;
            _priceInput.Value = 0;
            _descriptionTextBox.Clear();
        }
    }
}
