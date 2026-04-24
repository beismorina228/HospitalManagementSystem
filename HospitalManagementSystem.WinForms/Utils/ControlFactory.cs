using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using HospitalManagementSystem.WinForms.Models;

namespace HospitalManagementSystem.WinForms.Utils
{
    public static class ControlFactory
    {
        public static Panel CreateSurface(Padding? padding = null)
        {
            return new Panel
            {
                BackColor = UiTheme.Panel,
                Padding = padding ?? new Padding(16),
                Margin = new Padding(0)
            };
        }

        public static TextBox CreateTextBox(bool multiline = false)
        {
            var textBox = new TextBox
            {
                BorderStyle = BorderStyle.FixedSingle,
                Multiline = multiline,
                Height = multiline ? 70 : 32,
                ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None
            };

            UiTheme.ApplyInput(textBox);
            return textBox;
        }

        public static ComboBox CreateComboBox()
        {
            var comboBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Height = 32,
                FlatStyle = FlatStyle.Flat
            };

            UiTheme.ApplyInput(comboBox);
            return comboBox;
        }

        public static DateTimePicker CreateDatePicker(bool includeTime = false)
        {
            var picker = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = includeTime ? "dd MMM yyyy HH:mm" : "dd MMM yyyy",
                Width = 220
            };

            UiTheme.ApplyInput(picker);
            return picker;
        }

        public static NumericUpDown CreateNumericInput(int decimals = 0, decimal increment = 1, decimal maximum = 100000)
        {
            var input = new NumericUpDown
            {
                DecimalPlaces = decimals,
                Increment = increment,
                Maximum = maximum,
                BorderStyle = BorderStyle.FixedSingle,
                Height = 32
            };

            UiTheme.ApplyInput(input);
            return input;
        }

        public static DataGridView CreateGrid()
        {
            var grid = new DataGridView();
            UiTheme.ApplyGrid(grid);
            return grid;
        }

        public static Button CreatePrimaryButton(string text)
        {
            var button = new Button { Text = text, Width = 120 };
            UiTheme.ApplyPrimaryButton(button);
            return button;
        }

        public static Button CreateSecondaryButton(string text)
        {
            var button = new Button { Text = text, Width = 120 };
            UiTheme.ApplySecondaryButton(button);
            return button;
        }

        public static Button CreateDangerButton(string text)
        {
            var button = new Button { Text = text, Width = 120 };
            UiTheme.ApplyDangerButton(button);
            return button;
        }

        public static FlowLayoutPanel CreateButtonBar()
        {
            return new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 12)
            };
        }

        public static Panel CreateLabeledControl(string labelText, Control inputControl, int height = 70)
        {
            var panel = new Panel
            {
                Dock = DockStyle.Top,
                Height = height,
                Padding = new Padding(0),
                Margin = new Padding(0, 0, 0, 12)
            };

            var label = new Label
            {
                Text = labelText,
                Dock = DockStyle.Top,
                Height = 22,
                ForeColor = UiTheme.MutedText,
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold)
            };

            inputControl.Dock = DockStyle.Bottom;
            panel.Controls.Add(inputControl);
            panel.Controls.Add(label);
            return panel;
        }

        public static Panel CreateSectionTitle(string title, string subtitle = null)
        {
            var panel = new Panel { Dock = DockStyle.Top, Height = 56 };
            var titleLabel = new Label
            {
                Text = title,
                Dock = DockStyle.Top,
                Height = 28,
                Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold),
                ForeColor = UiTheme.Text
            };

            panel.Controls.Add(titleLabel);

            if (!string.IsNullOrWhiteSpace(subtitle))
            {
                var subtitleLabel = new Label
                {
                    Text = subtitle,
                    Dock = DockStyle.Top,
                    Height = 20,
                    Font = new Font("Segoe UI", 9F),
                    ForeColor = UiTheme.MutedText
                };

                panel.Controls.Add(subtitleLabel);
                subtitleLabel.BringToFront();
            }

            return panel;
        }

        public static void BindLookup(ComboBox comboBox, IEnumerable<LookupItem> items, bool includeEmpty = true, string emptyText = "Select...")
        {
            var source = new List<LookupItem>();
            if (includeEmpty)
            {
                source.Add(new LookupItem { Id = 0, Name = emptyText });
            }

            source.AddRange(items ?? Enumerable.Empty<LookupItem>());
            comboBox.DataSource = source;
            comboBox.DisplayMember = nameof(LookupItem.Name);
            comboBox.ValueMember = nameof(LookupItem.Id);
        }

        public static void SetItems(ComboBox comboBox, params string[] values)
        {
            comboBox.DataSource = values?.ToList() ?? new List<string>();
        }

        public static int GetSelectedId(ComboBox comboBox)
        {
            return comboBox.SelectedValue is int value ? value : 0;
        }

        public static void HideColumns(DataGridView grid, params string[] columnNames)
        {
            foreach (var columnName in columnNames)
            {
                if (grid.Columns.Contains(columnName))
                {
                    grid.Columns[columnName].Visible = false;
                }
            }
        }
    }
}
