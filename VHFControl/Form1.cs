using System;
using System.Drawing;
using System.IO.Ports;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Text.RegularExpressions;

namespace VHFControl
{
    public partial class Form1 : Form
    {
        private SerialPort serialPort;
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

        public Form1()
        {
            base.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            //InitializeFormAndControls();
            InitializeComponent();

            serialPort = new SerialPort();
            serialPort.DataReceived += SerialPort_DataReceived;

            this.Load += (s, e) => RefreshPortList();
        }

        private void InitializeFormAndControls()
        {
            this.Text = "Serial HEX 통신";
            this.Size = new Size(1200, 800); // 폼 크기 확장
            this.StartPosition = FormStartPosition.CenterScreen;

            // 포트 라벨
            labelPort = new Label
            {
                Text = "COM Port",
                Location = new Point(20, 40),
                Size = new Size(70, 20)
            };
            this.Controls.Add(labelPort);

            // 포트 콤보박스
            comboBoxPort = new ComboBox
            {
                Location = new Point(90, 37),
                Size = new Size(100, 24),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            this.Controls.Add(comboBoxPort);

            // 속도 라벨
            labelBaud = new Label
            {
                Text = "Baudrate",
                Location = new Point(210, 40),
                Size = new Size(70, 20)
            };
            this.Controls.Add(labelBaud);

            // 속도 콤보박스
            comboBoxBaud = new ComboBox
            {
                Location = new Point(280, 37),
                Size = new Size(100, 24),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            comboBoxBaud.Items.AddRange(new object[] { "4800", "9600", "38400", "115200" });
            comboBoxBaud.SelectedIndex = 0;
            this.Controls.Add(comboBoxBaud);

            // Open 버튼 ("열기")
            buttonOpen = new Button
            {
                Text = "열기",
                Location = new Point(400, 35),
                Size = new Size(80, 28)
            };
            buttonOpen.Click += buttonOpen_Click;
            this.Controls.Add(buttonOpen);

            // Close 버튼 ("닫기")
            buttonClose = new Button
            {
                Text = "닫기",
                Location = new Point(490, 35),
                Size = new Size(80, 28)
            };
            buttonClose.Click += buttonClose_Click;
            this.Controls.Add(buttonClose);

            // 상태 표시 TextBox (Open, Close 버튼 옆에 배치)
            textBoxStatus = new TextBox
            {
                Location = new Point(580, 35),
                Size = new Size(370, 28),
                ReadOnly = true,
                Font = new Font("Consolas", 10),
                ForeColor = Color.Blue
            };
            this.Controls.Add(textBoxStatus);

            // 수신값 라벨
            labelReceived = new Label
            {
                Text = "수신값 (HEX)",
                Location = new Point(20, 80),
                Size = new Size(120, 20)
            };
            this.Controls.Add(labelReceived);

            // 송신값 라벨
            labelSent = new Label
            {
                Text = "송신값 (HEX)",
                Location = new Point(460, 80),
                Size = new Size(120, 20)
            };
            this.Controls.Add(labelSent);

            // 수신값 TextBox
            textBoxReceived = new TextBox
            {
                Location = new Point(20, 105),
                Size = new Size(400, 380),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Consolas", 10)
            };
            this.Controls.Add(textBoxReceived);

            // 송신값 TextBox
            textBoxSent = new TextBox
            {
                Location = new Point(460, 105),
                Size = new Size(400, 380),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Consolas", 10)
            };
            this.Controls.Add(textBoxSent);

            // 입력 라벨 ("입력 데이터")
            labelInput = new Label
            {
                Text = "입력 데이터",
                Location = new Point(20, 500),
                Size = new Size(80, 20),
                Font = new Font("Consolas", 10)
            };
            this.Controls.Add(labelInput);

            // 입력 TextBox
            textBoxInput = new TextBox
            {
                Location = new Point(100, 495),
                Size = new Size(640, 30),
                Font = new Font("Consolas", 10)
            };
            textBoxInput.KeyDown += textBoxInput_KeyDown;
            this.Controls.Add(textBoxInput);

            // Write 버튼 ("입력")
            buttonWrite = new Button
            {
                Text = "입력",
                Location = new Point(760, 495),
                Size = new Size(100, 30),
                Font = new Font("Consolas", 10)
            };
            buttonWrite.Click += buttonWrite_Click;
            this.Controls.Add(buttonWrite);

            // 송신방식 라벨
            Label labelHexSend = new Label
            {
                Text = "송신 방식:",
                Location = new Point(20, 535),
                Size = new Size(80, 24),
                Font = new Font("Consolas", 10)
            };
            this.Controls.Add(labelHexSend);

            // HEX 송신 체크박스
            checkBoxHexSend = new CheckBox
            {
                Text = "HEX 배열로 송신",
                Location = new Point(100, 535),
                Size = new Size(140, 24),
                Font = new Font("Consolas", 10)
            };
            this.Controls.Add(checkBoxHexSend);

            // PowerOn 버튼 (입력 텍스트박스 아래쪽에 위치)
            buttonPowerOn = new Button
            {
                Text = "PowerOn",
                Location = new Point(760, 535),
                Size = new Size(190, 30),
                Font = new Font("Consolas", 10)
            };
            buttonPowerOn.Click += buttonPowerOn_Click;
            this.Controls.Add(buttonPowerOn);

            // ID1 라벨
            labelID1 = new Label
            {
                Text = "ID1(HEX)",
                Location = new Point(600, 580), // PowerOn 버튼 아래쪽에 위치
                Size = new Size(50, 30),
                Font = new Font("Consolas", 10)
            };
            this.Controls.Add(labelID1);

            // ID1 텍스트박스
            textBoxID1 = new TextBox
            {
                Location = new Point(660, 580),
                Size = new Size(40, 30),
                Font = new Font("Consolas", 10)
            };
            this.Controls.Add(textBoxID1);

            // ID2 라벨
            labelID2 = new Label
            {
                Text = "ID2(HEX)",
                Location = new Point(710, 580),
                Size = new Size(50, 30),
                Font = new Font("Consolas", 10)
            };
            this.Controls.Add(labelID2);

            // ID2 텍스트박스
            textBoxID2 = new TextBox
            {
                Location = new Point(770, 580),
                Size = new Size(40, 30),
                Font = new Font("Consolas", 10)
            };
            this.Controls.Add(textBoxID2);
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
            if (ports.Length > 0)
                comboBoxPort.SelectedIndex = 2;
        }

        private void buttonOpen_Click(object sender, EventArgs e)
        {
            if (serialPort.IsOpen)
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

            serialPort.PortName = comboBoxPort.SelectedItem.ToString();
            serialPort.BaudRate = int.Parse(comboBoxBaud.SelectedItem.ToString());
            serialPort.Parity = Parity.None;
            serialPort.DataBits = 8;
            serialPort.StopBits = StopBits.One;
            try
            {
                serialPort.Open();
                MessageBox.Show("포트가 열렸습니다.");
                textBoxStatus.Text = $"포트 {serialPort.PortName} opened, Baudrate: {serialPort.BaudRate}";
            }
            catch (Exception ex)
            {
                MessageBox.Show("포트 열기 실패: " + ex.Message);
                textBoxStatus.Text = "포트 열기 실패: " + ex.Message;
            }
        }

        private void buttonClose_Click(object sender, EventArgs e)
        {
            if (serialPort.IsOpen)
            {
                serialPort.Close();
                MessageBox.Show("포트가 닫혔습니다.");
                textBoxStatus.Text = "포트가 닫혔습니다.";
            }
            else
            {
                textBoxStatus.Text = "포트가 이미 닫혀 있습니다.";
            }
        }

        private void buttonWrite_Click(object sender, EventArgs e)
        {
            if (serialPort.IsOpen)
            {
                try
                {
                    string input = textBoxInput.Text.Trim();
                    byte[] data = null;
                    if (checkBoxHexSend.Checked)
                    {
                        // HEX 배열로 송신
                        data = ParseHexInput(input);
                    }
                    else
                    {
                        // ASCII 입력
                        data = System.Text.Encoding.ASCII.GetBytes(input);
                    }

                    // 송신 히스토리 기록 (HEX + ASCII, 0x포함)
                    string hexString = string.Join(" ", Array.ConvertAll(data, b => $"0x{b:X2}"));
                    string asciiString = "";
                    foreach (byte b in data)
                    {
                        asciiString += (b >= 32 && b <= 126) ? (char)b : '.';
                    }
                    textBoxSent.AppendText(hexString + Environment.NewLine + asciiString + Environment.NewLine);
                    textBoxSent.SelectionStart = textBoxSent.Text.Length;
                    textBoxSent.ScrollToCaret();

                    serialPort.Write(data, 0, data.Length);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("전송 오류: " + ex.Message);
                }
            }
        }

        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            int bytesToRead = serialPort.BytesToRead;
            byte[] buffer = new byte[bytesToRead];
            serialPort.Read(buffer, 0, bytesToRead);

            this.Invoke((MethodInvoker)delegate
            {
                string asciiString = "";
                foreach (byte b in buffer)
                    asciiString += (b >= 32 && b <= 126) ? (char)b : '.';
                string hexString = "[" + string.Join(" ", Array.ConvertAll(buffer, b => $"0x{b:X2}")) + "]";
                textBoxReceived.AppendText(asciiString + Environment.NewLine + hexString + Environment.NewLine);
                textBoxReceived.SelectionStart = textBoxReceived.Text.Length;
                textBoxReceived.ScrollToCaret();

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

                                if (sb.Length >= 2) // expect at least 2 digits, typically 3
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
            });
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

        private async void buttonPowerOn_Click(object sender, EventArgs e)
        {
            if (!checkComport())
                return;

            byte id1, id2;
            getID(out id1, out id2);

            byte[] msg = makeMsgPowerOn(id1, id2);
            sendMessage(msg);
        }

        private void sendMessage(byte[] msg)
        {
            serialPort.Write(msg, 0, msg.Length);
            textBoxSent.Text = textBoxSent.Text + "\r\n" + BitConverter.ToString(msg).Replace("-", " ");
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
            if (!serialPort.IsOpen)
            {
                MessageBox.Show("시리얼 포트가 열려있지 않습니다.");
                textBoxStatus.Text = "시리얼 포트가 열려있지 않습니다.";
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
            msg[i++] = (byte)(0x31 + (step / 10) % 10); // CH2
            msg[i++] = (byte)(0x36 + (step) % 10);      // CH3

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

            byte[] msg = makeMsgCall(id1, id2);
            sendMessage(msg);

        }

        private void buttonCh_Click(object sender, EventArgs e)
        {
            if (!checkComport())
                return;

            byte id1, id2;
            getID(out id1, out id2);

            byte[] msg = makeMsgCh(id1, id2, (byte)'+', 1);
            sendMessage(msg);

        }

        private void Form1_Load(object sender, EventArgs e)
        {
            comboBoxBaud.SelectedIndex = 0;
        }

        private async void button_search_Click(object sender, EventArgs e)
        {
            if (!checkComport())
                return;

            // Clear existing items
            listView_vhfCh.Items.Clear();

            byte id1 = 0x00; // per user request
            byte id2 = 0x01;
            byte dir = 0x2B; // '+'
            byte step = 1;

            // Helper to wait for a channel response (returns null on timeout)
            async Task<int?> WaitForChannelResponseAsync(int timeoutMs = 800)
            {
                channelResponseTcs = new TaskCompletionSource<int?>();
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

            // 1) ask current channel
            sendMessage(makeMsgCur(id1, id2));
            var startCh = await WaitForChannelResponseAsync(1000);
            if (!startCh.HasValue)
            {
                MessageBox.Show("현재 채널 응답을 받지 못했습니다.");
                return;
            }

            var discovered = new System.Collections.Generic.HashSet<int>();
            discovered.Add(startCh.Value);
            this.Invoke((MethodInvoker)(() => listView_vhfCh.Items.Add(new ListViewItem(startCh.Value.ToString()))));

            int consecutiveMisses = 0;
            const int maxMisses = 5;
            const int maxSteps = 300; // safety cap

            for (int i = 0; i < maxSteps; i++)
            {
                // send next channel command
                sendMessage(makeMsgCh(id1, id2, dir, step));

                var ch = await WaitForChannelResponseAsync(800);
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
                    this.Invoke((MethodInvoker)(() => listView_vhfCh.Items.Add(new ListViewItem(ch.Value.ToString()))));
                }
                else
                {
                    // if we've looped back to an already discovered channel, stop
                    if (ch.Value == startCh.Value)
                        break;
                }
            }

            textBoxStatus.Text = $"채널 검색 완료. {discovered.Count} 채널 발견";
        }
    }
}
