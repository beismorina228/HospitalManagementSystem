using System;
using System.Drawing;
using System.Windows.Forms;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Services;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Forms
{
    public sealed class LoginForm : Form
    {
        private readonly AuthService _authService;
        private readonly Label _feedbackLabel;
        private readonly TextBox _usernameTextBox;
        private readonly TextBox _passwordTextBox;

        public LoginForm(AuthService authService)
        {
            _authService = authService;
            AuthenticatedUser = null;

            Text = "Hospital Management System - Login";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(680, 420);
            BackColor = UiTheme.Background;

            var outerPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(60)
            };

            var card = ControlFactory.CreateSurface(new Padding(32));
            card.Dock = DockStyle.Fill;

            var titleLabel = new Label
            {
                Text = "Hospital Management System",
                Dock = DockStyle.Top,
                Height = 38,
                Font = new Font("Segoe UI Semibold", 20F, FontStyle.Bold),
                ForeColor = UiTheme.Text
            };

            var subtitleLabel = new Label
            {
                Text = "Secure access for administrators, doctors, and front desk staff.",
                Dock = DockStyle.Top,
                Height = 26,
                Font = new Font("Segoe UI", 10F),
                ForeColor = UiTheme.MutedText
            };

            _feedbackLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 22,
                ForeColor = UiTheme.Danger,
                Font = new Font("Segoe UI", 9F),
                Visible = false
            };

            _usernameTextBox = ControlFactory.CreateTextBox();
            _usernameTextBox.Text = "admin";

            _passwordTextBox = ControlFactory.CreateTextBox();
            _passwordTextBox.Text = "admin123";
            _passwordTextBox.UseSystemPasswordChar = true;

            var loginButton = ControlFactory.CreatePrimaryButton("Sign In");
            loginButton.Width = 140;
            loginButton.Click += (_, __) => AuthenticateUser();

            var credentialsLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 78,
                Font = new Font("Consolas", 10F),
                ForeColor = UiTheme.Secondary,
                Text = "Demo credentials\r\nadmin / admin123\r\ndoctor / doctor123\r\nreception / reception123"
            };

            var formLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 1,
                Padding = new Padding(0, 18, 0, 0)
            };

            formLayout.Controls.Add(ControlFactory.CreateLabeledControl("Username", _usernameTextBox));
            formLayout.Controls.Add(ControlFactory.CreateLabeledControl("Password", _passwordTextBox));

            var buttonHost = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 48,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };

            buttonHost.Controls.Add(loginButton);

            card.Controls.Add(credentialsLabel);
            card.Controls.Add(buttonHost);
            card.Controls.Add(formLayout);
            card.Controls.Add(_feedbackLabel);
            card.Controls.Add(subtitleLabel);
            card.Controls.Add(titleLabel);

            outerPanel.Controls.Add(card);
            Controls.Add(outerPanel);

            AcceptButton = loginButton;
        }

        public SessionUser AuthenticatedUser { get; private set; }

        private void AuthenticateUser()
        {
            try
            {
                var user = _authService.Authenticate(_usernameTextBox.Text, _passwordTextBox.Text);
                if (user == null)
                {
                    _feedbackLabel.Text = "Invalid username or password.";
                    _feedbackLabel.Visible = true;
                    return;
                }

                AuthenticatedUser = user;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception exception)
            {
                _feedbackLabel.Text = exception.Message;
                _feedbackLabel.Visible = true;
            }
        }
    }
}
