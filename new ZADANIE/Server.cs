using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

class Server
{
    static Dictionary<string, string> recipes = new Dictionary<string, string>
    {
        {"помидор,огурец,масло", "Салат овощной: нарезать помидоры и огурцы, заправить маслом."},
        {"курица,рис,морковь", "Плов: обжарить курицу, добавить рис и морковь, тушить."},
        {"яйцо,молоко,мука", "Блины: смешать яйцо, молоко, муку, жарить на сковороде."},
        {"салат,курица,сыр,сухари", "Цезарь: салат, курица, сыр, сухари, соус."}
    };

    static Dictionary<IPEndPoint, ClientInfo> clients = new Dictionary<IPEndPoint, ClientInfo>();
    static int maxClients = 5;
    static object lockObj = new object();
    static string logFile = "server.log";

    class ClientInfo
    {
        public DateTime LastActivity { get; set; }
        public List<DateTime> Requests { get; set; } = new List<DateTime>();
    }

    static void Main()
    {
        UdpClient server = new UdpClient(12345);
        Console.WriteLine("Сервер запущен на порту 12345");
        Log("Сервер запущен");

        Thread cleanup = new Thread(CleanupClients);
        cleanup.IsBackground = true;
        cleanup.Start();

        while (true)
        {
            IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
            byte[] data = server.Receive(ref remote);
            string request = Encoding.UTF8.GetString(data).Trim().ToLower();

            lock (lockObj)
            {
                if (!clients.ContainsKey(remote))
                {
                    if (clients.Count >= maxClients)
                    {
                        Send(server, remote, "Сервер переполнен");
                        continue;
                    }
                    clients[remote] = new ClientInfo { LastActivity = DateTime.Now };
                    Log($"Новый клиент: {remote}");
                }

                var info = clients[remote];
                info.LastActivity = DateTime.Now;

                info.Requests.RemoveAll(t => (DateTime.Now - t).TotalHours > 1);
                if (info.Requests.Count >= 10)
                {
                    Send(server, remote, "Лимит запросов: 10 в час");
                    Log($"Лимит для {remote}");
                    continue;
                }
                info.Requests.Add(DateTime.Now);

                string response = "Рецепты не найдены";
                foreach (var r in recipes)
                {
                    bool match = true;
                    foreach (var p in request.Split(','))
                    {
                        if (!r.Key.Contains(p.Trim())) { match = false; break; }
                    }
                    if (match)
                    {
                        response = r.Value + "|image:" + r.Key.Replace(",", "_") + ".jpg";
                        break;
                    }
                }
                Send(server, remote, response);
                Log($"Запрос от {remote}: {request} -> {response}");
            }
        }
    }

    static void CleanupClients()
    {
        while (true)
        {
            Thread.Sleep(60000);
            lock (lockObj)
            {
                var toRemove = new List<IPEndPoint>();
                foreach (var c in clients)
                {
                    if ((DateTime.Now - c.Value.LastActivity).TotalMinutes > 10)
                        toRemove.Add(c.Key);
                }
                foreach (var r in toRemove)
                {
                    clients.Remove(r);
                    Log($"Клиент отключен по неактивности: {r}");
                }
            }
        }
    }

    static void Send(UdpClient server, IPEndPoint ep, string msg)
    {
        byte[] data = Encoding.UTF8.GetBytes(msg);
        server.Send(data, data.Length, ep);
    }

    static void Log(string msg)
    {
        string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {msg}";
        File.AppendAllText(logFile, line + Environment.NewLine);
        Console.WriteLine(line);
    }
}
