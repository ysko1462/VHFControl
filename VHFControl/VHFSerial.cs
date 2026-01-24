using System.IO.Ports;

namespace VHFControl
{
    public class VHFSerial
    {
        private readonly SerialPort serialPort;

        public VHFSerial()
        {
            serialPort = new SerialPort();
        }

        ~VHFSerial()
        {
            if (serialPort.IsOpen)
                serialPort.Close();
            serialPort.Dispose();
        }

        public SerialPort Port => serialPort;

        // strPortName : COM1, COM2, ...
        // nBaudRate : 4800, 9600, 38400, 115200
        public void InitSerialPort(string portName, int baudRate)
        {
            serialPort.PortName = portName;
            serialPort.BaudRate = baudRate;
            serialPort.Parity = Parity.None;
            serialPort.DataBits = 8;
            serialPort.StopBits = StopBits.One;
            serialPort.Handshake = Handshake.None; // RTS/CTS 비활성화(수동 제어)
            serialPort.DtrEnable = false;
        }

        public void setPTTOnOff(bool isRx)
        {
            serialPort.DtrEnable = isRx;
        }

        public bool getPTTOnOff()
        {
            return serialPort.DtrEnable;
        }

        public void Open()
        {
            if (!serialPort.IsOpen)
            {
                serialPort.DtrEnable = true; // DTR High(Rx)로 설정
                serialPort.RtsEnable = false; // RTS Low로 설정

                serialPort.Open();

                serialPort.DtrEnable = true; // DTR High(Rx)로 설정
                serialPort.RtsEnable = false; // RTS Low로 설정

                System.Threading.Thread.Sleep(100); // 포트 안정화 대기
            }
        }

        public void Close()
        {
            if (serialPort.IsOpen)
            {
                serialPort.DtrEnable = true; // DTR High(Rx)로 설정
                serialPort.RtsEnable = false; // RTS Low로 설정

                System.Threading.Thread.Sleep(100); // 포트 안정화 대기

                serialPort.Close();
            }
        }

        public bool IsOpen => serialPort.IsOpen;

        public void Write(byte[] buffer, int offset, int count)
        {
            serialPort.Write(buffer, offset, count);
        }

        public int Read(byte[] buffer, int offset, int count)
        {
            return serialPort.Read(buffer, offset, count);
        }
    }
}
