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
        private byte chsum = 0x00;

        private readonly Action<string, string> logAndAppend; // (direction, message in hex)
        private readonly Action<int> onChannelUpdate; // notify parsed current channel
        private readonly Action<string> onStatusUpdate; // notify status text updates

        public VHFControl(VHFSerial serial, Action<string, string> onLogAppend, Action<int> onChannelUpdate)
        {
            vhfSerial = serial ?? throw new ArgumentNullException(nameof(serial));
            logAndAppend = onLogAppend;
            this.onChannelUpdate = onChannelUpdate;
        }

        public VHFControl(VHFSerial serial, Action<string, string> onLogAppend, Action<int> onChannelUpdate, Action<string> onStatusUpdate)
        {
            vhfSerial = serial ?? throw new ArgumentNullException(nameof(serial));
            logAndAppend = onLogAppend;
            this.onChannelUpdate = onChannelUpdate;
            this.onStatusUpdate = onStatusUpdate;
        }

        // Parse control mode notification (11-byte frame) and update status
        // Layout (11 bytes): STX, ID1, ID2, 'F', 'F', 'C', 'N', DAT1, DAT2, CSUM, ETX
        // DAT1/DAT2 = '0','0' => Local control mode; '0','1' => Remote control mode
        private void RecvMsgLocalControl(byte[] buf, int offset)
        {
            // Validate specific fields
            if (buf[offset + 3] == 0x46 && buf[offset + 4] == 0x46 && // 'F','F'
                buf[offset + 5] == 0x43 && buf[offset + 6] == 0x4E && // 'C','N'
                (buf[offset + 7] == 0x30 && (buf[offset + 8] == 0x30 || buf[offset + 8] == 0x31)))    // '0','0' or '0','1'
            {
                string status = (buf[offset + 8] == 0x31) ? "원격 제어 모드" : "로컬 제어 모드";
                try { onStatusUpdate?.Invoke(status); } catch { }
            }
        }

        // Step.1. 상대 단말기에 본 장비가 켜졌음을 알리는 메세지 생성
        public byte[] makeMsgPowerOn(byte id1, byte id2)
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

        // Step.2. 상대 단말기에 본 장비가 원격 조정을 요청하는 메세지 생성
        public byte[] makeMsgCall(byte id1, byte id2)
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
            msg[i++] = 0x18;
            //byte test = makeChecksum(msg, i-1); // 0x18;// 
            //msg[i-1] = test;
            msg[i++] = ETX;
            //msg[i++] = 0x25;    // Playload1
            //msg[i++] = 0x03;    // Playload2
            //msg[i++] = 0x00;    // Playload3

            return msg;
        }

        // Step.3. 상대 단말기에 본 장비가 원격 조정을 끝냈다는 메세지 생성
        public byte[] makeMsgLocal(byte id1, byte id2)
        {
            int i = 0;
            byte[] msg = new byte[11];

            msg[i++] = STX;
            msg[i++] = FILL;    // 'F'
            msg[i++] = 0x30;
            msg[i++] = FILL;    // 'F'
            msg[i++] = FILL;    // 'F'
            msg[i++] = 0x43; // PAR1, 'C'
            msg[i++] = 0x4E; // PAR2, 'N'
            msg[i++] = 0x30;
            msg[i++] = 0x31;
            msg[i++] = chsum++;// makeChecksum(msg, i);
            msg[i++] = ETX;

            //msg[i++] = STX;
            //msg[i++] = 0x02;
            //msg[i++] = id1;
            //msg[i++] = id2;
            //msg[i++] = 0x46;
            //msg[i++] = 0x46;
            //msg[i++] = 0x4D;
            //msg[i++] = 0x43;
            //msg[i++] = 0x4E;
            //msg[i++] = 0x30;
            //msg[i++] = 0x31;
            //msg[i++] = 0x36;
            //msg[i++] = makeChecksum(msg, i);
            //msg[i++] = 0x03;

            return msg;
        }

        // 상대 단말기의 채널을 변경하는 메세지 생성
        public byte[] makeMsgCh(byte id1, byte id2, byte dir, byte step)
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

        // 상대 단말기의 현 채널을 받아오는 메세지 생성
        public byte[] makeMsgCur(byte id1, byte id2)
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

        // 체크섬 생성
        private static byte makeChecksum(byte[] msg, int nSize)
        {
            UInt32 sum = 0;
            for (int i = 1; i < nSize; i++) sum += msg[i];
            return (byte)(sum & 0xFF);
        }

        // 생성된 메세지 전송(Serial)
        public void sendMessage(byte[] msg)
        {
            vhfSerial.Write(msg, 0, msg.Length);
            if (logAndAppend != null)
            {
                string hex = BitConverter.ToString(msg).Replace("-", " ");
                try { logAndAppend("송신", hex); } catch { }
            }
        }

        // 원하는 메시지를 전송하고, 일정시간 동안 상대 단말기의 응답 메세지를 대기(Task)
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

        // Validate a message frame (variable length) based on STX/ETX/CMD/PAR and checksum.
        // Supported layouts:
        //  - 13 bytes: STX, ID1, ID2, 'F', 'F', 'M', 'C', 'N', CH1, CH2, CH3, CSUM, ETX
        //  - 13 bytes: STX, ID1, ID2, 'S', 'T', '?', CH1, CH2, CH3, CSUM, ETX  (note: in our TX it was packed with two 'F's; device may respond differently)
        //  - 11 bytes: STX, ID1, ID2, 'F', 'F', 'C', 'N', '0', '0', CSUM, ETX
        private bool CheckMsg(byte[] buf, int offset, out int length)
        {
            length = 0;
            if (buf == null || offset < 0 || offset >= buf.Length) return false;
            int i = offset;
            if (buf[i] != STX) return false;
            if (i + 4 >= buf.Length) return false; // need at least header

            // Peek fields to decide expected length
            byte cmd1 = buf[i + 3];
            byte cmd2 = buf[i + 4];

            // Try 13-byte patterns
            if (i + 12 < buf.Length)
            {
                // Pattern A: F F M C N [0-9]{3} CSUM ETX
                byte p5 = buf[i + 5];
                byte p6 = buf[i + 6];
                byte p7 = buf[i + 7];
                if (cmd1 == 0x46 && cmd2 == 0x46 && p5 == 0x4D && p6 == 0x43 && p7 == 0x4E && buf[i + 12] == ETX)
                {
                    length = 13;
                }
                // Pattern B: S T ? [0-9]{3} CSUM ETX (current query response)
                else if (cmd1 == 0x53 && cmd2 == 0x54 && buf[i + 12] == ETX)
                {
                    length = 13;
                }
            }

            // Try 11-byte local control pattern: F F C N 0 [0-1]{1} CSUM ETX
            if (length == 0 && i + 10 < buf.Length)
            {
                byte par1 = buf[i + 5];
                byte par2 = buf[i + 6];
                byte dat1 = buf[i + 7];
                if (cmd1 == 0x46 && cmd2 == 0x46 && par1 == 0x43 && par2 == 0x4E && dat1 == 0x30 && buf[i + 10] == ETX)
                {
                    length = 11;
                }
            }

            if (length == 0) return false;

            // Validate ETX position again for safety
            if (buf[i + length - 1] != ETX) return false;

            // checksum over bytes 1..(length-2) relative to frame start
            uint sum = 0;
            for (int k = i + 1; k < i + length - 2; k++) sum += buf[k];
            byte calc = (byte)(sum & 0xFF);
            byte received = buf[i + length - 2];
            return calc == received;
        }

        // 현재 채널으로부터 13바이트 프레임을 파싱하고 알림.
        // Parse current channel from a validated 13-byte frame and notify.
        private void RecvMsgCur(byte[] buf, int offset)
        {
            // CH1 at offset+8, CH2 at offset+9, CH3 at offset+10
            byte ch1 = buf[offset + 8];
            byte ch2 = buf[offset + 9];
            byte ch3 = buf[offset + 10];
            if (ch1 >= 0x30 && ch1 <= 0x39 && ch2 >= 0x30 && ch2 <= 0x39 && ch3 >= 0x30 && ch3 <= 0x39)
            {
                int ch = (ch1 - 0x30) * 100 + (ch2 - 0x30) * 10 + (ch3 - 0x30);
                try { onChannelUpdate?.Invoke(ch); } catch { }
                if (channelResponseTcs != null && !channelResponseTcs.Task.IsCompleted)
                {
                    try { channelResponseTcs.TrySetResult(ch); } catch { }
                }
            }
        }

        public void OnDataReceived(byte[] buffer)
        {
            // parse channel response in raw buffer
            if (channelResponseTcs != null && !channelResponseTcs.Task.IsCompleted)
            {
                try
                {
                    // keep legacy quick parse as fallback if no framed message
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
                            if (sb.Length >= 1 && int.TryParse(sb.ToString(), out int ch))
                            {
                                channelResponseTcs.TrySetResult(ch);
                                break;
                            }
                        }
                    }
                }
                catch { }
            }

            // Sequential frame parsing and branching
            try
            {
                for (int i = 0; i + 12 < buffer.Length; i++)
                {
                    // quick pre-check STX/ETX positions for a 13-byte frame
                    int frameLen;
                    if (!CheckMsg(buffer, i, out frameLen)) continue;

                    // ID1, ID2 are at i+1, i+2 (not used here but reserved)
                    byte cmdF1 = buffer[i + 3]; // expected 'F'
                    byte cmdF2 = buffer[i + 4]; // expected 'F'
                    byte cmd1 = buffer[i + 5];  // 'M' or 'S'
                    byte cmd2 = buffer[i + 6];  // 'C' or 'T'
                    byte parm = buffer[i + 7];  // 'N' or '?'

                    // Branch: current-channel frame ('S','T','?') or change-channel ack ('F','F','M','C','N')
                    if (cmd1 == 0x53 && cmd2 == 0x54) // 'S','T'
                    {
                        // current query response: parm should be '?', but channel digits still at same positions
                        RecvMsgCur(buffer, i);
                    }
                    else if (cmdF1 == 0x46 && cmdF2 == 0x46 && cmd1 == 0x4D && cmd2 == 0x43 && parm == 0x4E)
                    {
                        // change channel notification/ack
                        RecvMsgCur(buffer, i);
                    }
                    // else: other message types can be handled similarly by adding handlers
                }
                // Scan for 11-byte local control notification frames
                for (int i = 0; i + 10 < buffer.Length; i++)
                {
                    int frameLen;
                    if (!CheckMsg(buffer, i, out frameLen)) continue;
                    if (frameLen != 11) continue;
                    byte cmd1 = buffer[i + 3];
                    byte cmd2 = buffer[i + 4];
                    byte par1 = buffer[i + 5];
                    byte par2 = buffer[i + 6];
                    byte dat1 = buffer[i + 7];
                    if (cmd1 == 0x46 && cmd2 == 0x46 && par1 == 0x43 && par2 == 0x4E && dat1 == 0x30)
                    {
                        RecvMsgLocalControl(buffer, i);
                    }
                }
            }
            catch { }
        }


    }
}
