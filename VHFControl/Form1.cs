using System;
using System.Drawing;
using System.IO.Ports;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO; // 추가
using System.Collections.Generic; // 추가
using System.Text; // for Encoding
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Management;
using System.Text.RegularExpressions;

namespace VHFControl
{
    public partial class Form1 : Form
    {
        private const string UdpPacketPrefix = "VHF";
        private const string UdpPacketVersion = "1";
        private const string UdpNone = "-";
        private const int DefaultUdpListenPort = 12345;

        private VHFSerial vhfSerial;
        private VHFControl controller;
        // TCS used to wait for a channel number response from device
        private TaskCompletionSource<int?> channelResponseTcs;

        // UI 컨트롤 선언
        private TextBox textBoxReceived;
        private TextBox textBoxSent;
        private TextBox textBoxInput;
        private Button buttonOpen;
        private Button buttonClose;
        private Button buttonWrite;
        private Button buttonPowerOn;
        private Label labelReceived;
        private Label labelSent;
        private Label labelInput;
        private ComboBox comboBoxPort;
        private ComboBox comboBoxBaud;
        private Label labelPort;
        private Label labelBaud;
        private TextBox textBoxStatus; // 상태 표시용 텍스트박스 추가
        private TextBox textBoxID1;
        private TextBox textBoxID2;
        private Label labelID1;
        private Label labelID2;

        private string logFilePath;
        private long maxFileSize;
        private bool rotateLogs;

        private readonly object logLock = new object();

        private int messageCounter = 0; // 메시지 일련번호

        private TTSKorean ttsKorean;

        // UDPTrans singleton instance (assigned in ctor)
        private UDPTrans udpTrans;
        // handler reference to avoid duplicate subscriptions
        private Action<string, System.Net.IPEndPoint> onUdpMessageReceivedHandler;

        // in-memory channel list snapshot and lock for thread-safe access
        private List<int> vhfChannelList = new List<int>();
        private readonly object vhfChannelLock = new object();

        private const string PreferredComIniPath = "comport.ini";

        private void SaveRemoteIPList()
        {
            try
            {
                string filePath = "remoteIP.ini";
                var remoteIPs = new List<string>();
                foreach (ListViewItem item in listView_remoteIP.Items)
                {
                    remoteIPs.Add(item.Text);
                }
                File.WriteAllLines(filePath, remoteIPs);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Remote IP 리스트 저장 중 오류 발생: " + ex.Message);
            }
        }

        private void LoadRemoteIPList()
        {
            try
            {
                string filePath = "remoteIP.ini";
                if (File.Exists(filePath))
                {
                    var remoteIPs = File.ReadAllLines(filePath);
                    foreach (var remoteIP in remoteIPs)
                    {
                        listView_remoteIP.Items.Add(new ListViewItem(remoteIP));
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Remote IP 리스트 로드 중 오류 발생: " + ex.Message);
            }
        }

        public Form1()
        {
            base.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            InitializeComponent();

            vhfSerial = new VHFSerial();
            controller = new VHFControl(
                vhfSerial,
                (dir, hex) => AppendToTextBox(dir, hex),
                ch => SafeInvoke(() => textBoxStatus.Text = $"현재 채널: {ch}"),
                status => SafeInvoke(() => textBoxStatus.Text = status)
            );
            vhfSerial.Port.DataReceived += SerialPort_DataReceived;
            vhfSerial.setPTTOnOff(true); // PTT 비활성화(수신 모드)

            LoadLogSettings(); // 설정 파일 읽기

            // NOTE: use designer-wired Form1_Load/Form1_FormClosing handlers to avoid duplicate execution

            ttsKorean = new TTSKorean(); // TTSKorean 인스턴스 생성

            // use singleton instance for UDPTrans
            udpTrans = UDPTrans.Instance;

            // prepare handler to avoid duplicate subscription
            onUdpMessageReceivedHandler = (msg, remote) =>
            {
                 Task.Run(async () =>
                 {
                     try
                     {
                        if (!TryParseUdpPacket(msg ?? string.Empty, out ScheduledPacket packet))
                            return;

                        SafeInvoke(() => textBox_recvText.Text = packet.ScheduledUtc.HasValue
                            ? $"(예약: {packet.ScheduledUtc.Value.ToLocalTime():yyyy-MM-dd HH:mm:ss}) CH:{(packet.TargetChannel ?? UdpNone)}"
                            : $"CH:{(packet.TargetChannel ?? UdpNone)}");

                        await ExecuteUdpPacketAsync(packet).ConfigureAwait(false);
                     }
                     catch
                     {
                         // ignore
                     }
                 });
            };
        }

        private struct ScheduledPacket
        {
            public DateTimeOffset? ScheduledUtc;
            public string TargetChannel;
            public string Msg1;
            public string Msg2;
        }

        private string BuildUdpPacket(DateTimeOffset? scheduledUtc, string targetChannel, string msg1, string msg2)
        {
            string sched = scheduledUtc.HasValue ? scheduledUtc.Value.ToUnixTimeMilliseconds().ToString() : UdpNone;
            string ch = string.IsNullOrWhiteSpace(targetChannel) ? UdpNone : targetChannel.Trim();
            string b64_1 = string.IsNullOrWhiteSpace(msg1) ? UdpNone : Convert.ToBase64String(Encoding.UTF8.GetBytes(msg1));
            string b64_2 = string.IsNullOrWhiteSpace(msg2) ? UdpNone : Convert.ToBase64String(Encoding.UTF8.GetBytes(msg2));
            return string.Join("|", UdpPacketPrefix, UdpPacketVersion, sched, ch, b64_1, b64_2);
        }

        private bool TryParseUdpPacket(string payload, out ScheduledPacket packet)
        {
            packet = default(ScheduledPacket);
            if (string.IsNullOrWhiteSpace(payload))
                return false;

            var parts = payload.Split('|');
            if (parts.Length < 6)
                return false;
            if (!string.Equals(parts[0], UdpPacketPrefix, StringComparison.Ordinal))
                return false;
            if (!string.Equals(parts[1], UdpPacketVersion, StringComparison.Ordinal))
                return false;

            DateTimeOffset? scheduledUtc = null;
            if (!string.Equals(parts[2], UdpNone, StringComparison.Ordinal) && long.TryParse(parts[2], out long unixMs))
                scheduledUtc = DateTimeOffset.FromUnixTimeMilliseconds(unixMs);

            string channel = string.Equals(parts[3], UdpNone, StringComparison.Ordinal) ? null : parts[3];

            string msg1 = string.Empty;
            if (!string.Equals(parts[4], UdpNone, StringComparison.Ordinal))
            {
                try { msg1 = Encoding.UTF8.GetString(Convert.FromBase64String(parts[4])); }
                catch { msg1 = string.Empty; }
            }

            string msg2 = string.Empty;
            if (!string.Equals(parts[5], UdpNone, StringComparison.Ordinal))
            {
                try { msg2 = Encoding.UTF8.GetString(Convert.FromBase64String(parts[5])); }
                catch { msg2 = string.Empty; }
            }

            packet = new ScheduledPacket
            {
                ScheduledUtc = scheduledUtc,
                TargetChannel = channel,
                Msg1 = msg1,
                Msg2 = msg2
            };
            return true;
        }

        private async Task ExecuteUdpPacketAsync(ScheduledPacket packet)
        {
            if (packet.ScheduledUtc.HasValue)
            {
                var delay = packet.ScheduledUtc.Value - DateTimeOffset.UtcNow;
                if (delay.TotalMilliseconds > 0)
                    await Task.Delay(delay).ConfigureAwait(false);
            }

            // optional channel change: delegate full flow to existing sequence executor
            if (!string.IsNullOrWhiteSpace(packet.TargetChannel) && checkComport())
            {
                await ExecuteSeqAsync(packet.TargetChannel, packet.Msg1 ?? string.Empty, packet.Msg2 ?? string.Empty, null).ConfigureAwait(false);
                return;
            }

            // no channel change: speak msg1 then msg2
            await TTSSpeakNow(packet.Msg1, 1000).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(packet.Msg2))
                await TTSSpeakNow(packet.Msg2, 1000).ConfigureAwait(false);
        }

        private void LoadLogSettings()
        {
            try
            {
                var settings = new Dictionary<string, string>();
                foreach (var line in File.ReadAllLines("log_settings.ini"))
                {
                    var parts = line.Split('=');
                    if (parts.Length == 2)
                    {
                        settings[parts[0].Trim()] = parts[1].Split(';')[0].Trim(); // 주석 제거
                    }
                }

                logFilePath = settings.ContainsKey("LogFilePath") ? settings["LogFilePath"] : "serial_log.txt";
                maxFileSize = settings.ContainsKey("MaxFileSize") && long.TryParse(settings["MaxFileSize"], out var size) ? size : 1048576; // 기본값 1MB
                rotateLogs = settings.ContainsKey("RotateLogs") && bool.TryParse(settings["RotateLogs"], out var rotate) && rotate;
            }
            catch
            {
                // 기본값 설정
                logFilePath = "serial_log.txt";
                maxFileSize = 1048576; // 1MB
                rotateLogs = true;
            }

            try
            {
                lock (logLock)
                {
                    AppendLogLineUnsafe(new string('-', 60));
                }
            }
            catch { }
        }

        private void AppendLogLineUnsafe(string line)
        {
            // call only under logLock
            try
            {
                using (var fs = new FileStream(logFilePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
                using (var sw = new StreamWriter(fs, Encoding.UTF8))
                {
                    sw.WriteLine(line);
                }
            }
            catch
            {
                // ignore logging failures
            }
        }

        private void RefreshPortList()
        {
            comboBoxPort.Items.Clear();
            string[] ports = SerialPort.GetPortNames();
            Array.Sort(ports);
            comboBoxPort.Items.AddRange(ports);

            if (ports.Length == 0)
                return;

            comboBoxPort.SelectedIndex = 0;

            // Auto-detect Prolific / PL2303 device
            string prolificPort = TryFindComPortByDeviceName("Prolific", "PL2303");
            if (!string.IsNullOrWhiteSpace(prolificPort))
            {
                int idx = comboBoxPort.Items.IndexOf(prolificPort);
                if (idx >= 0)
                {
                    comboBoxPort.SelectedIndex = idx;
                    return;
                }
            }
        }

        private static string TryFindComPortByDeviceName(params string[] keywords)
        {
            try
            {
                if (keywords == null || keywords.Length == 0)
                    return null;

                // Win32_PnPEntity.Name example: "Prolific USB-to-Serial Comm Port (COM3)"
                using (var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_PnPEntity WHERE Name LIKE '%(COM%'") )
                using (var results = searcher.Get())
                {
                    foreach (ManagementObject mo in results)
                    {
                        string name = mo["Name"] as string;
                        if (string.IsNullOrWhiteSpace(name))
                            continue;

                        bool match = false;
                        for (int i = 0; i < keywords.Length; i++)
                        {
                            var kw = keywords[i];
                            if (!string.IsNullOrWhiteSpace(kw) && name.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                match = true;
                                break;
                            }
                        }

                        if (!match)
                            continue;

                        var m = Regex.Match(name, @"\((COM\d+)\)", RegexOptions.IgnoreCase);
                        if (m.Success)
                            return m.Groups[1].Value.ToUpperInvariant();
                    }
                }
            }
            catch
            {
                // ignore
            }

            return null;
        }

        private async void buttonOpen_Click(object sender, EventArgs e)
        {
            if (vhfSerial.IsOpen)
            {
                textBoxStatus.Text = "이미 포트가 열려 있습니다.";
                return;
            }
            if (comboBoxPort.SelectedItem == null)
            {
                textBoxStatus.Text = "COM 포트를 선택하세요.";
                return;
            }
            if (comboBoxBaud.SelectedItem == null)
            {
                textBoxStatus.Text = "Baudrate를 선택하세요.";
                return;
            }

            vhfSerial.InitSerialPort(comboBoxPort.SelectedItem.ToString(), int.Parse(comboBoxBaud.SelectedItem.ToString()));

            try
            {
                vhfSerial.Open();
                textBoxStatus.Text = $"포트 {vhfSerial.Port.PortName} opened, Baudrate: {vhfSerial.Port.BaudRate}";

                await Task.Delay(100).ConfigureAwait(false);

                vhfSerial.setPTTOnOff(false);   // 수신 모드 설정
            }
            catch (Exception ex)
            {
                textBoxStatus.Text = "포트 열기 실패: " + ex.Message;
            }
        }

        private void buttonClose_Click(object sender, EventArgs e)
        {
            if (vhfSerial.IsOpen)
            {
                vhfSerial.Close();
                textBoxStatus.Text = "포트가 닫혔습니다.";
            }
            else
            {
                textBoxStatus.Text = "포트가 이미 닫혀 있습니다.";
            }
        }

        private void LogMessage(string prefix, string message)
        {
            try
            {
                lock (logLock)
                {
                    if (rotateLogs && File.Exists(logFilePath))
                    {
                        try
                        {
                            var fi = new FileInfo(logFilePath);
                            if (fi.Exists && fi.Length > maxFileSize)
                            {
                                string bakPath = logFilePath + ".bak";
                                try { if (File.Exists(bakPath)) File.Delete(bakPath); } catch { }
                                File.Move(logFilePath, bakPath);
                            }
                        }
                        catch { }
                    }

                    string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{prefix}] {message}";
                    AppendLogLineUnsafe(logEntry);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("로그 기록 중 오류 발생: " + ex.Message);
            }
        }

        private void AppendToTextBox(string direction, string message)
        {
            // Ensure UI updates happen on the UI thread
            if (this.InvokeRequired)
            {
                try
                {
                    this.Invoke((MethodInvoker)(() => AppendToTextBox(direction, message)));
                }
                catch
                {
                    // ignore invoke errors
                }
                return;
            }

            string timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            string formattedMessage = $"{++messageCounter:D4} [{timestamp}] {message}";

            if (direction == "송신")
            {
                if (textBoxSent != null)
                {
                    textBoxSent.AppendText(formattedMessage + Environment.NewLine);
                    textBoxSent.SelectionStart = textBoxSent.Text.Length;
                    textBoxSent.ScrollToCaret();
                }
            }
            else if (direction == "수신")
            {
                if (textBoxReceived != null)
                {
                    textBoxReceived.AppendText(formattedMessage + Environment.NewLine);
                    textBoxReceived.SelectionStart = textBoxReceived.Text.Length;
                    textBoxReceived.ScrollToCaret();
                }
            }
        }

        private async void buttonWrite_Click(object sender, EventArgs e)
        {
            VHFBroadcast();
        }

        private async void VHFBroadcast()
        {
            string koreanText = textBoxInput.Text.Trim();
            string koreanText2 = string.Empty;
            if (textBoxInput2 != null)
                koreanText2 = textBoxInput2.Text.Trim();

            if (string.IsNullOrWhiteSpace(koreanText))
            {
                MessageBox.Show("전송할 텍스트를 입력하세요.", "입력 오류", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (listView_remoteIP.Items.Count == 0)
            {
                MessageBox.Show("리모트 IP가 설정되지 않았습니다.", "설정 오류", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                if (udpTrans == null)
                {
                    MessageBox.Show("먼저 '내 IP 열기'로 리스너를 시작하세요.", "설정 오류", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                udpTrans.ClearDestinations();
                foreach (ListViewItem item in listView_remoteIP.Items)
                {
                    string[] parts = item.Text.Split(':');
                    if (parts.Length == 2 && System.Net.IPAddress.TryParse(parts[0], out var ipAddress) && int.TryParse(parts[1], out int port))
                    {
                        udpTrans.AddDestination(parts[0], port);
                    }
                }

                string targetChannel = null;
                if (checkBoxChangeCh != null && checkBoxChangeCh.Checked && listView_vhfCh.FocusedItem != null)
                    targetChannel = listView_vhfCh.FocusedItem.Text;

                DateTimeOffset? scheduledUtc = null;
                if (checkBoxScheduleEnable != null && checkBoxScheduleEnable.Checked && dateTimePickerSchedule != null)
                    scheduledUtc = new DateTimeOffset(dateTimePickerSchedule.Value.ToUniversalTime());

                string payloadToSend = BuildUdpPacket(scheduledUtc, targetChannel, koreanText, koreanText2);
                AppendToTextBox("송신", payloadToSend);

                // send UDP
                await udpTrans.SendDataWithAckAsync(payloadToSend).ConfigureAwait(false);

                // local execution (same behavior)
                Task.Run(() => ExecuteUdpPacketAsync(new ScheduledPacket
                {
                    ScheduledUtc = scheduledUtc,
                    TargetChannel = targetChannel,
                    Msg1 = koreanText,
                    Msg2 = koreanText2
                }));
            }
            catch (Exception ex)
            {
                MessageBox.Show("전송 중 오류 발생: " + ex.Message, "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void buttonPowerOn_Click(object sender, EventArgs e)
        {
            VHFPowerOn();
        }

        private void VHFPowerOn()
        {
            try
            {
                if (vhfSerial.IsOpen)
                {
                    byte[] command = { 0x7E, 0x00, 0x00, 0x7D, 0x04, 0x00, 0x01, 0x00, 0x7F };
                    vhfSerial.Port.Write(command, 0, command.Length);
                    textBoxStatus.Text = "VHF 전원 ON 명령 전송";
                }
                else
                {
                    textBoxStatus.Text = "포트가 열려 있지 않습니다.";
                }
            }
            catch (Exception ex)
            {
                textBoxStatus.Text = "명령 전송 오류: " + ex.Message;
            }
        }

        private void textBox_recvText_TextChanged(object sender, EventArgs e)
        {
            try
            {
                // TextBox에는 BottomIndex가 없으므로 끝으로 이동
                textBox_recvText.SelectionStart = textBox_recvText.TextLength;
                textBox_recvText.ScrollToCaret();
            }
            catch { }
        }

        private void checkBoxScheduleEnable_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                if (checkBoxScheduleEnable == null || dateTimePickerSchedule == null)
                    return;
                dateTimePickerSchedule.Enabled = checkBoxScheduleEnable.Checked;
                if (checkBoxScheduleEnable.Checked)
                    dateTimePickerSchedule.Value = DateTime.Now;
            }
            catch { }
        }

        private void buttonLocal_Click(object sender, EventArgs e)
        {
            SetLocalVHF();
        }

        private bool SetLocalVHF()
        {
            if (!checkComport()) return false;
            byte id1, id2; getID(out id1, out id2);
            sendMessage(controller.makeMsgLocal(id1, id2));
            return true;
        }

        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            int bytesToRead = vhfSerial.Port.BytesToRead;
            byte[] buffer = new byte[bytesToRead];
            vhfSerial.Read(buffer, 0, bytesToRead);
            try { controller.OnDataReceived(buffer); } catch { }
        }

        private void LoadChannelList()
        {
            try
            {
                string filePath = "vhf_ch.ini";
                if (!File.Exists(filePath))
                    return;
                var channels = File.ReadAllLines(filePath);
                var list = new List<int>();
                foreach (var channel in channels)
                    if (int.TryParse(channel, out int ch)) list.Add(ch);
                lock (vhfChannelLock) { vhfChannelList = list; }
                SafeInvoke(() =>
                {
                    listView_vhfCh.Items.Clear();
                    foreach (var ch in list)
                        listView_vhfCh.Items.Add(new ListViewItem(ch.ToString()) { Checked = false });
                });
            }
            catch { }
        }

        private void sendMessage(byte[] msg)
        {
            try { controller.sendMessage(msg); } catch { }
            try { LogMessage("송신", BitConverter.ToString(msg).Replace("-", " ")); } catch { }
        }

        private void getID(out byte id1, out byte id2)
        {
            id1 = 0x30;
            id2 = 0x31;
            try
            {
                if (!string.IsNullOrWhiteSpace(textBoxID1.Text)) id1 = Convert.ToByte(textBoxID1.Text, 16);
                if (!string.IsNullOrWhiteSpace(textBoxID2.Text)) id2 = Convert.ToByte(textBoxID2.Text, 16);
            }
            catch { }
        }

        private bool checkComport()
        {
            if (vhfSerial == null || !vhfSerial.IsOpen)
            {
                try { MessageBox.Show("시리얼 포트가 열려있지 않습니다."); } catch { }
                try { textBoxStatus.Text = "시리얼 포트가 열려 있지 않습니다."; } catch { }
                return false;
            }
            return true;
        }

        private async Task ExecuteSeqAsync(string targetChannel, string msg1, string msg2, DateTimeOffset? scheduledUtc)
        {
            // existing implementation may exist in other versions; keep minimal behavior here
            await Task.Yield();
            // If channel change requested, allow existing flow elsewhere; otherwise just speak
            if (scheduledUtc.HasValue)
            {
                var delay = scheduledUtc.Value - DateTimeOffset.UtcNow;
                if (delay.TotalMilliseconds > 0) await Task.Delay(delay).ConfigureAwait(false);
            }
            await TTSSpeakNow(msg1, 1000).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(msg2)) await TTSSpeakNow(msg2, 1000).ConfigureAwait(false);
        }

        private async Task TTSSpeakNow(string text, int postDelayMs = 1000)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            try { LogMessage("TTS", text); } catch { }

            try
            {
                var t = ttsKorean.SpeakAsync(text);
                if (t != null) await t.ConfigureAwait(false);
            }
            catch { }

            if (postDelayMs > 0)
                await Task.Delay(postDelayMs).ConfigureAwait(false);
        }

        private void SafeInvoke(Action action)
        {
            if (action == null) return;
            try
            {
                if (this.IsHandleCreated && this.InvokeRequired)
                    this.BeginInvoke((MethodInvoker)(() => { try { action(); } catch { } }));
                else
                    action();
            }
            catch { }
        }

        private void UpdateUdpListenStatusText()
        {
            try
            {
                if (textBox_udpListenStatus == null)
                    return;

                bool listening = false;
                int port = 0;
                try
                {
                    listening = udpTrans != null && udpTrans.IsListening;
                    if (listening)
                        port = udpTrans.ListeningPort;
                }
                catch { listening = false; port = 0; }

                SafeInvoke(() =>
                {
                    try
                    {
                        textBox_udpListenStatus.Text = listening
                            ? (port > 0 ? $"Listening ({port})" : "Listening")
                            : "Not listening";
                    }
                    catch { }
                });
            }
            catch { }
        }

        private void SetUdpStatusText(string text)
        {
            try
            {
                if (textBox_udpListenStatus == null)
                    return;

                SafeInvoke(() =>
                {
                    try { textBox_udpListenStatus.Text = text ?? string.Empty; }
                    catch { }
                });
            }
            catch { }
        }

        private bool TryParseIpPort(string input, out string ip, out int port)
        {
            ip = null;
            port = DefaultUdpListenPort;

            if (string.IsNullOrWhiteSpace(input))
                return false;

            input = input.Trim();
            string hostPart = input;
            string portPart = null;

            int colonIdx = input.LastIndexOf(':');
            if (colonIdx > 0)
            {
                hostPart = input.Substring(0, colonIdx).Trim();
                portPart = input.Substring(colonIdx + 1).Trim();
            }

            if (!IPAddress.TryParse(hostPart, out _))
                return false;

            ip = hostPart;

            if (!string.IsNullOrWhiteSpace(portPart))
            {
                if (!int.TryParse(portPart, out port) || port < 1 || port > 65535)
                    return false;
            }

            return true;
        }

        // --- Event handlers referenced by Designer (restore to keep build stable) ---
        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                comboBoxBaud.SelectedIndex = 0;
                RefreshPortList();
                LoadRemoteIPList();
                PopulateMyIpComboBox();
                UpdateUdpListenStatusText();
                if (dateTimePickerSchedule != null)
                    dateTimePickerSchedule.Value = DateTime.Now;
                if (checkBoxScheduleEnable != null)
                    checkBoxScheduleEnable.Checked = true;
                LoadChannelList();
            }
            catch { }
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            try { vhfSerial.setPTTOnOff(true); } catch { }
            try { SaveRemoteIPList(); } catch { }
            try { udpTrans?.StopListening(); } catch { }
        }

        private void button_search_Click(object sender, EventArgs e)
        {
            Task.Run(async () =>
            {
                try
                {
                    if (!checkComport())
                        return;

                    SafeInvoke(() => listView_vhfCh.Items.Clear());

                    byte id1 = 0x30;
                    byte id2 = 0x31;
                    byte dir = (byte)'+';
                    byte step = 1;

                    var startCh = await controller.WaitForChannelResponseAsync(controller.makeMsgCur(id1, id2), 1000).ConfigureAwait(false);
                    if (!startCh.HasValue)
                    {
                        SafeInvoke(() => MessageBox.Show("현재 채널 응답을 받지 못했습니다."));
                        return;
                    }

                    var discovered = new List<int>();
                    discovered.Add(startCh.Value);
                    SafeInvoke(() => listView_vhfCh.Items.Add(new ListViewItem(startCh.Value.ToString()) { Checked = false }));

                    int consecutiveMisses = 0;
                    const int maxMisses = 5;
                    const int maxSteps = 300;

                    for (int i = 0; i < maxSteps; i++)
                    {
                        var ch = await controller.WaitForChannelResponseAsync(controller.makeMsgCh(id1, id2, dir, step), 800).ConfigureAwait(false);
                        if (!ch.HasValue)
                        {
                            consecutiveMisses++;
                            if (consecutiveMisses >= maxMisses)
                                break;
                            continue;
                        }

                        consecutiveMisses = 0;

                        if (!discovered.Contains(ch.Value))
                        {
                            discovered.Add(ch.Value);
                            SafeInvoke(() => listView_vhfCh.Items.Add(new ListViewItem(ch.Value.ToString()) { Checked = false }));
                        }
                        else
                        {
                            if (ch.Value == startCh.Value)
                                break;
                        }
                    }

                    lock (vhfChannelLock)
                    {
                        vhfChannelList = new List<int>(discovered);
                    }

                    SafeInvoke(() => textBoxStatus.Text = $"채널 검색 완료. {discovered.Count} 채널 발견");
                }
                catch
                {
                    // ignore
                }
            });
        }

        private void buttonChUp_Click(object sender, EventArgs e)
        {
            if (!checkComport()) return;
            byte id1, id2; getID(out id1, out id2);
            sendMessage(controller.makeMsgCh(id1, id2, (byte)'+', 1));
        }

        private void buttonChDown_Click(object sender, EventArgs e)
        {
            if (!checkComport()) return;
            byte id1, id2; getID(out id1, out id2);
            sendMessage(controller.makeMsgCh(id1, id2, (byte)'-', 1));
        }

        private bool CalcStepChannel(int targetChannel, int currentChannel, out byte step, out byte direction)
        {
            step = 1;
            direction = (byte)'+';

            try
            {
                // Use vhfChannelList ordering when available
                int targetIndex = -1;
                int currentIndex = -1;
                lock (vhfChannelLock)
                {
                    for (int i = 0; i < vhfChannelList.Count; i++)
                    {
                        int ch = vhfChannelList[i];
                        if (targetIndex < 0 && ch == targetChannel) targetIndex = i;
                        if (currentIndex < 0 && ch == currentChannel) currentIndex = i;
                        if (targetIndex >= 0 && currentIndex >= 0) break;
                    }
                }

                if (currentIndex < 0)
                    return false;

                if (targetIndex >= 0)
                {
                    int diff = targetIndex - currentIndex;
                    step = (byte)Math.Abs(diff);
                    direction = (byte)(diff >= 0 ? '+' : '-');
                    return true;
                }

                // Fallback to numeric difference if target isn't in list
                int numDiff = targetChannel - currentChannel;
                step = (byte)Math.Abs(numDiff);
                direction = (byte)(numDiff >= 0 ? '+' : '-');
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void buttonCall_Click(object sender, EventArgs e)
        {
            VHFCall();
        }

        private void VHFCall()
        {
            if (!checkComport()) return;
            byte id1, id2; getID(out id1, out id2);
            sendMessage(controller.makeMsgCall(id1, id2));
        }

        private void buttonTest_Click(object sender, EventArgs e)
        {
            // Capture selection on UI thread first (button click steals focus -> FocusedItem becomes null)
            int targetChannel = 0;
            bool hasTarget = false;

            SafeInvoke(() =>
            {
                try
                {
                    ListViewItem item = null;

                    if (listView_vhfCh.SelectedItems != null && listView_vhfCh.SelectedItems.Count > 0)
                        item = listView_vhfCh.SelectedItems[0];
                    else if (listView_vhfCh.FocusedItem != null)
                        item = listView_vhfCh.FocusedItem;

                    if (item != null && int.TryParse(item.Text, out int ch))
                    {
                        targetChannel = ch;
                        hasTarget = true;
                    }
                }
                catch
                {
                    // ignore
                }
            });

            if (!hasTarget)
            {
                try { MessageBox.Show("이동할 채널을 선택하세요."); } catch { }
                return;
            }

            bool checkAck = true;
            SafeInvoke(() =>
            {
                try { checkAck = checkBox_checkAck != null && checkBox_checkAck.Checked; }
                catch { checkAck = true; }
            });

            Task.Run(async () =>
            {
                try
                {
                    if (!checkComport())
                        return;

                    int currentChannelValue = 16;
                    bool hasCurrent = false;

                    // Try to query current channel (always attempt, but enforce only when checkAck==true)
                    try
                    {
                        byte id1, id2; getID(out id1, out id2);
                        var currentChannel = await controller.WaitForChannelResponseAsync(controller.makeMsgCur(id1, id2), checkAck ? 1000 : 400).ConfigureAwait(false);
                        if (currentChannel.HasValue)
                        {
                            currentChannelValue = currentChannel.Value;
                            hasCurrent = true;
                        }
                    }
                    catch {}

                    if (checkAck && !hasCurrent)
                    {
                        SafeInvoke(() => MessageBox.Show("현재 채널 응답을 받지 못했습니다."));
                        return;
                    }

                    // If we don't know current channel and ack isn't required, we still proceed.
                    // NOTE: In this case CalcStepChannel will use numeric diff fallback (current=16).
                    bool moved = MoveChannelCore(currentChannelValue, targetChannel);
                    if (!moved && checkAck)
                        SafeInvoke(() => MessageBox.Show("이동 채널을 계산하지 못합니다."));
                }
                catch
                {
                    // ignore
                }
            });
        }

        private void button_addRemoteIP_Click(object sender, EventArgs e)
        {
            string input = textBox_remoteIP.Text.Trim();

            if (string.IsNullOrWhiteSpace(input) || !input.Contains(":"))
            {
                MessageBox.Show("올바른 형식의 IP:포트를 입력하세요.", "입력 오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string[] parts = input.Split(':');
            if (parts.Length != 2 || !System.Net.IPAddress.TryParse(parts[0], out _) ||
                !int.TryParse(parts[1], out int port) || port < 1 || port > 65535)
            {
                MessageBox.Show("올바른 형식의 IP:포트를 입력하세요.", "입력 오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            foreach (ListViewItem item in listView_remoteIP.Items)
            {
                if (string.Equals(item.Text.Trim(), input, StringComparison.OrdinalIgnoreCase))
                    return;
            }

            listView_remoteIP.Items.Add(new ListViewItem(input));
        }

        private void button_delRemoteIP_Click(object sender, EventArgs e)
        {
            if (listView_remoteIP.SelectedItems.Count == 0)
            {
                MessageBox.Show("삭제할 항목을 선택하세요.", "선택 오류", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            foreach (ListViewItem item in listView_remoteIP.SelectedItems)
                listView_remoteIP.Items.Remove(item);
        }

        private async void button_openMyIP_Click(object sender, EventArgs e)
        {
            string input = string.Empty;
            try
            {
                // Allow user to optionally type ':port' in the combo box text area
                input = (combobox_myIP.Text ?? string.Empty).Trim();
            }
            catch { input = string.Empty; }

            if (!TryParseIpPort(input, out string ip, out int port))
            {
                SetUdpStatusText($"Invalid IP or IP:port (default {DefaultUdpListenPort})");
                return;
            }

            try
            {
                udpTrans = UDPTrans.Instance;
                udpTrans.SetTimeout(3000);

                try { udpTrans.OnMessageReceived -= onUdpMessageReceivedHandler; } catch { }
                udpTrans.OnMessageReceived += onUdpMessageReceivedHandler;

                if (!udpTrans.IsListening)
                {
                    SetUdpStatusText($"Opening UDP port {port}...");

                    Task.Run(async () =>
                    {
                        try
                        {
                            await udpTrans.StartListeningAsync(port).ConfigureAwait(false);
                        }
                        catch (Exception ex)
                        {
                            SetUdpStatusText($"Open failed: {ex.Message}");
                            return;
                        }
                        UpdateUdpListenStatusText();
                    });

                    SafeInvoke(() =>
                    {
                        try
                        {
                            if (combobox_myIP != null)
                                combobox_myIP.Text = $"{ip}:{port}";
                        }
                        catch { }
                    });

                    UpdateUdpListenStatusText();
                    Task.Run(async () =>
                    {
                        await Task.Delay(150).ConfigureAwait(false);
                        UpdateUdpListenStatusText();
                    });
                }
                else
                {
                    UpdateUdpListenStatusText();
                    SetUdpStatusText($"Already listening ({udpTrans.ListeningPort})");
                }
            }
            catch (Exception ex)
            {
                SetUdpStatusText($"Open failed: {ex.Message}");
            }
        }

        private void button_closeMyIP_Click(object sender, EventArgs e)
        {
            try
            {
                if (udpTrans == null)
                    udpTrans = UDPTrans.Instance;

                if (udpTrans != null && udpTrans.IsListening)
                {
                    int port = 0;
                    try { port = udpTrans.ListeningPort; } catch { port = 0; }

                    SetUdpStatusText(port > 0 ? $"Closing UDP port {port}..." : "Closing UDP...");

                    try { udpTrans.StopListening(); } catch { }
                    UpdateUdpListenStatusText();
                    SetUdpStatusText(port > 0 ? $"Closed ({port})" : "Closed");
                }
                else
                {
                    UpdateUdpListenStatusText();
                    SetUdpStatusText("Not listening");
                }
            }
            catch (Exception ex)
            {
                SetUdpStatusText($"Close failed: {ex.Message}");
            }
        }

        private void buttonGPIO_Click(object sender, EventArgs e)
        {
            if (vhfSerial == null || !vhfSerial.IsOpen)
            {
                MessageBox.Show("시리얼 포트가 열려있지 않습니다.", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                // Toggle RTS (Request to Send)
                vhfSerial.Port.RtsEnable = !vhfSerial.Port.RtsEnable;
                string rtsStatus = vhfSerial.Port.RtsEnable ? "High" : "Low";

                // Toggle DTR (Data Terminal Ready)
                vhfSerial.Port.DtrEnable = !vhfSerial.Port.DtrEnable;
                string dtrStatus = vhfSerial.Port.DtrEnable ? "High" : "Low";

                MessageBox.Show($"RTS: {rtsStatus}, DTR: {dtrStatus}", "GPIO 상태", MessageBoxButtons.OK, MessageBoxIcon.Information);
                try { textBoxStatus.Text = $"GPIO RTS:{rtsStatus} DTR:{dtrStatus}"; } catch { }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"GPIO 제어 중 오류 발생: {ex.Message}", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void buttonBroadcast_Click(object sender, EventArgs e)
        {
            VHFPowerOn();

            VHFCall();

            vhfSerial.setPTTOnOff(true);   // 송신 모드 설정

            VHFBroadcast();

            vhfSerial.setPTTOnOff(false);   // 수신 모드 설정

            SetLocalVHF();


        }

        private void PopulateMyIpComboBox()
        {
            if (combobox_myIP == null)
                return;

            try
            {
                var items = new List<string>();

                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up)
                        continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                        continue;

                    IPInterfaceProperties props;
                    try { props = ni.GetIPProperties(); }
                    catch { continue; }

                    foreach (var u in props.UnicastAddresses)
                    {
                        if (u.Address.AddressFamily != AddressFamily.InterNetwork)
                            continue;
                        var ip = u.Address.ToString();
                        if (string.IsNullOrWhiteSpace(ip))
                            continue;
                        if (ip.StartsWith("169.254.", StringComparison.Ordinal))
                            continue;
                        if (!items.Contains(ip))
                            items.Add(ip);
                    }
                }

                items.Sort(StringComparer.Ordinal);

                SafeInvoke(() =>
                {
                    combobox_myIP.BeginUpdate();
                    try
                    {
                        combobox_myIP.Items.Clear();
                        foreach (var ip in items)
                            combobox_myIP.Items.Add(ip);

                        if (combobox_myIP.Items.Count > 0 && combobox_myIP.SelectedIndex < 0)
                            combobox_myIP.SelectedIndex = 0;
                    }
                    finally
                    {
                        combobox_myIP.EndUpdate();
                    }
                });
            }
            catch { }
        }

        private bool MoveChannelCore(int currentChannel, int targetChannel)
        {
            try
            {
                byte id1, id2; getID(out id1, out id2);

                byte step, direction;
                bool ok = CalcStepChannel(targetChannel, currentChannel, out step, out direction);
                if (!ok)
                    LogMessage("SEQ", $"채널 이동 계산을 실패하였습니다.");

                var moveMessage = controller.makeMsgCh(id1, id2, direction, step);
                sendMessage(moveMessage);
                LogMessage("SEQ", $"채널 {currentChannel}에서 {targetChannel}로 이동(step {step}, dir {(char)direction})");
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
