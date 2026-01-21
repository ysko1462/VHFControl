using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using System.IO;

namespace VHFControl
{
    public class UDPTrans
    {
        // single UdpClient used for both send and receive
        private UdpClient udpClient;
        private List<IPEndPoint> destinations;
        private int retryCount;
        private int timeout;

        // logging
        private string logFileBase;
        private string currentLogFilePath;
        private long maxFileSize;
        private bool rotateLogs;
        private readonly object logLock = new object();

        // Event raised when a message is received by the listener
        public event Action<string, IPEndPoint> OnMessageReceived;

        // Pending ACKs: key -> TaskCompletionSource
        // key format: "{id}|{address}:{port}"
        private ConcurrentDictionary<string, TaskCompletionSource<bool>> pendingAcks = new ConcurrentDictionary<string, TaskCompletionSource<bool>>();

        // Singleton instance
        private static UDPTrans _instance;
        private static readonly object _lock = new object();

        // Private constructor for singleton
        private UDPTrans(int timeoutMilliseconds = 1000, int retryCount = 3)
        {
            udpClient = null; // will be created/ bound when StartListeningAsync is called
            destinations = new List<IPEndPoint>();
            timeout = timeoutMilliseconds;
            this.retryCount = retryCount;

            // ensure udp.ini exists with defaults
            try
            {
                if (!File.Exists("udp.ini"))
                {
                    var defaultIni = new StringBuilder();
                    defaultIni.AppendLine("# UDPTrans logging settings");
                    defaultIni.AppendLine("LogFileBase=UDPTrans");
                    defaultIni.AppendLine("MaxFileSize=1048576");
                    defaultIni.AppendLine("RotateLogs=true");
                    File.WriteAllText("udp.ini", defaultIni.ToString());
                }
            }
            catch { }

            // load udp logging settings from udp.ini
            try
            {
                logFileBase = "UDPTrans"; // default base name
                maxFileSize = 1048576; // 1MB
                rotateLogs = true;

                if (File.Exists("udp.ini"))
                {
                    foreach (var line in File.ReadAllLines("udp.ini"))
                    {
                        var l = line.Trim();
                        if (string.IsNullOrEmpty(l) || l.StartsWith("#") || !l.Contains("="))
                            continue;
                        var parts = l.Split('=');
                        var key = parts[0].Trim();
                        var val = parts[1].Split(';')[0].Trim();
                        if (string.Equals(key, "LogFileBase", StringComparison.OrdinalIgnoreCase)) logFileBase = val;
                        else if (string.Equals(key, "MaxFileSize", StringComparison.OrdinalIgnoreCase) && long.TryParse(val, out var s)) maxFileSize = s;
                        else if (string.Equals(key, "RotateLogs", StringComparison.OrdinalIgnoreCase) && bool.TryParse(val, out var r)) rotateLogs = r;
                    }
                }
            }
            catch
            {
                // ignore and use defaults
                logFileBase = "UDPTrans";
                maxFileSize = 1048576;
                rotateLogs = true;
            }

            EnsureLogFile();
            LogUdp("INFO", "UDPTrans initialized");
        }

        // Public accessor for singleton
        public static UDPTrans Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                            _instance = new UDPTrans();
                    }
                }
                return _instance;
            }
        }

        private volatile bool isListeningRequested;
        private volatile int listeningPort;

        public int ListeningPort
        {
            get { return listeningPort; }
        }

        // Indicates whether listener is running (bound)
        public bool IsListening
        {
            get
            {
                try
                {
                    return isListeningRequested && udpClient != null && udpClient.Client != null && udpClient.Client.IsBound;
                }
                catch { return false; }
            }
        }

        private void EnsureLogFile()
        {
            lock (logLock)
            {
                if (string.IsNullOrEmpty(currentLogFilePath))
                {
                    currentLogFilePath = $"{logFileBase}_{DateTime.Now:yyyyMMdd_HHmmss}.log";
                    // write separator
                    try { File.AppendAllText(currentLogFilePath, new string('-', 60) + Environment.NewLine); } catch { }
                }
                else if (rotateLogs)
                {
                    try
                    {
                        var fi = new FileInfo(currentLogFilePath);
                        if (fi.Exists && fi.Length > maxFileSize)
                        {
                            currentLogFilePath = $"{logFileBase}_{DateTime.Now:yyyyMMdd_HHmms}.log";
                            File.AppendAllText(currentLogFilePath, new string('-', 60) + Environment.NewLine);
                        }
                    }
                    catch { }
                }
            }
        }

        private void LogUdp(string prefix, string message)
        {
            try
            {
                EnsureLogFile();
                string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{prefix}] {message}" + Environment.NewLine;
                lock (logLock)
                {
                    File.AppendAllText(currentLogFilePath, logEntry);
                }
            }
            catch { }
        }

        public void AddDestination(string ip, int port)
        {
            var endpoint = new IPEndPoint(IPAddress.Parse(ip), port);
            destinations.Add(endpoint);
            LogUdp("DEST", $"Added destination {ip}:{port}");
        }

        public void RemoveDestination(string ip, int port)
        {
            destinations.RemoveAll(d => d.Address.ToString() == ip && d.Port == port);
            LogUdp("DEST", $"Removed destination {ip}:{port}");
        }

        public void ClearDestinations()
        {
            destinations.Clear();
            LogUdp("DEST", "Cleared destinations");
        }

        public void SetRetryCount(int count)
        {
            retryCount = count;
            LogUdp("CFG", $"RetryCount set to {count}");
        }

        public int GetRetryCount()
        {
            return retryCount;
        }

        public void SetTimeout(int milliseconds)
        {
            timeout = milliseconds;
            LogUdp("CFG", $"Timeout set to {milliseconds}ms");
        }

        public int GetTimeout()
        {
            return timeout;
        }

        // send using the single udpClient; if not bound/created, create a temporary client for send
        private async Task SendBytesAsync(byte[] bytes, IPEndPoint dest)
        {
            if (udpClient != null && udpClient.Client != null && udpClient.Client.IsBound)
            {
                // use bound client
                await udpClient.SendAsync(bytes, bytes.Length, dest).ConfigureAwait(false);
            }
            else
            {
                // use temporary client for send-only
                using (var sender = new UdpClient())
                {
                    await sender.SendAsync(bytes, bytes.Length, dest).ConfigureAwait(false);
                }
            }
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
                        await SendBytesAsync(bytes, destination).ConfigureAwait(false);
                        sent = true;
                        LogUdp("SEND", $"To {destination.Address}:{destination.Port} | {data}");
                        break;
                    }
                    catch (Exception ex)
                    {
                        LogUdp("ERROR", $"Send attempt {attempt} to {destination.Address}:{destination.Port} failed: {ex.Message}");
                        await Task.Delay(50).ConfigureAwait(false);
                    }
                }

                if (!sent)
                {
                    LogUdp("SEND", $"Failed to send to {destination.Address}:{destination.Port}");
                    return false;
                }
            }

            return true;
        }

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
                        await SendBytesAsync(bytes, destination).ConfigureAwait(false);
                        sent = true;
                        LogUdp("SEND", $"To {destination.Address}:{destination.Port} | ID={id} | {data}");
                        break;
                    }
                    catch (Exception ex)
                    {
                        LogUdp("ERROR", $"Send attempt {attempt} to {destination.Address}:{destination.Port} failed: {ex.Message}");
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
                    LogUdp("ACK", $"Timeout waiting ACK from {destination.Address}:{destination.Port} for ID={id}");
                    continue;
                }

                bool ackResult = false;
                try { ackResult = tcs.Task.Result; } catch { ackResult = false; }
                pendingAcks.TryRemove(pendingKey, out _);

                results[$"{destination.Address}:{destination.Port}"] = ackResult;
                LogUdp("ACK", $"ACK from {destination.Address}:{destination.Port} for ID={id}: {ackResult}");
            }

            return results;
        }

        public async Task<bool> StartListeningAsync(int localPort)
        {
            try
            {
                isListeningRequested = true;
                listeningPort = localPort;

                if (udpClient == null || udpClient.Client == null || !udpClient.Client.IsBound)
                {
                    udpClient = new UdpClient(new IPEndPoint(IPAddress.Any, localPort));
                    LogUdp("INFO", $"Listener started on port {localPort}");
                }

                while (isListeningRequested)
                {
                    try
                    {
                        var receivedResult = await udpClient.ReceiveAsync().ConfigureAwait(false);
                        string receivedMessage = Encoding.UTF8.GetString(receivedResult.Buffer);

                        LogUdp("RECV", $"From {receivedResult.RemoteEndPoint.Address}:{receivedResult.RemoteEndPoint.Port} | {receivedMessage}");

                        // If message formatted as "id|payload", parse id and payload
                        string id = null;
                        string payload = receivedMessage;
                        int sep = receivedMessage.IndexOf('|');
                        if (sep > 0)
                        {
                            id = receivedMessage.Substring(0, sep);
                            payload = receivedMessage.Substring(sep + 1);
                        }

                        bool isAckForMe = false;
                        if (!string.IsNullOrEmpty(id))
                        {
                            string key = $"{id}|{receivedResult.RemoteEndPoint.Address}:{receivedResult.RemoteEndPoint.Port}";
                            if (pendingAcks.TryGetValue(key, out var tcs))
                            {
                                // This is an ACK for a message we sent; satisfy awaiting task and DO NOT echo back
                                tcs.TrySetResult(true);
                                isAckForMe = true;
                            }
                        }

                        // Raise event on receive with payload (without id)
                        OnMessageReceived?.Invoke(payload, receivedResult.RemoteEndPoint);

                        // Only echo back (ACK) if this message was NOT an ACK for us
                        if (!isAckForMe)
                        {
                            byte[] responseBytes = Encoding.UTF8.GetBytes(receivedMessage);
                            await udpClient.SendAsync(responseBytes, responseBytes.Length, receivedResult.RemoteEndPoint).ConfigureAwait(false);
                            LogUdp("SEND", $"ACK echo sent to {receivedResult.RemoteEndPoint.Address}:{receivedResult.RemoteEndPoint.Port} | {receivedMessage}");
                        }
                    }
                    catch (ObjectDisposedException)
                    {
                        LogUdp("INFO", "Listener stopped (disposed)");
                        break; // listener closed
                    }
                    catch (SocketException)
                    {
                        if (!isListeningRequested)
                            break;
                        // ignore and continue listening
                    }
                    catch (Exception ex)
                    {
                        LogUdp("ERROR", $"Listener exception: {ex.Message}");
                    }
                }

                return IsListening;
            }
            catch (Exception ex)
            {
                LogUdp("ERROR", $"Failed to start listening: {ex.Message}");
                isListeningRequested = false;
                return false;
            }
        }

        public void StopListening()
        {
            try
            {
                isListeningRequested = false;
                listeningPort = 0;

                try { udpClient?.Close(); } catch { }
                try { udpClient?.Dispose(); } catch { }
                udpClient = null;

                LogUdp("INFO", "Listener stop requested");
            }
            catch (Exception ex)
            {
                LogUdp("ERROR", $"StopListening error: {ex.Message}");
            }
        }

        public void Close()
        {
            StopListening();
            LogUdp("INFO", "UDPTrans closed");
        }
    }
}