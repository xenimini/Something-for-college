using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

class Client
{
    static void Main()
    {
        Console.Write("IP сервера: ");
        string ip = Console.ReadLine();
        UdpClient client = new UdpClient();
        IPEndPoint serverEp = new IPEndPoint(IPAddress.Parse(ip), 12345);

        while (true)
        {
            Console.Write("Продукты (через запятую) или exit: ");
            string input = Console.ReadLine();
            if (input == "exit") break;

            byte[] data = Encoding.UTF8.GetBytes(input);
            client.Send(data, data.Length, serverEp);

            IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
            byte[] resp = client.Receive(ref remote);
            string result = Encoding.UTF8.GetString(resp);
            Console.WriteLine("Ответ: " + result);
        }
        client.Close();
    }
}
