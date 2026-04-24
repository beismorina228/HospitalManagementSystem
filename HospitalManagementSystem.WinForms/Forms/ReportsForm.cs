using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using HospitalManagementSystem.WinForms.Services;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Forms
{
    public sealed class ReportsForm : ModuleFormBase
    {
        private readonly Chart _dailyPatientsChart;
        private readonly Chart _appointmentsChart;
        private readonly Chart _revenueChart;
        private readonly Chart _admissionsChart;
        private readonly DataGridView _dailyPatientsGrid;
        private readonly DataGridView _appointmentsGrid;
        private readonly DataGridView _revenueGrid;
        private readonly DataGridView _admissionsGrid;

        public ReportsForm(ServiceRegistry services, Models.SessionUser currentUser, Action<AppModule, int?> navigator)
            : base(services, currentUser, navigator, "Reports", "Administrative snapshots for patient registration, appointments, revenue, and admissions.")
        {
            _dailyPatientsChart = CreateChart();
            _appointmentsChart = CreateChart();
            _revenueChart = CreateChart();
            _admissionsChart = CreateChart();
            _dailyPatientsGrid = ControlFactory.CreateGrid();
            _appointmentsGrid = ControlFactory.CreateGrid();
            _revenueGrid = ControlFactory.CreateGrid();
            _admissionsGrid = ControlFactory.CreateGrid();

            BuildLayout();
            LoadReports();
        }

        private void BuildLayout()
        {
            var refreshButton = ControlFactory.CreatePrimaryButton("Refresh Reports");
            refreshButton.Dock = DockStyle.Top;
            refreshButton.Click += (_, __) => ExecuteSafely(LoadReports, "Reports refreshed.");

            var tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.TabPages.Add(CreateReportTab("Daily Patients", _dailyPatientsChart, _dailyPatientsGrid));
            tabs.TabPages.Add(CreateReportTab("Appointments per Doctor", _appointmentsChart, _appointmentsGrid));
            tabs.TabPages.Add(CreateReportTab("Revenue", _revenueChart, _revenueGrid));
            tabs.TabPages.Add(CreateReportTab("Admissions", _admissionsChart, _admissionsGrid));

            BodyPanel.Controls.Add(tabs);
            BodyPanel.Controls.Add(refreshButton);
        }

        private TabPage CreateReportTab(string title, Chart chart, DataGridView grid)
        {
            var tabPage = new TabPage(title) { BackColor = UiTheme.Background };
            var splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 320
            };

            var chartPanel = ControlFactory.CreateSurface(new Padding(12));
            chartPanel.Dock = DockStyle.Fill;
            chartPanel.Controls.Add(chart);
            chart.Dock = DockStyle.Fill;
            chartPanel.Controls.Add(ControlFactory.CreateSectionTitle(title));

            var gridPanel = ControlFactory.CreateSurface(new Padding(12));
            gridPanel.Dock = DockStyle.Fill;
            gridPanel.Controls.Add(grid);
            grid.Dock = DockStyle.Fill;
            gridPanel.Controls.Add(ControlFactory.CreateSectionTitle($"{title} Table"));

            splitContainer.Panel1.Controls.Add(chartPanel);
            splitContainer.Panel2.Controls.Add(gridPanel);
            tabPage.Controls.Add(splitContainer);
            return tabPage;
        }

        private Chart CreateChart()
        {
            var chart = new Chart
            {
                BackColor = UiTheme.Panel
            };

            var area = new ChartArea("Main")
            {
                BackColor = UiTheme.Panel
            };

            chart.ChartAreas.Add(area);
            chart.Legends.Add(new Legend("Legend"));
            return chart;
        }

        private void LoadReports()
        {
            LoadDailyPatientReport();
            LoadAppointmentsReport();
            LoadRevenueReport();
            LoadAdmissionsReport();
        }

        private void LoadDailyPatientReport()
        {
            var data = Services.ReportService.GetDailyPatientRegistrations(14);
            _dailyPatientsGrid.DataSource = data;
            _dailyPatientsChart.Series.Clear();
            var series = CreateSeries("Patients", SeriesChartType.Column, UiTheme.Info);
            foreach (var item in data)
            {
                series.Points.AddXY(item.Day.ToString("dd MMM"), item.Count);
            }
            _dailyPatientsChart.Series.Add(series);
        }

        private void LoadAppointmentsReport()
        {
            var data = Services.ReportService.GetAppointmentsPerDoctor();
            _appointmentsGrid.DataSource = data;
            _appointmentsChart.Series.Clear();
            var series = CreateSeries("Appointments", SeriesChartType.Bar, UiTheme.Warning);
            foreach (var item in data)
            {
                series.Points.AddXY(item.DoctorName, item.AppointmentCount);
            }
            _appointmentsChart.Series.Add(series);
        }

        private void LoadRevenueReport()
        {
            var data = Services.ReportService.GetRevenueByDay(14);
            _revenueGrid.DataSource = data;
            _revenueChart.Series.Clear();
            var series = CreateSeries("Revenue", SeriesChartType.Line, UiTheme.Success);
            foreach (var item in data)
            {
                series.Points.AddXY(item.Day.ToString("dd MMM"), item.Revenue);
            }
            _revenueChart.Series.Add(series);
        }

        private void LoadAdmissionsReport()
        {
            var data = Services.ReportService.GetAdmissionsOverview();
            _admissionsGrid.DataSource = data;
            _admissionsChart.Series.Clear();
            var series = CreateSeries("Admissions", SeriesChartType.Pie, UiTheme.Secondary);
            foreach (var item in data)
            {
                series.Points.AddXY(item.Status, item.Count);
            }
            _admissionsChart.Series.Add(series);
            _admissionsChart.Legends[0].Enabled = data.Any();
        }

        private static Series CreateSeries(string name, SeriesChartType chartType, Color color)
        {
            return new Series(name)
            {
                ChartType = chartType,
                Color = color,
                IsValueShownAsLabel = true,
                BorderWidth = 2
            };
        }
    }
}
