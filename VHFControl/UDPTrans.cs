using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Concurrent;

namespace VHFControl
{
    public class UDPTrans
    {
        private UdpClient udpSender;
        private UdpClient udpListener;
        private List<IPEndPoint> destinations;
        private int retryCount;
        private int timeout;

        // Event raised when a message is received by the listener
        public event Action<string, IPEndPoint> OnMessageReceived;

        // Pending ACKs: key -> TaskCompletionSource
        // key format: "{id}|{address}:{port}"
        private ConcurrentDictionary<string, TaskCompletionSource<bool>> pendingAcks = new ConcurrentDictionary<string, TaskCompletionSource<bool>>();

        public UDPTrans(int timeoutMilliseconds = 1000, int retryCount = 3)
        {
            udpSender = new UdpClient();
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

        public void ClearDestinations()
        {
            destinations.Clear();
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
            if (destinations.Count == 0)
                return false;

            byte[] bytes = Encoding.UTF8.GetBytes(data);

            foreach (var destination in destinations)
            {
                bool sent = false;
                for (int attempt = 0; attempt < retryCount; attempt++)
                {
                    try
                    {
                        await udpSender.SendAsync(bytes, bytes.Length, destination).ConfigureAwait(false);
                        sent = true;
                        break;
                    }
                    catch (Exception ex)
                    {
                        // wait a bit before retry
                        await Task.Delay(50).ConfigureAwait(false);
                    }
                }

                if (!sent)
                {
                    return false;
                }
            }

            return true;
        }

        // Send and wait for ACKs from each destination. The listener must be started (StartListeningAsync) to receive ACKs.
        // Returns a map of destination string ("ip:port") to bool indicating ACK received.
        public async Task<Dictionary<string, bool>> SendDataWithAckAsync(string data)
        {
            var results = new Dictionary<string, bool>();

            if (destinations.Count == 0)
                return results;

            foreach (var destination in destinations)
            {
                // generate message id and prefix payload with id
                string id = Guid.NewGuid().ToString("N");
                string payload = id + "|" + data;
                byte[] bytes = Encoding.UTF8.GetBytes(payload);

                string pendingKey = $"{id}|{destination.Address}:{destination.Port}";
                var tcs = new TaskCompletionSource<bool>();
                pendingAcks[pendingKey] = tcs;

                bool sent = false;
                for (int attempt = 0; attempt < retryCount; attempt++)
                {
                    try
                    {
                        await udpSender.SendAsync(bytes, bytes.Length, destination).ConfigureAwait(false);
                        sent = true;
                        break;
                    }
                    catch
                    {
                        await Task.Delay(50).ConfigureAwait(false);
                    }
                }

                if (!sent)
                {
                    pendingAcks.TryRemove(pendingKey, out _);
                    results[$"{destination.Address}:{destination.Port}"] = false;
                    continue;
                }

                // wait for ack or timeout
                var delayTask = Task.Delay(timeout);
                var completed = await Task.WhenAny(tcs.Task, delayTask).ConfigureAwait(false);
                if (completed != tcs.Task)
                {
                    // timeout
                    pendingAcks.TryRemove(pendingKey, out _);
                    results[$"{destination.Address}:{destination.Port}"] = false;
                    continue;
                }

                bool ackResult = false;
                try { ackResult = tcs.Task.Result; } catch { ackResult = false; }
                pendingAcks.TryRemove(pendingKey, out _);

                results[$"{destination.Address}:{destination.Port}"] = ackResult;
            }

            return results;
        }

        public async Task StartListeningAsync(int localPort)
        {
            try
            {
                if (udpListener == null || udpListener.Client == null || !udpListener.Client.IsBound)
                {
                    udpListener = new UdpClient(new IPEndPoint(IPAddress.Any, localPort));
                }

                while (true)
                {
                    try
                    {
                        var receivedResult = await udpListener.ReceiveAsync().ConfigureAwait(false);
                        string receivedMessage = Encoding.UTF8.GetString(receivedResult.Buffer);

                        // If message formatted as "id|payload", parse id and payload
                        string id = null;
                        string payload = receivedMessage;
                        int sep = receivedMessage.IndexOf('|');
                        if (sep > 0)
                        {
                            id = receivedMessage.Substring(0, sep);
                            payload = receivedMessage.Substring(sep + 1);
                        }

                        if (!string.IsNullOrEmpty(id))
                        {
                            string key = $"{id}|{receivedResult.RemoteEndPoint.Address}:{receivedResult.RemoteEndPoint.Port}";
                            if (pendingAcks.TryGetValue(key, out var tcs))
                            {
                                tcs.TrySetResult(true);
                            }
                        }

                        // Raise event on receive with payload (without id)
                        OnMessageReceived?.Invoke(payload, receivedResult.RemoteEndPoint);

                        // Echo back the received raw message (including id) as acknowledgment
                        byte[] responseBytes = Encoding.UTF8.GetBytes(receivedMessage);
                        await udpListener.SendAsync(responseBytes, responseBytes.Length, receivedResult.RemoteEndPoint).ConfigureAwait(false);
                    }
                    catch (ObjectDisposedException)
                    {
                        break; // listener closed
                    }
                    catch (Exception ex)
                    {
                        // ignore and continue listening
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
            try
            {
                udpListener?.Close();
                udpSender?.Close();
            }
            catch { }
        }
    }
}