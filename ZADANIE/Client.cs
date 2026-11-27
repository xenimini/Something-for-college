using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace NetworkPractice
{
    public class ClientForm : Form
    {
        private UdpClient udpClient;
        private IPEndPoint serverEP;
        private bool isConnected = false;
        private Thread receiveThread;
        private bool isListening = false;

        // UI
        private TextBox txtIP;
        private TextBox txtPort;
        private Button btnConnect;
        private TextBox txtRequest;
        private Button btnSend;
        private RichTextBox txtLog;
        private Button btnDisconnect;
        private Label lblStatus;

        public ClientForm()
        {
            SetupUI();
        }

        private void SetupUI()
        {
            this.Text = "Клиент — Цены на комплектующие (UDP)";
            this.Size = new System.Drawing.Size(700, 550);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;

            Label lblIP = new Label { Text = "IP сервера:", Location = new System.Drawing.Point(10, 15), AutoSize = true };
            txtIP = new TextBox { Text = "127.0.0.1", Location = new System.Drawing.Point(80, 12), Width = 120 };
            this.Controls.Add(lblIP);
            this.Controls.Add(txtIP);

            Label lblPort = new Label { Text = "Порт:", Location = new System.Drawing.Point(220, 15), AutoSize = true };
            txtPort = new TextBox { Text = "1234", Location = new System.Drawing.Point(260, 12), Width = 70 };
            this.Controls.Add(lblPort);
            this.Controls.Add(txtPort);

            btnConnect = new Button { Text = "Подключиться", Location = new System.Drawing.Point(350, 10), Width = 120 };
            btnConnect.Click += BtnConnect_Click;
            this.Controls.Add(btnConnect);

            btnDisconnect = new Button { Text = "Отключиться", Location = new System.Drawing.Point(480, 10), Width = 120, Enabled = false };
            btnDisconnect.Click += BtnDisconnect_Click;
            this.Controls.Add(btnDisconnect);

            lblStatus = new Label { Text = "Статус: Не подключен", Location = new System.Drawing.Point(10, 50), AutoSize = true, Font = new System.Drawing.Font("Segoe UI", 9, System.Drawing.FontStyle.Bold) };
            this.Controls.Add(lblStatus);

            Label lblReq = new Label { Text = "Запрос (название детали или «список»):", Location = new System.Drawing.Point(10, 80), AutoSize = true };
            this.Controls.Add(lblReq);

            txtRequest = new TextBox { Location = new System.Drawing.Point(10, 100), Width = 500 };
            txtRequest.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) BtnSend_Click(null, null); };
            this.Controls.Add(txtRequest);

            btnSend = new Button { Text = "Отправить", Location = new System.Drawing.Point(520, 98), Width = 150, Height = 28, Enabled = false };
            btnSend.Click += BtnSend_Click;
            this.Controls.Add(btnSend);

            Label lblLog = new Label { Text = "Ответы сервера:", Location = new System.Drawing.Point(10, 140), AutoSize = true };
            this.Controls.Add(lblLog);

            txtLog = new RichTextBox
            {
                Location = new System.Drawing.Point(10, 160),
                Size = new System.Drawing.Size(660, 320),
                ReadOnly = true,
                Font = new System.Drawing.Font("Consolas", 10),
                BackColor = System.Drawing.Color.White
            };
            this.Controls.Add(txtLog);

            Button btnClear = new Button { Text = "Очистить", Location = new System.Drawing.Point(10, 490), Width = 100 };
            btnClear.Click += (s, e) => txtLog.Clear();
            this.Controls.Add(btnClear);

            Label lblHint = new Label
            {
                Text = "Подсказка: отправьте «список» чтобы увидеть доступные комплектующие",
                Location = new System.Drawing.Point(130, 493),
                AutoSize = true,
                ForeColor = System.Drawing.Color.Gray
            };
            this.Controls.Add(lblHint);
        }

        private void BtnConnect_Click(object sender, EventArgs e)
        {
            try
            {
                string ip = txtIP.Text.Trim();
                int port = int.Parse(txtPort.Text);

                serverEP = new IPEndPoint(IPAddress.Parse(ip), port);
                udpClient = new UdpClient();
                // Для UDP "подключение" — это просто установка конечной точки
                udpClient.Connect(serverEP);

                isConnected = true;
                isListening = true;
                receiveThread = new Thread(ReceiveLoop) { IsBackground = true };
                receiveThread.Start();

                btnConnect.Enabled = false;
                btnDisconnect.Enabled = true;
                btnSend.Enabled = true;
                txtIP.Enabled = false;
                txtPort.Enabled = false;
                lblStatus.Text = $"Статус: Подключен к {ip}:{port}";
                AppendLog("Подключение установлено (UDP). Можно отправлять запросы.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка подключения:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDisconnect_Click(object sender, EventArgs e)
        {
            Disconnect();
        }

        private void Disconnect()
        {
            isListening = false;
            isConnected = false;
            try
            {
                udpClient?.Close();
                receiveThread?.Join(300);
            }
            catch { }

            btnConnect.Enabled = true;
            btnDisconnect.Enabled = false;
            btnSend.Enabled = false;
            txtIP.Enabled = true;
            txtPort.Enabled = true;
            lblStatus.Text = "Статус: Не подключен";
            AppendLog("Отключено от сервера.");
        }

        private void BtnSend_Click(object sender, EventArgs e)
        {
            if (!isConnected || string.IsNullOrWhiteSpace(txtRequest.Text)) return;

            try
            {
                string request = txtRequest.Text.Trim();
                byte[] data = Encoding.UTF8.GetBytes(request);
                udpClient.Send(data, data.Length);
                AppendLog($"> {request}");
                txtRequest.Clear();
            }
            catch (Exception ex)
            {
                AppendLog("Ошибка отправки: " + ex.Message);
            }
        }

        private void ReceiveLoop()
        {
            while (isListening)
            {
                try
                {
                    IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                    byte[] data = udpClient.Receive(ref remote);
                    string response = Encoding.UTF8.GetString(data);
                    AppendLog($"< {response}");
                }
                catch (SocketException)
                {
                    if (!isListening) break;
                }
                catch (Exception ex)
                {
                    if (isListening)
                        AppendLog("Ошибка приема: " + ex.Message);
                }
            }
        }

        private void AppendLog(string message)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => AppendLog(message)));
                return;
            }
            txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}\n");
            txtLog.ScrollToCaret();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            Disconnect();
            base.OnFormClosing(e);
        }
    }
}
