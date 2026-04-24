using System;
using System.Collections.Generic;
using System.Windows.Forms;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Services;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Forms
{
    public sealed class RoomManagementForm : ModuleFormBase
    {
        private readonly DataGridView _roomGrid;
        private readonly TextBox _roomNumberTextBox;
        private readonly ComboBox _roomTypeComboBox;
        private readonly NumericUpDown _roomRateInput;
        private readonly ComboBox _roomStatusComboBox;
        private readonly DataGridView _bedGrid;
        private readonly ComboBox _bedRoomComboBox;
        private readonly TextBox _bedNumberTextBox;
        private readonly ComboBox _bedStatusComboBox;
        private List<Room> _rooms;
        private List<Bed> _beds;
        private int _selectedRoomId;
        private int _selectedBedId;

        public RoomManagementForm(ServiceRegistry services, SessionUser currentUser, Action<AppModule, int?> navigator)
            : base(services, currentUser, navigator, "Room & Bed Management", "Manage room inventory and occupancy-ready beds for admissions.")
        {
            _rooms = new List<Room>();
            _beds = new List<Bed>();

            _roomGrid = ControlFactory.CreateGrid();
            _roomNumberTextBox = ControlFactory.CreateTextBox();
            _roomTypeComboBox = ControlFactory.CreateComboBox();
            _roomRateInput = ControlFactory.CreateNumericInput(decimals: 2, increment: 10, maximum: 10000);
            _roomStatusComboBox = ControlFactory.CreateComboBox();
            _bedGrid = ControlFactory.CreateGrid();
            _bedRoomComboBox = ControlFactory.CreateComboBox();
            _bedNumberTextBox = ControlFactory.CreateTextBox();
            _bedStatusComboBox = ControlFactory.CreateComboBox();

            BuildLayout();
            LoadReferenceData();
            LoadRoomsAndBeds();
        }

        private void BuildLayout()
        {
            var tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.TabPages.Add(CreateRoomsTab());
            tabs.TabPages.Add(CreateBedsTab());
            BodyPanel.Controls.Add(tabs);

            _roomGrid.SelectionChanged += (_, __) => LoadSelectedRoom();
            _bedGrid.SelectionChanged += (_, __) => LoadSelectedBed();
            _bedGrid.DataBindingComplete += (_, __) => ApplyBedColors();
        }

        private TabPage CreateRoomsTab()
        {
            var tabPage = new TabPage("Rooms") { BackColor = UiTheme.Background };
            var splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                SplitterDistance = 760,
                FixedPanel = FixedPanel.Panel2
            };

            var listPanel = ControlFactory.CreateSurface(new Padding(12));
            listPanel.Dock = DockStyle.Fill;
            _roomGrid.Dock = DockStyle.Fill;
            listPanel.Controls.Add(_roomGrid);
            listPanel.Controls.Add(ControlFactory.CreateSectionTitle("Rooms", "Daily rates feed admission billing calculations."));

            var editorPanel = ControlFactory.CreateSurface(new Padding(14));
            editorPanel.Dock = DockStyle.Fill;

            var buttonBar = ControlFactory.CreateButtonBar();
            var newButton = ControlFactory.CreateSecondaryButton("New");
            var saveButton = ControlFactory.CreatePrimaryButton("Save");
            var deleteButton = ControlFactory.CreateDangerButton("Delete");
            newButton.Click += (_, __) => ClearRoomForm();
            saveButton.Click += (_, __) => ExecuteSafely(SaveRoom, "Room saved.");
            deleteButton.Click += (_, __) => ExecuteSafely(DeleteRoom);
            buttonBar.Controls.AddRange(new Control[] { newButton, saveButton, deleteButton });

            var editorLayout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
            editorLayout.Controls.Add(buttonBar);
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Room Number", _roomNumberTextBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Room Type", _roomTypeComboBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Daily Rate", _roomRateInput));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Room Status", _roomStatusComboBox));

            var scrollPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            scrollPanel.Controls.Add(editorLayout);
            editorPanel.Controls.Add(scrollPanel);
            editorPanel.Controls.Add(ControlFactory.CreateSectionTitle("Room Details"));

            splitContainer.Panel1.Controls.Add(listPanel);
            splitContainer.Panel2.Controls.Add(editorPanel);
            tabPage.Controls.Add(splitContainer);
            return tabPage;
        }

        private TabPage CreateBedsTab()
        {
            var tabPage = new TabPage("Beds") { BackColor = UiTheme.Background };
            var splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                SplitterDistance = 760,
                FixedPanel = FixedPanel.Panel2
            };

            var listPanel = ControlFactory.CreateSurface(new Padding(12));
            listPanel.Dock = DockStyle.Fill;
            _bedGrid.Dock = DockStyle.Fill;
            listPanel.Controls.Add(_bedGrid);
            listPanel.Controls.Add(ControlFactory.CreateSectionTitle("Beds", "Bed colors show free, occupied, and reserved capacity."));

            var editorPanel = ControlFactory.CreateSurface(new Padding(14));
            editorPanel.Dock = DockStyle.Fill;

            var buttonBar = ControlFactory.CreateButtonBar();
            var newButton = ControlFactory.CreateSecondaryButton("New");
            var saveButton = ControlFactory.CreatePrimaryButton("Save");
            var deleteButton = ControlFactory.CreateDangerButton("Delete");
            newButton.Click += (_, __) => ClearBedForm();
            saveButton.Click += (_, __) => ExecuteSafely(SaveBed, "Bed saved.");
            deleteButton.Click += (_, __) => ExecuteSafely(DeleteBed);
            buttonBar.Controls.AddRange(new Control[] { newButton, saveButton, deleteButton });

            var editorLayout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
            editorLayout.Controls.Add(buttonBar);
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Room", _bedRoomComboBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Bed Number", _bedNumberTextBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Bed Status", _bedStatusComboBox));

            var scrollPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            scrollPanel.Controls.Add(editorLayout);
            editorPanel.Controls.Add(scrollPanel);
            editorPanel.Controls.Add(ControlFactory.CreateSectionTitle("Bed Details"));

            splitContainer.Panel1.Controls.Add(listPanel);
            splitContainer.Panel2.Controls.Add(editorPanel);
            tabPage.Controls.Add(splitContainer);
            return tabPage;
        }

        private void LoadReferenceData()
        {
            ControlFactory.SetItems(_roomTypeComboBox, RoomTypes.ICU, RoomTypes.Private, RoomTypes.Normal);
            ControlFactory.SetItems(_roomStatusComboBox, "Operational", "Maintenance", "Closed");
            ControlFactory.SetItems(_bedStatusComboBox, BedStatuses.Free, BedStatuses.Occupied, BedStatuses.Reserved);
            LoadRoomLookup();
        }

        private void LoadRoomLookup()
        {
            ControlFactory.BindLookup(_bedRoomComboBox, Services.LookupService.GetRooms(), includeEmpty: true);
        }

        private void LoadRoomsAndBeds()
        {
            _rooms = Services.RoomService.GetRooms();
            _beds = Services.RoomService.GetBeds();

            _roomGrid.DataSource = null;
            _roomGrid.DataSource = _rooms;
            ControlFactory.HideColumns(_roomGrid, "CreatedAt");
            if (_roomGrid.Columns.Contains("RoomId"))
            {
                _roomGrid.Columns["RoomId"].Visible = false;
            }

            _bedGrid.DataSource = null;
            _bedGrid.DataSource = _beds;
            ControlFactory.HideColumns(_bedGrid, "CreatedAt", "RoomId");
            if (_bedGrid.Columns.Contains("BedId"))
            {
                _bedGrid.Columns["BedId"].Visible = false;
            }

            ApplyBedColors();
            LoadRoomLookup();
            SetStatus($"{_rooms.Count} room(s) and {_beds.Count} bed(s) loaded.");
        }

        private void ApplyBedColors()
        {
            foreach (DataGridViewRow row in _bedGrid.Rows)
            {
                if (!(row.DataBoundItem is Bed bed) || !_bedGrid.Columns.Contains("Status"))
                {
                    continue;
                }

                UiTheme.ApplyStatusCellStyle(row.Cells["Status"], UiTheme.GetBedStatusColor(bed.Status));
            }
        }

        private void LoadSelectedRoom()
        {
            if (_roomGrid.CurrentRow?.DataBoundItem is Room room)
            {
                _selectedRoomId = room.RoomId;
                _roomNumberTextBox.Text = room.RoomNumber;
                _roomTypeComboBox.SelectedItem = room.RoomType;
                _roomRateInput.Value = room.DailyRate;
                _roomStatusComboBox.SelectedItem = room.Status;
            }
        }

        private void LoadSelectedBed()
        {
            if (_bedGrid.CurrentRow?.DataBoundItem is Bed bed)
            {
                _selectedBedId = bed.BedId;
                _bedRoomComboBox.SelectedValue = bed.RoomId;
                _bedNumberTextBox.Text = bed.BedNumber;
                _bedStatusComboBox.SelectedItem = bed.Status;
            }
        }

        private void SaveRoom()
        {
            var room = new Room
            {
                RoomId = _selectedRoomId,
                RoomNumber = _roomNumberTextBox.Text,
                RoomType = Convert.ToString(_roomTypeComboBox.SelectedItem),
                DailyRate = _roomRateInput.Value,
                Status = Convert.ToString(_roomStatusComboBox.SelectedItem)
            };

            _selectedRoomId = Services.RoomService.SaveRoom(room);
            LoadRoomsAndBeds();
        }

        private void DeleteRoom()
        {
            if (_selectedRoomId == 0)
            {
                throw new InvalidOperationException("Select a room before deleting.");
            }

            if (MessageBox.Show(this, "Delete the selected room?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            Services.RoomService.DeleteRoom(_selectedRoomId);
            ClearRoomForm();
            LoadRoomsAndBeds();
        }

        private void SaveBed()
        {
            var bed = new Bed
            {
                BedId = _selectedBedId,
                RoomId = ControlFactory.GetSelectedId(_bedRoomComboBox),
                BedNumber = _bedNumberTextBox.Text,
                Status = Convert.ToString(_bedStatusComboBox.SelectedItem)
            };

            _selectedBedId = Services.RoomService.SaveBed(bed);
            LoadRoomsAndBeds();
        }

        private void DeleteBed()
        {
            if (_selectedBedId == 0)
            {
                throw new InvalidOperationException("Select a bed before deleting.");
            }

            if (MessageBox.Show(this, "Delete the selected bed?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            Services.RoomService.DeleteBed(_selectedBedId);
            ClearBedForm();
            LoadRoomsAndBeds();
        }

        private void ClearRoomForm()
        {
            _selectedRoomId = 0;
            _roomNumberTextBox.Clear();
            _roomTypeComboBox.SelectedIndex = 0;
            _roomRateInput.Value = 0;
            _roomStatusComboBox.SelectedIndex = 0;
        }

        private void ClearBedForm()
        {
            _selectedBedId = 0;
            _bedRoomComboBox.SelectedIndex = 0;
            _bedNumberTextBox.Clear();
            _bedStatusComboBox.SelectedIndex = 0;
        }
    }
}
