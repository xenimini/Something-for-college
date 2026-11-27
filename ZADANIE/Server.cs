using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace NetworkPractice
{
    public class ClientData
    {
        public IPEndPoint EndPoint { get; set; }
        public DateTime ConnectedTime { get; set; }
        public DateTime LastActivity { get; set; }
        public List<DateTime> RequestTimes { get; set; } = new List<DateTime>();
    }

    public class ServerForm : Form
    {
        private UdpClient udpServer;
        private Thread receiveThread;
        private bool isRunning = false;
        private readonly object lockObj = new object();
        private Dictionary<string, ClientData> clients = new Dictionary<string, ClientData>();
        private Dictionary<string, decimal> prices = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
        {
            {"процессор", 25000},
            {"видеокарта", 45000},
            {"оперативная память", 8000},
            {"жесткий диск", 5000},
            {"ssd", 7000},
            {"материнская плата", 12000},
            {"блок питания", 6000},
            {"корпус", 4000},
            {"кулер", 3000},
            {"монитор", 15000}
        };

        private int port = 1234;
        private int maxClients = 20;
        private int maxRequestsPerHour = 10;
        private int inactivityMinutes = 10;
        private string logFilePath;

        private System.Windows.Forms.Timer cleanupTimer;

        private TextBox txtPort;
        private NumericUpDown numMaxClients;
        private NumericUpDown numMaxRequests;
        private Button btnStartStop;
        private ListBox lstLog;
        private Label lblStatus;
        private Label lblClients;

        public ServerForm()
        {
            logFilePath = Path.Combine(Application.StartupPath, "server_log.txt");
            SetupUI();
            LoadLogFromFile();
        }

        private void SetupUI()
        {
            this.Text = "Сервер цен на комплектующие (UDP)";
            this.Size = new System.Drawing.Size(820, 620);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;

            Label lblPort = new Label { Text = "Порт:", Location = new System.Drawing.Point(10, 15), AutoSize = true };
            txtPort = new TextBox { Text = "1234", Location = new System.Drawing.Point(50, 12), Width = 70 };
            this.Controls.Add(lblPort);
            this.Controls.Add(txtPort);

            Label lblMaxCl = new Label { Text = "Макс. клиентов:", Location = new System.Drawing.Point(140, 15), AutoSize = true };
            numMaxClients = new NumericUpDown { Minimum = 1, Maximum = 500, Value = 20, Location = new System.Drawing.Point(240, 12), Width = 50 };
            this.Controls.Add(lblMaxCl);
            this.Controls.Add(numMaxClients);

            Label lblMaxReq = new Label { Text = "Макс. запросов/час:", Location = new System.Drawing.Point(310, 15), AutoSize = true };
            numMaxRequests = new NumericUpDown { Minimum = 1, Maximum = 100, Value = 10, Location = new System.Drawing.Point(430, 12), Width = 50 };
            this.Controls.Add(lblMaxReq);
            this.Controls.Add(numMaxRequests);

            btnStartStop = new Button { Text = "Запустить сервер", Location = new System.Drawing.Point(500, 10), Width = 140, Height = 28 };
            btnStartStop.Click += BtnStartStop_Click;
            this.Controls.Add(btnStartStop);

            lblStatus = new Label { Text = "Статус: Остановлен", Location = new System.Drawing.Point(10, 50), AutoSize = true, Font = new System.Drawing.Font("Segoe UI", 9, System.Drawing.FontStyle.Bold) };
            this.Controls.Add(lblStatus);

            lblClients = new Label { Text = "Активных клиентов: 0", Location = new System.Drawing.Point(250, 50), AutoSize = true };
            this.Controls.Add(lblClients);

            Label lblLog = new Label { Text = "Лог сервера:", Location = new System.Drawing.Point(10, 80), AutoSize = true };
            this.Controls.Add(lblLog);

            lstLog = new ListBox { Location = new System.Drawing.Point(10, 100), Size = new System.Drawing.Size(780, 420), Font = new System.Drawing.Font("Consolas", 9) };
            this.Controls.Add(lstLog);

            Button btnClear = new Button { Text = "Очистить лог", Location = new System.Drawing.Point(10, 530), Width = 120 };
            btnClear.Click += (s, e) => lstLog.Items.Clear();
            this.Controls.Add(btnClear);

            cleanupTimer = new System.Windows.Forms.Timer { Interval = 20000 };
            cleanupTimer.Tick += (s, e) =>
            {
                lock (lockObj)
                {
                    CleanupInactiveClients();
                    UpdateClientsCount();
                }
            };
            cleanupTimer.Start();
        }

        private void BtnStartStop_Click(object sender, EventArgs e)
        {
            if (!isRunning) StartServer();
            else StopServer();
        }

        private void StartServer()
        {
            try
            {
                port = int.Parse(txtPort.Text);
                maxClients = (int)numMaxClients.Value;
                maxRequestsPerHour = (int)numMaxRequests.Value;

                udpServer = new UdpClient(port);
                isRunning = true;
                receiveThread = new Thread(ReceiveLoop) { IsBackground = true };
                receiveThread.Start();

                btnStartStop.Text = "Остановить сервер";
                lblStatus.Text = $"Статус: Запущен (порт {port})";
                Log($"=== Сервер запущен на порту {port} ===");
                Log($"Лимиты: клиентов={maxClients}, запросов/час={maxRequestsPerHour}, неактивность={inactivityMinutes} мин");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка запуска сервера:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void StopServer()
        {
            isRunning = false;
            try
            {
                udpServer?.Close();
                receiveThread?.Join(500);
            }
            catch { }

            btnStartStop.Text = "Запустить сервер";
            lblStatus.Text = "Статус: Остановлен";
            Log("=== Сервер остановлен ===");
        }

        private void ReceiveLoop()
        {
            IPEndPoint remoteEP = new IPEndPoint(IPAddress.Any, 0);
            while (isRunning)
            {
                try
                {
                    byte[] data = udpServer.Receive(ref remoteEP);
                    string message = Encoding.UTF8.GetString(data).Trim();
                    if (!string.IsNullOrEmpty(message))
                        ProcessRequest(remoteEP, message);
                }
                catch (SocketException)
                {
                    if (!isRunning) break;
                }
                catch (Exception ex)
                {
                    if (isRunning)
                        Log("Ошибка приема: " + ex.Message);
                }
            }
        }

        private void ProcessRequest(IPEndPoint clientEP, string message)
        {
            string clientKey = $"{clientEP.Address}:{clientEP.Port}";
            string response;

            lock (lockObj)
            {
                CleanupInactiveClients();

                ClientData client;
                if (!clients.TryGetValue(clientKey, out client))
                {
                    if (clients.Count >= maxClients)
                    {
                        response = "ОШИБКА: Достигнут лимит одновременных клиентов. Попробуйте позже.";
                        SendResponse(clientEP, response);
                        Log($"ОТКАЗ новому клиенту {clientKey} — лимит клиентов ({maxClients})");
                        return;
                    }

                    client = new ClientData
                    {
                        EndPoint = clientEP,
                        ConnectedTime = DateTime.Now,
                        LastActivity = DateTime.Now
                    };
                    clients[clientKey] = client;
                    Log($"НОВЫЙ КЛИЕНТ: {clientKey} (всего: {clients.Count})");
                }

                client.LastActivity = DateTime.Now;

                client.RequestTimes.RemoveAll(t => (DateTime.Now - t).TotalHours >= 1);
                if (client.RequestTimes.Count >= maxRequestsPerHour)
                {
                    response = $"ОШИБКА: Превышен лимит запросов ({maxRequestsPerHour} в час).";
                    SendResponse(clientEP, response);
                    Log($"ЛИМИТ ЗАПРОСОВ: {clientKey}");
                    return;
                }

                client.RequestTimes.Add(DateTime.Now);

                string lower = message.ToLowerInvariant();
                if (lower == "список" || lower == "list" || lower == "help" || lower == "?")
                {
                    response = "Доступные комплектующие:\n" + string.Join(", ", prices.Keys);
                }
                else if (prices.ContainsKey(lower))
                {
                    response = $"Цена на «{lower}»: {prices[lower]:N0} ₽";
                }
                else if (lower.StartsWith("цена ") || lower.StartsWith("price "))
                {
                    string part = message.Substring(message.IndexOf(' ') + 1).Trim().ToLowerInvariant();
                    if (prices.ContainsKey(part))
                        response = $"Цена на «{part}»: {prices[part]:N0} ₽";
                    else
                        response = $"Комплектующая «{part}» не найдена. Напишите «список».";
                }
                else
                {
                    response = "Неизвестная команда. Отправьте название детали (процессор, видеокарта...) или «список».";
                }

                SendResponse(clientEP, response);
                Log($"ЗАПРОС [{clientKey}]: «{message}» → {response.Replace("\n", " ")}");
                UpdateClientsCount();
            }
        }

        private void SendResponse(IPEndPoint ep, string message)
        {
            try
            {
                byte[] data = Encoding.UTF8.GetBytes(message);
                udpServer.Send(data, data.Length, ep);
            }
            catch (Exception ex)
            {
                Log("Ошибка отправки ответа: " + ex.Message);
            }
        }

        private void CleanupInactiveClients()
        {
            var inactive = clients.Where(c => (DateTime.Now - c.Value.LastActivity).TotalMinutes >= inactivityMinutes).Select(c => c.Key).ToList();
            foreach (var key in inactive)
            {
                Log($"ОТКЛЮЧЕН по неактивности ({inactivityMinutes} мин): {key}");
                clients.Remove(key);
            }
        }

        private void UpdateClientsCount()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(UpdateClientsCount));
                return;
            }
            lblClients.Text = $"Активных клиентов: {clients.Count}";
        }

        private void Log(string message)
        {
            string entry = $"[{DateTime.Now:HH:mm:ss}] {message}";
            try
            {
                File.AppendAllText(logFilePath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
            }
            catch { }

            if (InvokeRequired)
            {
                Invoke(new Action(() => Log(message)));
                return;
            }
            lstLog.Items.Add(entry);
            if (lstLog.Items.Count > 0)
                lstLog.TopIndex = lstLog.Items.Count - 1;
        }

        private void LoadLogFromFile()
        {
            try
            {
                if (File.Exists(logFilePath))
                {
                    var lines = File.ReadAllLines(logFilePath).TakeLast(200);
                    foreach (var line in lines)
                        lstLog.Items.Add(line);
                }
            }
            catch { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            StopServer();
            cleanupTimer?.Stop();
            base.OnFormClosing(e);
        }
    }
}
