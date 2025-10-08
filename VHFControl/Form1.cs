using System;
using System.Drawing;
using System.IO.Ports;
using System.Windows.Forms;

namespace VHFControl
{
    public partial class Form1 : Form
    {
        private SerialPort serialPort;

        // UI 컨트롤 선언
        private TextBox textBoxReceived;
        private TextBox textBoxSent;
        private TextBox textBoxInput;
        private Button buttonOpen;
        private Button buttonClose;
        private Button buttonWrite;
        private Label labelReceived;
        private Label labelSent;
        private Label labelInput;
        private ComboBox comboBoxPort;
        private ComboBox comboBoxBaud;
        private Label labelPort;
        private Label labelBaud;
        private TextBox textBoxStatus; // 상태 표시용 텍스트박스 추가
        private CheckBox checkBoxHexSend; // HEX 배열 송신용 체크박스 추가

        public Form1()
        {
            base.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            InitializeFormAndControls();

            serialPort = new SerialPort();
            serialPort.DataReceived += SerialPort_DataReceived;

            // 폼 로드시 포트 목록 갱신
            this.Load += (s, e) => RefreshPortList();
        }

        private void InitializeFormAndControls()
        {
            this.Text = "Serial HEX 통신";
            this.Size = new Size(1000, 600);
            this.StartPosition = FormStartPosition.CenterScreen;

            // 포트 라벨
            labelPort = new Label
            {
                Text = "COM 포트",
                Location = new Point(20, 15),
                Size = new Size(70, 20)
            };
            this.Controls.Add(labelPort);

            // 포트 콤보박스
            comboBoxPort = new ComboBox
            {
                Location = new Point(90, 12),
                Size = new Size(100, 24),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            this.Controls.Add(comboBoxPort);

            // 속도 라벨
            labelBaud = new Label
            {
                Text = "Baudrate",
                Location = new Point(210, 15),
                Size = new Size(70, 20)
            };
            this.Controls.Add(labelBaud);

            // 속도 콤보박스
            comboBoxBaud = new ComboBox
            {
                Location = new Point(280, 12),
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
                Location = new Point(400, 10),
                Size = new Size(80, 28)
            };
            buttonOpen.Click += buttonOpen_Click;
            this.Controls.Add(buttonOpen);

            // Close 버튼 ("닫기")
            buttonClose = new Button
            {
                Text = "닫기",
                Location = new Point(490, 10),
                Size = new Size(80, 28)
            };
            buttonClose.Click += buttonClose_Click;
            this.Controls.Add(buttonClose);

            // 상태 표시 TextBox (Open, Close 버튼 옆에 배치)
            textBoxStatus = new TextBox
            {
                Location = new Point(580, 10),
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
                Location = new Point(20, 50),
                Size = new Size(120, 20)
            };
            this.Controls.Add(labelReceived);

            // 송신값 라벨
            labelSent = new Label
            {
                Text = "송신값 (HEX)",
                Location = new Point(460, 50),
                Size = new Size(120, 20)
            };
            this.Controls.Add(labelSent);

            // 수신값 TextBox
            textBoxReceived = new TextBox
            {
                Location = new Point(20, 75),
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
                Location = new Point(460, 75),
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
                Location = new Point(20, 470),
                Size = new Size(80, 20),
                Font = new Font("Consolas", 10)
            };
            this.Controls.Add(labelInput);

            // 입력 TextBox
            textBoxInput = new TextBox
            {
                Location = new Point(100, 465),
                Size = new Size(640, 30),
                Font = new Font("Consolas", 10)
            };
            textBoxInput.KeyDown += textBoxInput_KeyDown;
            this.Controls.Add(textBoxInput);

            // Write 버튼 ("입력")
            buttonWrite = new Button
            {
                Text = "입력",
                Location = new Point(760, 465),
                Size = new Size(100, 30),
                Font = new Font("Consolas", 10)
            };
            buttonWrite.Click += buttonWrite_Click;
            this.Controls.Add(buttonWrite);

            // 송신방식 라벨
            Label labelHexSend = new Label
            {
                Text = "송신 방식:",
                Location = new Point(20, 505),
                Size = new Size(80, 24),
                Font = new Font("Consolas", 10)
            };
            this.Controls.Add(labelHexSend);

            // HEX 송신 체크박스
            checkBoxHexSend = new CheckBox
            {
                Text = "HEX 배열로 송신",
                Location = new Point(100, 505),
                Size = new Size(140, 24),
                Font = new Font("Consolas", 10)
            };
            this.Controls.Add(checkBoxHexSend);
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
                comboBoxPort.SelectedIndex = 0;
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
                    if (checkBoxHexSend.Checked)
                    {
                        // HEX 배열로 송신
                        byte[] data = ParseHexInput(input);
                        serialPort.Write(data, 0, data.Length);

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
                    }
                    else
                    {
                        // ASCII 입력
                        byte[] data = System.Text.Encoding.ASCII.GetBytes(input);
                        serialPort.Write(data, 0, data.Length);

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
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("전송 오류: " + ex.Message);
                    textBoxStatus.Text = "전송 오류: " + ex.Message;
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
                // HEX 출력 (0x포함)
                string hexString = string.Join(" ", Array.ConvertAll(buffer, b => $"0x{b:X2}"));
                // ASCII 출력 (출력 불가 문자는 . 으로 대체)
                string asciiString = "";
                foreach (byte b in buffer)
                {
                    asciiString += (b >= 32 && b <= 126) ? (char)b : '.';
                }
                textBoxReceived.AppendText(hexString + Environment.NewLine + asciiString + Environment.NewLine);
                textBoxReceived.SelectionStart = textBoxReceived.Text.Length;
                textBoxReceived.ScrollToCaret();
            });
        }

        // HEX 입력 파싱: "0x41 0x42 0x43" -> byte[]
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

        private byte[] HexStringToByteArray(string hex)
        {
            if (hex.Length % 2 != 0)
                throw new ArgumentException("HEX 문자열 길이가 올바르지 않습니다.");

            byte[] bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            return bytes;
        }
    }
}
