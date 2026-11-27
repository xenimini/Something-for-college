using System;
using System.Windows.Forms;

namespace NetworkPractice
{
    public partial class MainForm : Form
    {
        public MainForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Сетевое программирование — Задание";
            this.Size = new System.Drawing.Size(400, 220);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            Label title = new Label
            {
                Text = "Выберите режим работы:",
                Font = new System.Drawing.Font("Segoe UI", 12, System.Drawing.FontStyle.Bold),
                Location = new System.Drawing.Point(20, 30),
                AutoSize = true
            };

            Button btnServer = new Button
            {
                Text = "Запустить СЕРВЕР",
                Size = new System.Drawing.Size(160, 50),
                Location = new System.Drawing.Point(30, 80),
                Font = new System.Drawing.Font("Segoe UI", 10)
            };
            btnServer.Click += (s, e) =>
            {
                var server = new ServerForm();
                server.Show();
            };

            Button btnClient = new Button
            {
                Text = "Запустить КЛИЕНТ",
                Size = new System.Drawing.Size(160, 50),
                Location = new System.Drawing.Point(200, 80),
                Font = new System.Drawing.Font("Segoe UI", 10)
            };
            btnClient.Click += (s, e) =>
            {
                var client = new ClientForm();
                client.Show();
            };

            this.Controls.Add(title);
            this.Controls.Add(btnServer);
            this.Controls.Add(btnClient);
        }
    }

    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
