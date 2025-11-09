using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace VHFControl
{
    public class UDPTrans
    {
        private UdpClient udpClient;
        private List<IPEndPoint> destinations;
        private int retryCount;
        private int timeout;

        public UDPTrans(int timeoutMilliseconds = 1000, int retryCount = 3)
        {
            udpClient = new UdpClient();
            destinations = new List<IPEndPoint>();
            timeout = timeoutMilliseconds;
            this.retryCount = retryCount;
        }

        public void AddDestination(string ip, int port)
        {
            var endpoint = new IPEndPoint(IPAddress.Parse(ip), port);
            destinations.Add(endpoint);
        }

        public void RemoveDestination(string ip, int port)
        {
            destinations.RemoveAll(d => d.Address.ToString() == ip && d.Port == port);
        }

        public void SetRetryCount(int count)
        {
            retryCount = count;
        }

        public int GetRetryCount()
        {
            return retryCount;
        }

        public void SetTimeout(int milliseconds)
        {
            timeout = milliseconds;
        }

        public int GetTimeout()
        {
            return timeout;
        }

        public async Task<bool> SendDataAsync(string data)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(data);
            foreach (var destination in destinations)
            {
                bool acknowledged = false;
                for (int attempt = 0; attempt < retryCount; attempt++)
                {
                    udpClient.Send(bytes, bytes.Length, destination);

                    try
                    {
                        var receiveTask = udpClient.ReceiveAsync();
                        if (await Task.WhenAny(receiveTask, Task.Delay(timeout)) == receiveTask)
                        {
                            var receivedData = receiveTask.Result;
                            string receivedMessage = Encoding.UTF8.GetString(receivedData.Buffer);
                            if (receivedMessage == data)
                            {
                                acknowledged = true;
                                break;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("Error during communication: " + ex.Message);
                    }
                }

                if (!acknowledged)
                {
                    Console.WriteLine($"Failed to receive acknowledgment from {destination.Address}:{destination.Port}");
                    return false;
                }
            }

            return true;
        }

        public async Task StartListeningAsync(int localPort)
        {
            try
            {
                if (udpClient == null || udpClient.Client == null || !udpClient.Client.IsBound)
                {
                    udpClient = new UdpClient(new IPEndPoint(IPAddress.Any, localPort));
                }

                while (true)
                {
                    try
                    {
                        var receivedResult = await udpClient.ReceiveAsync();
                        string receivedMessage = Encoding.UTF8.GetString(receivedResult.Buffer);
                        Console.WriteLine($"Received: {receivedMessage} from {receivedResult.RemoteEndPoint}");

                        // Echo back the received message as acknowledgment
                        byte[] responseBytes = Encoding.UTF8.GetBytes(receivedMessage);
                        await udpClient.SendAsync(responseBytes, responseBytes.Length, receivedResult.RemoteEndPoint);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("Error during receiving: " + ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Failed to start listening: " + ex.Message);
            }
        }

        public void Close()
        {
            udpClient.Close();
        }
    }
}