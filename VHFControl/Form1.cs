using System;
using System.Drawing;
using System.IO.Ports;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Text.RegularExpressions;
using System.IO; // 추가
using System.Collections.Generic; // 추가
using System.Text; // for Encoding

namespace VHFControl
{
    public partial class Form1 : Form
    {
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
        private CheckBox checkBoxHexSend; // HEX 배열 송신용 체크박스 추가
        private TextBox textBoxID1;
        private TextBox textBoxID2;
        private Label labelID1;
        private Label labelID2;

        const byte STX = 0x02;
        const byte ETX = 0x03;
        const byte FILL = 0x46; // 'F'

        private string logFilePath;
        private long maxFileSize;
        private bool rotateLogs;

        private int messageCounter = 0; // 메시지 일련번호

        private TTSKorean ttsKorean;

        // UDPTrans singleton instance (assigned in ctor)
        private UDPTrans udpTrans;
        // handler reference to avoid duplicate subscriptions
        private Action<string, System.Net.IPEndPoint> onUdpMessageReceivedHandler;

        // in-memory channel list snapshot and lock for thread-safe access
        private List<int> vhfChannelList = new List<int>();
        private readonly object vhfChannelLock = new object();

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
            controller = new VHFControl(vhfSerial, (dir, hex) => AppendToTextBox(dir, hex));
            vhfSerial.Port.DataReceived += SerialPort_DataReceived;

            LoadLogSettings(); // 설정 파일 읽기

            this.Load += (s, e) => {
                RefreshPortList();
                LoadRemoteIPList(); // Remote IP 리스트 로드
            };

            this.FormClosing += (s, e) => SaveRemoteIPList(); // 프로그램 종료 시 Remote IP 리스트 저장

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
                        string payload = msg ?? string.Empty;

                        // optional schedule prefix: <unixMs>|<body>
                        DateTimeOffset? scheduledUtc = null;
                        string body = payload;
                        int idx = payload.IndexOf('|');
                        if (idx > 0 && long.TryParse(payload.Substring(0, idx), out long unixMs))
                        {
                            scheduledUtc = DateTimeOffset.FromUnixTimeMilliseconds(unixMs);
                            body = payload.Substring(idx + 1);
                        }

                        if (body.StartsWith("SEQ|", StringComparison.Ordinal))
                        {
                            var parts = body.Split(new[] { '|' }, 4);
                            if (parts.Length == 4)
                            {
                                string targetChannel = parts[1];
                                string msg1 = string.Empty, msg2 = string.Empty;
                                try { msg1 = Encoding.UTF8.GetString(Convert.FromBase64String(parts[2])); } catch { }
                                try { msg2 = Encoding.UTF8.GetString(Convert.FromBase64String(parts[3])); } catch { }

                                SafeInvoke(() => textBox_recvText.Text = scheduledUtc.HasValue ? $"(예약: {scheduledUtc.Value.ToLocalTime():yyyy-MM-dd HH:mm:ss}) SEQ->{targetChannel}" : $"SEQ->{targetChannel}");

                                if (scheduledUtc.HasValue)
                                {
                                    var delay = scheduledUtc.Value - DateTimeOffset.UtcNow;
                                    if (delay.TotalMilliseconds > 0)
                                        await Task.Delay(delay).ConfigureAwait(false);
                                }

                                int prevChannel = -1;
                                try
                                {
                                    if (checkComport())
                                    {
                                        byte id1, id2; getID(out id1, out id2);
                                        var cur = await controller.WaitForChannelResponseAsync(controller.makeMsgCur(id1, id2), 1000).ConfigureAwait(false);
                                        if (cur.HasValue)
                                            prevChannel = cur.Value;
                                    }
                                }
                                catch { prevChannel = -1; }

                                SafeInvoke(() => textBoxStatus.Text = $"현재 채널: {prevChannel}");
                                LogMessage("SEQ", $"현재 채널: {prevChannel}");

                                // 변경: TTS 음성 출력을 TTSSpeakNow로 대체하여 완료 대기
                                await Task.Delay(1000).ConfigureAwait(false);
                                await TTSSpeakNow(msg1, 1000).ConfigureAwait(false);

                                // change channel: index diff or numeric fallback
                                int parsedTargetChannel = -1; int.TryParse(targetChannel, out parsedTargetChannel);
                                bool channelChanged = false;
                                if (!string.IsNullOrEmpty(targetChannel) && checkComport())
                                {
                                    try
                                    {
                                        int prevIndex = -1;
                                        int targetIndex = -1;

                                        // Access ListView safely on UI thread to find indices
                                        SafeInvoke(() =>
                                        {
                                            for (int i = 0; i < listView_vhfCh.Items.Count; i++)
                                            {
                                                if (prevIndex < 0 && int.TryParse(listView_vhfCh.Items[i].Text, out int ch) && ch == prevChannel) prevIndex = i;
                                                if (targetIndex < 0 && listView_vhfCh.Items[i].Text == targetChannel) targetIndex = i;
                                                if (prevIndex >= 0 && targetIndex >= 0) break;
                                            }
                                        });

                                        if (prevIndex >= 0 && targetIndex >= 0)
                                        {
                                          int diff = targetIndex - prevIndex;
                                          if (diff != 0)
                                          {
                                            byte step = (byte)Math.Abs(diff);
                                            byte dir = (byte)(diff > 0 ? '+' : '-');
                                            byte id1, id2; getID(out id1, out id2);
                                            var chMsg = controller.makeMsgCh(id1, id2, dir, step);
                                            SafeInvoke(() => textBoxStatus.Text = $"채널 변경 전송: {prevChannel} -> {listView_vhfCh.Items[targetIndex].Text} (step {step}, dir {(char)dir})");
                                            LogMessage("SEQ", $"채널 변경 전송: {prevChannel} -> {listView_vhfCh.Items[targetIndex].Text} (step {step}, dir {(char)dir})");
                                            sendMessage(chMsg);
                                            SafeInvoke(() => textBoxStatus.Text = "채널 변경 명령 송신됨");
                                            LogMessage("SEQ", "채널 변경 명령 송신됨");
                                            channelChanged = true;
                                          }
                                          int.TryParse(listView_vhfCh.Items[targetIndex].Text, out parsedTargetChannel);
                                        }
                                        else
                                        {
                                          if (int.TryParse(targetChannel, out int tCh) && prevChannel >= 0 && tCh != prevChannel)
                                          {
                                            int diff = tCh - prevChannel;
                                            byte step = (byte)Math.Abs(diff);
                                            byte dir = (byte)(diff > 0 ? '+' : '-');
                                            byte id1, id2; getID(out id1, out id2);
                                            var chMsg = controller.makeMsgCh(id1, id2, dir, step);
                                            SafeInvoke(() => textBoxStatus.Text = $"채널 변경 전송: {prevChannel} -> {tCh} (step {step}, dir {(char)dir})");
                                            LogMessage("SEQ", $"채널 변경 전송(폴백): {prevChannel} -> {tCh} (step {step}, dir {(char)dir})");
                                            sendMessage(chMsg);
                                            SafeInvoke(() => textBoxStatus.Text = "채널 변경 명령 송신됨(폴백)");
                                            LogMessage("SEQ", "채널 변경 명령 송신됨(폴백)");
                                            channelChanged = true;
                                            parsedTargetChannel = tCh;
                                          }
                                        }
                                    }
                                    catch { }
                                }

                                await Task.Delay(1000).ConfigureAwait(false);
                                // 변경: TTS 음성 출력을 TTSSpeakNow로 대체하여 완료 대기
                                SafeInvoke(() => ttsKorean.Speak(msg2));
                                await TTSSpeakNow(msg2, 1000).ConfigureAwait(false);

                                if (prevChannel >= 0 && parsedTargetChannel >= 0 && checkComport() && prevChannel != parsedTargetChannel && channelChanged)
                                {
                                    try
                                    {
                                        int diffBack = prevChannel - parsedTargetChannel;
                                        byte stepBack = (byte)Math.Abs(diffBack);
                                        byte dirBack = (byte)(diffBack > 0 ? '+' : '-');
                                        SafeInvoke(() => textBoxStatus.Text = $"채널 복원 전송: {parsedTargetChannel} -> {prevChannel} (step {stepBack}, dir {(char)dirBack})");
                                        LogMessage("SEQ", $"채널 복원 전송: {parsedTargetChannel} -> {prevChannel} (step {stepBack}, dir {(char)dirBack})");
                                        byte id1, id2; getID(out id1, out id2);
                                        var restoreMsg = controller.makeMsgCh(id1, id2, dirBack, stepBack);
                                        sendMessage(restoreMsg);
                                        SafeInvoke(() => textBoxStatus.Text = "채널 복원 명령 송신됨");
                                        LogMessage("SEQ", "채널 복원 명령 송신됨");
                                    }
                                    catch (Exception ex)
                                    {
                                        LogMessage("SEQ", "채널 복원 실패: " + ex.Message);
                                    }
                                }
                            }
                        }
                        else
                        {
                            SafeInvoke(() => textBox_recvText.Text = scheduledUtc.HasValue ? $"(예약: {scheduledUtc.Value.ToLocalTime():yyyy-MM-dd HH:mm:ss}) {body}" : body);
                            if (scheduledUtc.HasValue)
                            {
                                var delay = scheduledUtc.Value - DateTimeOffset.UtcNow;
                                if (delay.TotalMilliseconds > 0)
                                    await Task.Delay(delay).ConfigureAwait(false);
                            }
                            await Task.Delay(1000).ConfigureAwait(false);
                            // 변경: TTS 음성 출력을 TTSSpeakNow로 대체하여 완료 대기
                            await TTSSpeakNow(body, 0).ConfigureAwait(false);
                        }
                    }
                    catch
                    {
                        // ignore
                    }
                });
            };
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

            File.AppendAllText(logFilePath, new string('-', 60) + Environment.NewLine);
        }

        // 입력 데이터 텍스트박스에서 엔터키로 전송
        private void textBoxInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                buttonWrite.PerformClick();
                e.SuppressKeyPress = true; // 엔터 입력이 텍스트박스에 줄바꿈으로 들어가지 않게
            }
        }

        private void RefreshPortList()
        {
            comboBoxPort.Items.Clear();
            string[] ports = SerialPort.GetPortNames();
            Array.Sort(ports);
            comboBoxPort.Items.AddRange(ports);
            if (ports.Length > 2)
                comboBoxPort.SelectedIndex = 2;
        }

        private void buttonOpen_Click(object sender, EventArgs e)
        {
            if (vhfSerial.IsOpen)
            {
                MessageBox.Show("이미 포트가 열려 있습니다.");
                textBoxStatus.Text = "이미 포트가 열려 있습니다.";
                return;
            }
            if (comboBoxPort.SelectedItem == null)
            {
                MessageBox.Show("COM 포트를 선택하세요.");
                textBoxStatus.Text = "COM 포트를 선택하세요.";
                return;
            }
            if (comboBoxBaud.SelectedItem == null)
            {
                MessageBox.Show("Baudrate를 선택하세요.");
                textBoxStatus.Text = "Baudrate를 선택하세요.";
                return;
            }

            vhfSerial.InitSerialPort(comboBoxPort.SelectedItem.ToString(), int.Parse(comboBoxBaud.SelectedItem.ToString()));

            try
            {
                vhfSerial.Open();
                MessageBox.Show("포트가 열렸습니다.");
                textBoxStatus.Text = $"포트 {vhfSerial.Port.PortName} opened, Baudrate: {vhfSerial.Port.BaudRate}";
            }
            catch (Exception ex)
            {
                MessageBox.Show("포트 열기 실패: " + ex.Message);
                textBoxStatus.Text = "포트 열기 실패: " + ex.Message;
            }
        }

        // strPortName : COM1, COM2, ...
        // nBaudRate : 4800, 9600, 38400, 115200
        // replaced by VHFSerial.InitSerialPort

        private void buttonClose_Click(object sender, EventArgs e)
        {
            if (vhfSerial.IsOpen)
            {
                vhfSerial.Close();
                MessageBox.Show("포트가 닫혔습니다.");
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
                if (rotateLogs && File.Exists(logFilePath) && new FileInfo(logFilePath).Length > maxFileSize)
                {
                    File.Move(logFilePath, logFilePath + ".bak");
                }

                string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{prefix}] {message}";
                File.AppendAllText(logFilePath, logEntry + Environment.NewLine);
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

                foreach (ListViewItem item in listView_remoteIP.Items)
                {
                    item.ForeColor = SystemColors.ControlText;
                    try
                    {
                        if (item.SubItems.Count > 1)
                            item.SubItems[1].Text = string.Empty;
                    }
                    catch { }
                }

                string payloadToSend;
                // If change-channel sequence checkbox is checked, send SEQ payload with base64 messages and target channel
                if (checkBoxChangeCh != null && checkBoxChangeCh.Checked && listView_vhfCh.FocusedItem != null)
                {
                    string targetChannel = listView_vhfCh.FocusedItem.Text;
                    string b64_1 = Convert.ToBase64String(Encoding.UTF8.GetBytes(koreanText));
                    string b64_2 = Convert.ToBase64String(Encoding.UTF8.GetBytes(koreanText2 ?? string.Empty));
                    string seqBody = $"SEQ|{targetChannel}|{b64_1}|{b64_2}";

                    if (checkBoxScheduleEnable != null && checkBoxScheduleEnable.Checked && dateTimePickerSchedule != null)
                    {
                        DateTime scheduledLocal = dateTimePickerSchedule.Value;
                        DateTimeOffset dto = new DateTimeOffset(scheduledLocal.ToUniversalTime());
                        long unixMs = dto.ToUnixTimeMilliseconds();
                        payloadToSend = unixMs + "|" + seqBody;
                        AppendToTextBox("송신", $"(예약 SEQ: {scheduledLocal:yyyy-MM-dd HH:mm:ss}) {seqBody}");
                    }
                    else
                    {
                        payloadToSend = seqBody;
                        AppendToTextBox("송신", seqBody);
                    }

                    // Execute sequence locally as well (do not block UI)
                    try
                    {
                        string localMsg1 = string.Empty;
                        string localMsg2 = string.Empty;
                        try { localMsg1 = Encoding.UTF8.GetString(Convert.FromBase64String(b64_1)); } catch { localMsg1 = string.Empty; }
                        try { localMsg2 = Encoding.UTF8.GetString(Convert.FromBase64String(b64_2)); } catch { localMsg2 = string.Empty; }

                        DateTimeOffset? scheduledUtc = null;
                        if (checkBoxScheduleEnable != null && checkBoxScheduleEnable.Checked && dateTimePickerSchedule != null)
                        {
                            scheduledUtc = new DateTimeOffset(dateTimePickerSchedule.Value.ToUniversalTime());
                        }

                        Task.Run(() => ExecuteSeqAsync(targetChannel, localMsg1, localMsg2, scheduledUtc));
                    }
                    catch { }
                }
                else
                {
                    if (checkBoxScheduleEnable != null && checkBoxScheduleEnable.Checked && dateTimePickerSchedule != null)
                    {
                        DateTime scheduledLocal = dateTimePickerSchedule.Value;
                        DateTimeOffset dto = new DateTimeOffset(scheduledLocal.ToUniversalTime());
                        long unixMs = dto.ToUnixTimeMilliseconds();
                        payloadToSend = unixMs + "|" + koreanText;
                        AppendToTextBox("송신", $"(예약: {scheduledLocal:yyyy-MM-dd HH:mm:ss}) {koreanText}");
                    }
                    else
                    {
                        payloadToSend = koreanText;
                        AppendToTextBox("송신", koreanText);
                    }
                }

                var results = await udpTrans.SendDataWithAckAsync(payloadToSend);

                int successCount = 0;
                foreach (ListViewItem item in listView_remoteIP.Items)
                {
                    string key = item.Text.Trim();
                    if (results.TryGetValue(key, out bool acked))
                    {
                        item.ForeColor = acked ? Color.Green : Color.Red;
                        try
                        {
                            if (item.SubItems.Count > 1)
                                item.SubItems[1].Text = acked ? "ACK" : "NOACK";
                            else
                                item.SubItems.Add(acked ? "ACK" : "NOACK");
                        }
                        catch { }

                        if (acked) successCount++;
                    }
                    else
                    {
                        item.ForeColor = Color.Gray;
                        try
                        {
                            if (item.SubItems.Count > 1)
                                item.SubItems[1].Text = "N/A";
                            else
                                item.SubItems.Add("N/A");
                        }
                        catch { }
                    }
                }

                if (results.Count > 0 && successCount == results.Count)
                {
                    //MessageBox.Show("데이터 전송 및 모든 대상에서 ACK 수신 성공", "성공", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    textBoxStatus.Text = $"전송 완료: {successCount}/{results.Count} ACK";
                }
                else
                {
                    //MessageBox.Show($"데이터 전송 완료 (ACK: {successCount}/{(results.Count==0?listView_remoteIP.Items.Count:results.Count)})", "완료", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    textBoxStatus.Text = $"전송 완료: {successCount}/{(results.Count==0?listView_remoteIP.Items.Count:results.Count)} ACK";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"전송 오류: {ex.Message}", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void sendMessage(byte[] msg)
        {
            controller.sendMessage(msg);
            // 로그 기록은 AppendToTextBox에 의해 수행되므로 추가 로그는 선택적으로 유지
            LogMessage("송신", BitConverter.ToString(msg).Replace("-", " "));
        }

        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            int bytesToRead = vhfSerial.Port.BytesToRead;
            byte[] buffer = new byte[bytesToRead];
            vhfSerial.Read(buffer, 0, bytesToRead);

            this.Invoke((MethodInvoker)delegate
            {
                ProcessReceivedData(buffer);
            });
            // also forward to controller for parsing pending channel responses
            try { controller.OnDataReceived(buffer); } catch { }
        }

        private void ProcessReceivedData(byte[] buffer)
        {
            string hexString = string.Join(" ", Array.ConvertAll(buffer, b => b.ToString("X2"))); // '0x' 제거
            AppendToTextBox("수신", hexString);

            // 로그 기록
            LogMessage("수신", hexString);

            // Look for 'N' (0x4E) in the raw buffer and parse following ASCII digits as channel number.
            if (channelResponseTcs != null && !channelResponseTcs.Task.IsCompleted)
            {
                try
                {
                    for (int idx = 0; idx < buffer.Length; idx++)
                    {
                        if (buffer[idx] == 0x4E) // 'N'
                        {
                            // collect up to 3 ASCII digit bytes following 'N'
                            int j = idx + 1;
                            var sb = new System.Text.StringBuilder();
                            while (j < buffer.Length && sb.Length < 3)
                            {
                                byte b = buffer[j];
                                if (b >= 0x30 && b <= 0x39) // '0'..'9'
                                {
                                    sb.Append((char)b);
                                    j++;
                                }
                                else
                                {
                                    break;
                                }
                            }

                            if (sb.Length >= 1) // expect at least 2 digits, typically 3
                            {
                                if (int.TryParse(sb.ToString(), out int ch))
                                {
                                    channelResponseTcs.TrySetResult(ch);
                                    break;
                                }
                            }
                        }
                    }
                }
                catch
                {
                    // ignore parsing exceptions
                }
            }
        }

        private void buttonPowerOn_Click(object sender, EventArgs e)
        {
            if (!checkComport())
                return;

            byte id1, id2;
            getID(out id1, out id2);

            byte[] msg = controller.makeMsgPowerOn(id1, id2);
            sendMessage(msg);
        }

        private void getID(out byte id1, out byte id2)
        {
            // 사용자 입력값(ID1, ID2)
            id1 = 0x30;
            id2 = 0x31;
            if (!string.IsNullOrWhiteSpace(textBoxID1.Text))
            {
                id1 = Convert.ToByte(textBoxID1.Text, 16);
            }
            if (!string.IsNullOrWhiteSpace(textBoxID2.Text))
            {
                id2 = Convert.ToByte(textBoxID2.Text, 16);
            }
        }

        private bool checkComport()
        {
            if (!vhfSerial.IsOpen)
            {
                MessageBox.Show("시리얼 포트가 열려있지 않습니다.");
                textBoxStatus.Text = "시리얼 포트가 열려 있지 않습니다.";
                return false;
            }

            return true;
        }

        private static byte[] makeMsgPowerOn(byte id1, byte id2)
        {
            int i = 0;
            byte[] msg = new byte[13];

            msg[i++] = STX;
            msg[i++] = FILL;    // 'F'
            msg[i++] = FILL;    // 'F'
            msg[i++] = id1;
            msg[i++] = id2;
            msg[i++] = 0x43; // PAR1, 'C'
            msg[i++] = 0x4E; // PAR2, 'N'
            msg[i++] = 0x3F; // SAT,  '?'
            msg[i++] = makeChecksum(msg, i);
            msg[i++] = ETX;
            msg[i++] = 0x7D;    // Playload1
            msg[i++] = 0x03;    // Playload2
            msg[i++] = 0x00;    // Playload3

            return msg;
        }

        private static byte[] makeMsgCall(byte id1, byte id2)
        {
            int i = 0;
            byte[] msg = new byte[14];

            msg[i++] = STX;
            msg[i++] = FILL;    // 'F'
            msg[i++] = FILL;    // 'F'
            msg[i++] = id1;
            msg[i++] = id2;
            msg[i++] = 0x43; // PAR1, 'C'
            msg[i++] = 0x4E; // PAR2, 'N'
            msg[i++] = FILL;    // 'F'
            msg[i++] = FILL;    // 'F'
            msg[i++] = 0x18;	//makeChecksum(msg, i);
            msg[i++] = ETX;
            msg[i++] = 0x25;    // Playload1
            msg[i++] = 0x03;    // Playload2
            msg[i++] = 0x00;    // Playload3

            return msg;
        }

        private static byte[] makeMsgCh(byte id1, byte id2, byte dir, byte step)
        {
            int i = 0;
            byte[] msg = new byte[17];

            msg[i++] = STX;
            msg[i++] = FILL;    // 'F'
            msg[i++] = FILL;    // 'F'
            msg[i++] = id1;
            msg[i++] = id2;
            msg[i++] = 0x4D; // CMD1, 'M'
            msg[i++] = 0x43; // CMD2, 'C'
            msg[i++] = dir;  // CTR
            msg[i++] = 0x4E; // PARM, 'N'
            msg[i++] = (byte)(0x30 + (step / 100) % 10); // CH1
            msg[i++] = (byte)(0x30 + (step / 10) % 10); // CH2
            msg[i++] = (byte)(0x30 + (step) % 10);      // CH3

            msg[i++] = makeChecksum(msg, i);
            msg[i++] = ETX;

            msg[i++] = 0x11;    // Playload1
            msg[i++] = 0x03;    // Playload2
            msg[i++] = 0x00;    // Playload3

            return msg;
        }

        private static byte[] makeMsgCur(byte id1, byte id2)
        {
            int i = 0;
            byte[] msg = new byte[13];

            msg[i++] = STX;
            msg[i++] = FILL;    // 'F'(0x46)
            msg[i++] = FILL;    // 'F'(0x46)
            msg[i++] = id1;
            msg[i++] = id2;
            msg[i++] = 0x53; // CMD1, 'S'
            msg[i++] = 0x54; // CMD2, 'T'
            msg[i++] = 0x3F; // CTR,  '?'

            msg[i++] = makeChecksum(msg, i);
            msg[i++] = ETX;

            msg[i++] = 0xA9;    // Playload1
            msg[i++] = 0x03;    // Playload2
            msg[i++] = 0x00;    // Playload3

            return msg;
        }

        private static byte makeChecksum(byte[] msg, int nSize)
        {
            UInt32 sum = 0;
            for (int i = 1; i < nSize; i++) sum += msg[i];
            return (byte)(sum & 0xFF);
        }

        private void buttonCall_Click(object sender, EventArgs e)
        {
            if (!checkComport())
                return;

            byte id1, id2;
            getID(out id1, out id2);

            byte[] msg = controller.makeMsgCall(id1, id2);
            sendMessage(msg);

        }

        private void buttonCh_Click(object sender, EventArgs e)
        {
            if (!checkComport())
                return;

            byte id1, id2;
            getID(out id1, out id2);

            byte[] msg = controller.makeMsgCh(id1, id2, (byte)'+', 1);
            sendMessage(msg);

        }

        private void LoadChannelList()
        {
            try
            {
                string filePath = "vhf_ch.ini";
                if (File.Exists(filePath))
                {
                    var channels = File.ReadAllLines(filePath);
                    var list = new List<int>();
                    foreach (var channel in channels)
                    {
                        if (int.TryParse(channel, out int ch)) list.Add(ch);
                    }
                    // replace in-memory snapshot and update UI
                    lock (vhfChannelLock)
                    {
                        vhfChannelList = list;
                    }
                    SafeInvoke(() =>
                    {
                        listView_vhfCh.Items.Clear();
                        foreach (var ch in list)
                            listView_vhfCh.Items.Add(new ListViewItem(ch.ToString()) { Checked = false });
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("채널 리스트 로드 중 오류 발생: " + ex.Message);
            }
        }

        private void SaveChannelList()
        {
            try
            {
                string filePath = "vhf_ch.ini";
                List<string> channels;
                lock (vhfChannelLock)
                {
                    channels = new List<string>(vhfChannelList.Count);
                    foreach (var ch in vhfChannelList) channels.Add(ch.ToString());
                }
                File.WriteAllLines(filePath, channels);
            }
            catch (Exception ex)
            {
                MessageBox.Show("채널 리스트 저장 중 오류 발생: " + ex.Message);
            }
        }

        // Return a thread-safe snapshot copy of channel list
        private List<int> GetVhfChannelSnapshot()
        {
            lock (vhfChannelLock)
            {
                return new List<int>(vhfChannelList);
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            comboBoxBaud.SelectedIndex = 0;
            LoadChannelList(); // 채널 리스트 로드
        }

        private async Task<int?> WaitForChannelResponseAsync(byte[] message, int timeoutMs = 800)
        {
            if (!checkComport())
                return null;

            channelResponseTcs = new TaskCompletionSource<int?>();

            // 송신 메시지 전송
            sendMessage(message);

            var delayTask = Task.Delay(timeoutMs);
            var completed = await Task.WhenAny(channelResponseTcs.Task, delayTask).ConfigureAwait(false);
            if (completed == delayTask)
            {
                // timeout
                channelResponseTcs = null;
                return null;
            }

            var result = await channelResponseTcs.Task.ConfigureAwait(false);
            channelResponseTcs = null;
            return result;
        }

        private async void buttonTest_Click(object sender, EventArgs e)
        {
            if (!checkComport())
                return;

            // 포커스된 채널 확인
            var focusedItem = listView_vhfCh.FocusedItem;
            if (focusedItem == null)
            {
                MessageBox.Show("이동할 채널을 선택하세요.");
                return;
            }

            // target channel numeric
            int targetChannel = int.Parse(focusedItem.Text);

            // 현재 채널 가져오기
            var currentChannel = await WaitForChannelResponseAsync(makeMsgCur(0x30, 0x31), 1000).ConfigureAwait(false);
            if (!currentChannel.HasValue)
            {
                MessageBox.Show("현재 채널 응답을 받지 못했습니다.");
                return;
            }

            byte step, direction;
            bool flowControl = CalcStepChannel(targetChannel, currentChannel, out step, out direction);
            if (!flowControl)
            {
                SafeInvoke(() => MessageBox.Show("이동 채널을 계산하지 못합니다."));
                return;
            }

            // 채널 이동 메시지 전송
            byte id1, id2; getID(out id1, out id2);
            var moveMessage = makeMsgCh(id1, id2, direction, step);
            sendMessage(moveMessage);

            SafeInvoke(() => MessageBox.Show($"채널 {currentChannel.Value}에서 {focusedItem.Text}로 이동했습니다."));
        }

        private bool CalcStepChannel(int? targetChannel, int? currentChannel, out byte step, out byte direction)
        {
            int targetIndex = -1;
            int currentIndex = -1;

            var snapshot = GetVhfChannelSnapshot();
            for (int i = 0; i < snapshot.Count; i++)
            {
                if (snapshot[i] == targetChannel)
                {
                    targetIndex = i;
                    break;
                }
            }
            for (int i = 0; i < snapshot.Count; i++)
            {
                if (snapshot[i] == currentChannel)
                {
                    currentIndex = i;
                    break;
                }
            }

            if (currentIndex == -1)
            {
                SafeInvoke(() => MessageBox.Show("현재 채널이 리스트에 없습니다."));
                step = 0;
                direction = 0;
                return false;
            }

            // 이동 횟수(step) 계산
            int stepDifference = targetIndex - currentIndex;
            step = (byte)Math.Abs(stepDifference);
            direction = (byte)(stepDifference > 0 ? '+' : '-' );
            return true;
        }

        private void InitializeFormAndControls()
        {
            // ... 기존 코드 ...

            // 채널 검색 결과 ListView
            listView_vhfCh = new ListView
            {
                Location = new Point(20, 600),
                Size = new Size(400, 200),
                View = View.Details,
                CheckBoxes = true // 체크박스 활성화
            };
            listView_vhfCh.Columns.Add("채널 번호", 100, HorizontalAlignment.Left);
            this.Controls.Add(listView_vhfCh);

            // ... 기존 코드 ...
        }

        private async void button_search_Click(object sender, EventArgs e)
        {
            if (!checkComport())
                return;

            // Clear existing items
            SafeInvoke(() => listView_vhfCh.Items.Clear());

            // prepare new discovered list
            var discovered = new List<int>();

            byte id1 = 0x30; // per user request
            byte id2 = 0x31;
            byte dir = 0x2B; // '+'
            byte step = 1;

            // 1) ask current channel
            var startCh = await controller.WaitForChannelResponseAsync(controller.makeMsgCur(id1, id2), 1000);
            if (!startCh.HasValue)
            {
                MessageBox.Show("현재 채널 응답을 받지 못했습니다.");
                return;
            }

            discovered.Add(startCh.Value);
            SafeInvoke(() => listView_vhfCh.Items.Add(new ListViewItem(startCh.Value.ToString())));

            int consecutiveMisses = 0;
            const int maxMisses = 5;
            const int maxSteps = 300; // safety cap

            for (int i = 0; i < maxSteps; i++)
            {
                // send next channel command
                var ch = await controller.WaitForChannelResponseAsync(controller.makeMsgCh(id1, id2, dir, step), 800);
                if (!ch.HasValue)
                {
                    consecutiveMisses++;
                    if (consecutiveMisses >= maxMisses)
                        break;
                    else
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
                    // if we've looped back to an already discovered channel, stop
                    if (ch.Value == startCh.Value)
                        break;
                }
            }

            // update in-memory snapshot and persist
            lock (vhfChannelLock)
            {
                vhfChannelList = new List<int>(discovered);
            }
            SaveChannelList(); // 채널 리스트 저장
            SafeInvoke(() => textBoxStatus.Text = $"채널 검색 완료. {discovered.Count} 채널 발견");
        }

        private byte[] ParseHexInput(string input)
        {
            string[] parts = input.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            byte[] bytes = new byte[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                    part = part.Substring(2);
                bytes[i] = Convert.ToByte(part, 16);
            }
            return bytes;
        }

        private void button_addRemoteIP_Click(object sender, EventArgs e)
        {
            string input = textBox_remoteIP.Text.Trim();

            // Validate input format
            if (string.IsNullOrWhiteSpace(input) || !input.Contains(":"))
            {
                MessageBox.Show("올바른 형식의 IP:포트를 입력하세요.", "입력 오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string[] parts = input.Split(':');
            if (parts.Length != 2 || !System.Net.IPAddress.TryParse(parts[0], out _) || !int.TryParse(parts[1], out int port) || port < 1 || port > 65535)
            {
                MessageBox.Show("올바른 형식의 IP:포트를 입력하세요.", "입력 오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Add to listView_remoteIP
            var item = new ListViewItem(input);
            listView_remoteIP.Items.Add(item);
        }

        private void button_delRemoteIP_Click(object sender, EventArgs e)
        {
            // Check if any item is selected
            if (listView_remoteIP.SelectedItems.Count == 0)
            {
                MessageBox.Show("삭제할 항목을 선택하세요.", "선택 오류", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Remove selected items
            foreach (ListViewItem item in listView_remoteIP.SelectedItems)
            {
                listView_remoteIP.Items.Remove(item);
            }
        }

        private void button_openMyIP_Click(object sender, EventArgs e)
        {
            string input = textBox_myIP.Text.Trim();

            // Validate input format
            if (string.IsNullOrWhiteSpace(input) || !input.Contains(":"))
            {
                MessageBox.Show("올바른 형식의 IP:포트를 입력하세요.", "입력 오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string[] parts = input.Split(':');
            if (parts.Length != 2 || !System.Net.IPAddress.TryParse(parts[0], out var ipAddress) || !int.TryParse(parts[1], out int port) || port < 1 || port > 65535)
            {
                MessageBox.Show("올바른 형식의 IP:포트를 입력하세요.", "입력 오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                // use singleton instance
                udpTrans = UDPTrans.Instance;
                udpTrans.SetTimeout(3000);

                // avoid duplicate subscription
                try { udpTrans.OnMessageReceived -= onUdpMessageReceivedHandler; } catch { }
                udpTrans.OnMessageReceived += onUdpMessageReceivedHandler;

                // start listener (singleton) if not already listening
                if (!udpTrans.IsListening)
                {
                    Task.Run(() => udpTrans.StartListeningAsync(port)); // Start listening asynchronously
                    MessageBox.Show($"UDP 포트 {port}이(가) 열렸습니다.", "성공", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show($"이미 리스너가 실행 중입니다.", "정보", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"UDP 포트 열기 실패: {ex.Message}", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Execute SEQ locally: wait for optional schedule, speak msg1 on current channel,
        /// change device channel to target, speak msg2, then restore original channel.
        /// </summary>
        private async Task ExecuteSeqAsync(string targetChannel, string msg1, string msg2, DateTimeOffset? scheduledUtc)
        {
            try
            {
                if (scheduledUtc.HasValue)
                {
                    var now = DateTimeOffset.UtcNow;
                    var delay = scheduledUtc.Value - now;
                    if (delay.TotalMilliseconds > 0)
                        await Task.Delay(delay).ConfigureAwait(false);
                }

                int prevChannel = -1;
                try
                {
                    if (checkComport())
                    {
                        byte id1, id2; getID(out id1, out id2);
                        var cur = await WaitForChannelResponseAsync(makeMsgCur(id1, id2), 1000);
                        if (!cur.HasValue)
                        {
                            try { this.Invoke((MethodInvoker)(() => textBoxStatus.Text = "현재 채널 응답을 받지 못했습니다.")); } catch { }
                            LogMessage("SEQ", "현재 채널 응답을 받지 못함");
                            return;
                        }
                        if (cur.HasValue) prevChannel = cur.Value;
                    }
                }
                catch { prevChannel = -1; }

                // report current channel
                try { this.Invoke((MethodInvoker)(() => textBoxStatus.Text = $"현재 채널: {prevChannel}")); } catch { }
                LogMessage("SEQ", $"현재 채널: {prevChannel}");

                await Task.Delay(1000);
                await TTSSpeakNow(msg1, 1000).ConfigureAwait(false);

                byte step = 0;
                byte dir = 0;

                // change to target channel using in-memory snapshot (vhfChannelList)
                int parsedTargetChannel = -1;
                int.TryParse(targetChannel, out parsedTargetChannel);
                bool channelChanged = false;
                if (!string.IsNullOrEmpty(targetChannel) && checkComport())
                {
                    try
                    {
                        var snapshot = GetVhfChannelSnapshot();
                        int prevIndex = -1;
                        int targetIndex = -1;

                        for (int i = 0; i < snapshot.Count; i++)
                        {
                            if (prevIndex < 0 && snapshot[i] == prevChannel) prevIndex = i;
                            if (targetIndex < 0 && snapshot[i].ToString() == targetChannel) targetIndex = i;
                            if (prevIndex >= 0 && targetIndex >= 0) break;
                        }

                        if (prevIndex >= 0 && targetIndex >= 0)
                        {
                          int diff = targetIndex - prevIndex;
                          if (diff != 0)
                          {
                            bool flowControl = CalcStepChannel(int.Parse(targetChannel), prevChannel, out step, out dir);
                            byte id1, id2; getID(out id1, out id2);
                            var chMsg = makeMsgCh(id1, id2, dir, step);
                            // log and status before sending
                            SafeInvoke(() => textBoxStatus.Text = $"채널 변경 전송: {prevChannel} -> {snapshot[targetIndex]} (step {step}, dir {(char)dir})");
                            LogMessage("SEQ", $"채널 변경 전송: {prevChannel} -> {snapshot[targetIndex]} (step {step}, dir {(char)dir})");
                            sendMessage(chMsg);
                            SafeInvoke(() => textBoxStatus.Text = "채널 변경 명령 송신됨");
                            LogMessage("SEQ", "채널 변경 명령 송신됨");
                            channelChanged = true;
                          }
                          parsedTargetChannel = snapshot[targetIndex];
                        }
                        else
                        {
                          LogMessage("SEQ", $"->채널 변경할 수 없습니다. 수신된 채널이 등록되지 않았습니다.: {prevChannel} -> {targetChannel}");
                          return;
                        }
                    }
                    catch { }
                }

                await Task.Delay(1000);
                await TTSSpeakNow(msg2, 1000).ConfigureAwait(false);

                // restore
                if (prevChannel >= 0 && parsedTargetChannel >= 0 && checkComport() && prevChannel != parsedTargetChannel && channelChanged)
                {
                    try
                    {
                        byte dirBack = (byte)(dir=='+' ? '-' : '+') ;
                        SafeInvoke(() => textBoxStatus.Text = $"채널 복원 전송: {parsedTargetChannel} -> {prevChannel} (step {step}, dir {(char)dirBack})");
                        LogMessage("SEQ", $"채널 복원 전송: {parsedTargetChannel} -> {prevChannel} (step {step}, dir {(char)dirBack})");
                        byte id1, id2; getID(out id1, out id2);
                        var restoreMsg = makeMsgCh(id1, id2, dirBack, step);
                        sendMessage(restoreMsg);
                        SafeInvoke(() => textBoxStatus.Text = "채널 복원 명령 송신됨");
                        LogMessage("SEQ", "채널 복원 명령 송신됨");
                    }
                    catch (Exception ex)
                    {
                        LogMessage("SEQ", "채널 복원 실패: " + ex.Message);
                    }
                }
            }
            catch
            {
                // ignore
            }
        }

        // Centralized synchronous entry that speaks text and waits for completion, then optional post-delay
        private async Task TTSSpeakNow(string text, int postDelayMs = 1000)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            // update status and log
            LogMessage("TTS", text);
            SafeInvoke(() => textBoxStatus.Text = "TTS: '" + (text.Length > 40 ? text.Substring(0, 40) + "..." : text) + "'");

            try
            {
                // Ensure SpeakAsync is called on the UI thread if needed because SpeechSynthesizer can require it
                if (this.IsHandleCreated && this.InvokeRequired)
                {
                    Task speakTask = null;
                    var ev = new System.Threading.ManualResetEventSlim(false);
                    this.BeginInvoke((MethodInvoker)delegate
                    {
                        try { speakTask = ttsKorean.SpeakAsync(text); }
                        catch { }
                        finally { ev.Set(); }
                    });
                    ev.Wait();
                    if (speakTask != null) await speakTask.ConfigureAwait(false);
                }
                else
                {
                    var t = ttsKorean.SpeakAsync(text);
                    await t.ConfigureAwait(false);
                }
            }
            catch
            {
                // ignore
            }

            // post delay
            if (postDelayMs > 0)
                await Task.Delay(postDelayMs).ConfigureAwait(false);

            SafeInvoke(() => textBoxStatus.Text = string.Empty);
        }

        // Helper to perform UI actions safely from background threads
        private void SafeInvoke(Action action)
        {
            if (action == null) return;
            try
            {
                if (this.IsHandleCreated && this.InvokeRequired)
                {
                    this.BeginInvoke((MethodInvoker)delegate
                    {
                        try { action(); } catch { }
                    });
                }
                else
                {
                    action();
                }
            }
            catch
            {
                // ignore invocation errors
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
                setPTTOnOff(!getPTTOnOff());
                string dtrStatus = getPTTOnOff() ? "ON" : "OFF";

                MessageBox.Show($"DTR: {dtrStatus}", "GPIO 상태", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"GPIO 제어 중 오류 발생: {ex.Message}", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void setPTTOnOff(bool bRx)
        {
            // Toggle DTR (Data Terminal Ready)
            vhfSerial.setPTTOnOff(bRx);
        }

        private bool getPTTOnOff()
        {
            return vhfSerial.getPTTOnOff();
        }

        private void buttonBroadcast_Click(object sender, EventArgs e)
        {

        }
    }
}
