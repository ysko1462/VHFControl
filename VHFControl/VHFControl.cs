using System;
using System.Threading.Tasks;

namespace VHFControl
{
    public class VHFControl
    {
        private readonly VHFSerial vhfSerial;
        private TaskCompletionSource<int?> channelResponseTcs;

        public const byte STX = 0x02;
        public const byte ETX = 0x03;
        public const byte FILL = 0x46; // 'F'

        private readonly Action<string, string> logAndAppend; // (direction, message in hex)

        public VHFControl(VHFSerial serial, Action<string, string> onLogAppend)
        {
            vhfSerial = serial ?? throw new ArgumentNullException(nameof(serial));
            logAndAppend = onLogAppend;
        }

        public byte[] makeMsgPowerOn(byte id1, byte id2)
        {
            int i = 0;
            byte[] msg = new byte[13];
            msg[i++] = STX;
            msg[i++] = FILL;
            msg[i++] = FILL;
            msg[i++] = id1;
            msg[i++] = id2;
            msg[i++] = 0x43; // 'C'
            msg[i++] = 0x4E; // 'N'
            msg[i++] = 0x3F; // '?'
            msg[i++] = makeChecksum(msg, i);
            msg[i++] = ETX;
            msg[i++] = 0x7D;
            msg[i++] = 0x03;
            msg[i++] = 0x00;
            return msg;
        }

        public byte[] makeMsgCall(byte id1, byte id2)
        {
            int i = 0;
            byte[] msg = new byte[14];
            msg[i++] = STX;
            msg[i++] = FILL;
            msg[i++] = FILL;
            msg[i++] = id1;
            msg[i++] = id2;
            msg[i++] = 0x43; // 'C'
            msg[i++] = 0x4E; // 'N'
            msg[i++] = FILL;
            msg[i++] = FILL;
            msg[i++] = 0x18; // checksum fixed by original
            msg[i++] = ETX;
            msg[i++] = 0x25;
            msg[i++] = 0x03;
            msg[i++] = 0x00;
            return msg;
        }

        public byte[] makeMsgCh(byte id1, byte id2, byte dir, byte step)
        {
            int i = 0;
            byte[] msg = new byte[17];
            msg[i++] = STX;
            msg[i++] = FILL;
            msg[i++] = FILL;
            msg[i++] = id1;
            msg[i++] = id2;
            msg[i++] = 0x4D; // 'M'
            msg[i++] = 0x43; // 'C'
            msg[i++] = dir;  // '+' or '-'
            msg[i++] = 0x4E; // 'N'
            msg[i++] = (byte)(0x30 + (step / 100) % 10);
            msg[i++] = (byte)(0x30 + (step / 10) % 10);
            msg[i++] = (byte)(0x30 + (step) % 10);
            msg[i++] = makeChecksum(msg, i);
            msg[i++] = ETX;
            msg[i++] = 0x11;
            msg[i++] = 0x03;
            msg[i++] = 0x00;
            return msg;
        }

        public byte[] makeMsgCur(byte id1, byte id2)
        {
            int i = 0;
            byte[] msg = new byte[13];
            msg[i++] = STX;
            msg[i++] = FILL;
            msg[i++] = FILL;
            msg[i++] = id1;
            msg[i++] = id2;
            msg[i++] = 0x53; // 'S'
            msg[i++] = 0x54; // 'T'
            msg[i++] = 0x3F; // '?'
            msg[i++] = makeChecksum(msg, i);
            msg[i++] = ETX;
            msg[i++] = 0xA9;
            msg[i++] = 0x03;
            msg[i++] = 0x00;
            return msg;
        }

        public void sendMessage(byte[] msg)
        {
            vhfSerial.Write(msg, 0, msg.Length);
            if (logAndAppend != null)
            {
                string hex = BitConverter.ToString(msg).Replace("-", " ");
                try { logAndAppend("¼Û½Å", hex); } catch { }
            }
        }

        public async Task<int?> WaitForChannelResponseAsync(byte[] message, int timeoutMs = 800)
        {
            if (!vhfSerial.IsOpen)
                return null;

            channelResponseTcs = new TaskCompletionSource<int?>();

            sendMessage(message);

            var delayTask = Task.Delay(timeoutMs);
            var completed = await Task.WhenAny(channelResponseTcs.Task, delayTask).ConfigureAwait(false);
            if (completed == delayTask)
            {
                channelResponseTcs = null;
                return null;
            }

            var result = await channelResponseTcs.Task.ConfigureAwait(false);
            channelResponseTcs = null;
            return result;
        }

        public void OnDataReceived(byte[] buffer)
        {
            // parse channel response in raw buffer
            if (channelResponseTcs != null && !channelResponseTcs.Task.IsCompleted)
            {
                try
                {
                    for (int idx = 0; idx < buffer.Length; idx++)
                    {
                        if (buffer[idx] == 0x4E) // 'N'
                        {
                            int j = idx + 1;
                            var sb = new System.Text.StringBuilder();
                            while (j < buffer.Length && sb.Length < 3)
                            {
                                byte b = buffer[j];
                                if (b >= 0x30 && b <= 0x39)
                                {
                                    sb.Append((char)b);
                                    j++;
                                }
                                else break;
                            }
                            if (sb.Length >= 1)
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
                catch { }
            }
        }

        private static byte makeChecksum(byte[] msg, int nSize)
        {
            UInt32 sum = 0;
            for (int i = 1; i < nSize; i++) sum += msg[i];
            return (byte)(sum & 0xFF);
        }
    }
}
