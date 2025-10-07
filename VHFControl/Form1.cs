using System;
using System.Drawing;
using System.IO.Ports;
using System.Windows.Forms;

namespace VHFControl
{
    public partial class Form1 : Form
    {
        private SerialPort serialPort;

        public Form1()
        {
            base.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            InitializeComponent();

            serialPort = new SerialPort();
            serialPort.DataReceived += SerialPort_DataReceived;

            this.Load += (s, e) => RefreshPortList();
        }

        private void RefreshPortList()
        {
            comboBoxComPort.Items.Clear();
            string[] ports = SerialPort.GetPortNames();
            Array.Sort(ports);
            comboBoxComPort.Items.AddRange(ports);
            if (ports.Length > 0)
                comboBoxComPort.SelectedIndex = 0;
        }

        private void buttonOpen_Click(object sender, EventArgs e)
        {
            if (serialPort.IsOpen)
            {
                MessageBox.Show("이미 포트가 열려 있습니다.");
                textBoxStatus.Text = "이미 포트가 열려 있습니다.";
                return;
            }
            if (comboBoxComPort.SelectedItem == null)
            {
                MessageBox.Show("COM 포트를 선택하세요.");
                textBoxStatus.Text = "COM 포트를 선택하세요.";
                return;
            }
            if (comboBoxBaudRate.SelectedItem == null)
            {
                MessageBox.Show("Baudrate를 선택하세요.");
                textBoxStatus.Text = "Baudrate를 선택하세요.";
                return;
            }

            serialPort.PortName = comboBoxComPort.SelectedItem.ToString();
            serialPort.BaudRate = int.Parse(comboBoxBaudRate.SelectedItem.ToString());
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
                    string input = textBoxSend.Text.Trim();
                    byte[] data;
                    if (checkBoxHexSend != null && checkBoxHexSend.Checked)
                    {
                        data = ParseHexInput(input);
                    }
                    else
                    {
                        data = System.Text.Encoding.ASCII.GetBytes(input);
                    }
                    serialPort.Write(data, 0, data.Length);

                    string asciiString = "";
                    foreach (byte b in data)
                        asciiString += (b >= 32 && b <= 126) ? (char)b : '.';
                    string hexString = "[" + string.Join(" ", Array.ConvertAll(data, b => $"0x{b:X2}")) + "]";
                    textBoxSend.AppendText(asciiString + Environment.NewLine + hexString + Environment.NewLine);
                    textBoxSend.SelectionStart = textBoxSend.Text.Length;
                    textBoxSend.ScrollToCaret();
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
                textBoxReceive.AppendText(asciiString + Environment.NewLine + hexString + Environment.NewLine);
                textBoxReceive.SelectionStart = textBoxReceive.Text.Length;
                textBoxReceive.ScrollToCaret();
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
    }
}
