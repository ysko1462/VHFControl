namespace VHFControl
{
    partial class Form1
    {
        /// <summary>
        /// 필수 디자이너 변수입니다.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 사용 중인 모든 리소스를 정리합니다.
        /// </summary>
        /// <param name="disposing">관리되는 리소스를 삭제해야 하면 true이고, 그렇지 않으면 false입니다.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form 디자이너에서 생성한 코드

        /// <summary>
        /// 디자이너 지원에 필요한 메서드입니다. 
        /// 이 메서드의 내용을 코드 편집기로 수정하지 마세요.
        /// </summary>
        private void InitializeComponent()
        {
            this.textBoxReceived = new System.Windows.Forms.TextBox();
            this.textBoxSent = new System.Windows.Forms.TextBox();
            this.textBoxInput = new System.Windows.Forms.TextBox();
            this.buttonOpen = new System.Windows.Forms.Button();
            this.buttonClose = new System.Windows.Forms.Button();
            this.buttonWrite = new System.Windows.Forms.Button();
            this.buttonPowerOn = new System.Windows.Forms.Button();
            this.labelReceived = new System.Windows.Forms.Label();
            this.labelSent = new System.Windows.Forms.Label();
            this.labelInput = new System.Windows.Forms.Label();
            this.comboBoxPort = new System.Windows.Forms.ComboBox();
            this.comboBoxBaud = new System.Windows.Forms.ComboBox();
            this.labelPort = new System.Windows.Forms.Label();
            this.labelBaud = new System.Windows.Forms.Label();
            this.textBoxStatus = new System.Windows.Forms.TextBox();
            this.textBoxID1 = new System.Windows.Forms.TextBox();
            this.textBoxID2 = new System.Windows.Forms.TextBox();
            this.labelID1 = new System.Windows.Forms.Label();
            this.labelID2 = new System.Windows.Forms.Label();
            this.listView_vhfCh = new System.Windows.Forms.ListView();
            this.label1 = new System.Windows.Forms.Label();
            this.button_search = new System.Windows.Forms.Button();
            this.buttonChUp = new System.Windows.Forms.Button();
            this.buttonCall = new System.Windows.Forms.Button();
            this.buttonTest = new System.Windows.Forms.Button();
            this.listView_remoteIP = new System.Windows.Forms.ListView();
            this.label2 = new System.Windows.Forms.Label();
            this.textBox_remoteIP = new System.Windows.Forms.TextBox();
            this.button_addRemoteIP = new System.Windows.Forms.Button();
            this.label3 = new System.Windows.Forms.Label();
            this.button_delRemoteIP = new System.Windows.Forms.Button();
            this.combobox_myIP = new System.Windows.Forms.ComboBox();
            this.label4 = new System.Windows.Forms.Label();
            this.button_openMyIP = new System.Windows.Forms.Button();
            this.button_closeMyIP = new System.Windows.Forms.Button();
            this.textBox_udpListenStatus = new System.Windows.Forms.TextBox();
            this.labelUdpListenStatus = new System.Windows.Forms.Label();
            this.textBox_recvText = new System.Windows.Forms.TextBox();
            this.label5 = new System.Windows.Forms.Label();
            this.dateTimePickerSchedule = new System.Windows.Forms.DateTimePicker();
            this.checkBoxScheduleEnable = new System.Windows.Forms.CheckBox();
            this.checkBoxChangeCh = new System.Windows.Forms.CheckBox();
            this.textBoxInput2 = new System.Windows.Forms.TextBox();
            this.label6 = new System.Windows.Forms.Label();
            this.buttonGPIO = new System.Windows.Forms.Button();
            this.buttonBroadcast = new System.Windows.Forms.Button();
            this.buttonLocal = new System.Windows.Forms.Button();
            this.buttonChDown = new System.Windows.Forms.Button();
            this.checkBox_checkAck = new System.Windows.Forms.CheckBox();
            this.SuspendLayout();
            // 
            // textBoxReceived
            // 
            this.textBoxReceived.Font = new System.Drawing.Font("Consolas", 10F);
            this.textBoxReceived.Location = new System.Drawing.Point(21, 105);
            this.textBoxReceived.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.textBoxReceived.Multiline = true;
            this.textBoxReceived.Name = "textBoxReceived";
            this.textBoxReceived.ReadOnly = true;
            this.textBoxReceived.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.textBoxReceived.Size = new System.Drawing.Size(399, 198);
            this.textBoxReceived.TabIndex = 0;
            // 
            // textBoxSent
            // 
            this.textBoxSent.Font = new System.Drawing.Font("Consolas", 10F);
            this.textBoxSent.Location = new System.Drawing.Point(459, 105);
            this.textBoxSent.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.textBoxSent.Multiline = true;
            this.textBoxSent.Name = "textBoxSent";
            this.textBoxSent.ReadOnly = true;
            this.textBoxSent.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.textBoxSent.Size = new System.Drawing.Size(399, 198);
            this.textBoxSent.TabIndex = 1;
            // 
            // textBoxInput
            // 
            this.textBoxInput.Font = new System.Drawing.Font("Consolas", 10F);
            this.textBoxInput.Location = new System.Drawing.Point(168, 405);
            this.textBoxInput.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.textBoxInput.Multiline = true;
            this.textBoxInput.Name = "textBoxInput";
            this.textBoxInput.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            this.textBoxInput.Size = new System.Drawing.Size(584, 25);
            this.textBoxInput.TabIndex = 11;
            // 
            // buttonOpen
            // 
            this.buttonOpen.Location = new System.Drawing.Point(400, 35);
            this.buttonOpen.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.buttonOpen.Name = "buttonOpen";
            this.buttonOpen.Size = new System.Drawing.Size(80, 28);
            this.buttonOpen.TabIndex = 2;
            this.buttonOpen.Text = "열기";
            this.buttonOpen.Click += new System.EventHandler(this.buttonOpen_Click);
            // 
            // buttonClose
            // 
            this.buttonClose.Location = new System.Drawing.Point(490, 35);
            this.buttonClose.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.buttonClose.Name = "buttonClose";
            this.buttonClose.Size = new System.Drawing.Size(80, 28);
            this.buttonClose.TabIndex = 3;
            this.buttonClose.Text = "닫기";
            this.buttonClose.Click += new System.EventHandler(this.buttonClose_Click);
            // 
            // buttonWrite
            // 
            this.buttonWrite.Location = new System.Drawing.Point(760, 404);
            this.buttonWrite.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.buttonWrite.Name = "buttonWrite";
            this.buttonWrite.Size = new System.Drawing.Size(101, 30);
            this.buttonWrite.TabIndex = 12;
            this.buttonWrite.Text = "입력";
            this.buttonWrite.Click += new System.EventHandler(this.buttonWrite_Click);
            // 
            // buttonPowerOn
            // 
            this.buttonPowerOn.Location = new System.Drawing.Point(329, 326);
            this.buttonPowerOn.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.buttonPowerOn.Name = "buttonPowerOn";
            this.buttonPowerOn.Size = new System.Drawing.Size(108, 30);
            this.buttonPowerOn.TabIndex = 4;
            this.buttonPowerOn.Text = "리모트 전원";
            this.buttonPowerOn.Click += new System.EventHandler(this.buttonPowerOn_Click);
            // 
            // labelReceived
            // 
            this.labelReceived.Location = new System.Drawing.Point(21, 80);
            this.labelReceived.Name = "labelReceived";
            this.labelReceived.Size = new System.Drawing.Size(120, 20);
            this.labelReceived.TabIndex = 7;
            this.labelReceived.Text = "수신값 (HEX)";
            // 
            // labelSent
            // 
            this.labelSent.Location = new System.Drawing.Point(459, 80);
            this.labelSent.Name = "labelSent";
            this.labelSent.Size = new System.Drawing.Size(120, 20);
            this.labelSent.TabIndex = 8;
            this.labelSent.Text = "송신값 (HEX)";
            // 
            // labelInput
            // 
            this.labelInput.Location = new System.Drawing.Point(21, 409);
            this.labelInput.Name = "labelInput";
            this.labelInput.Size = new System.Drawing.Size(106, 20);
            this.labelInput.TabIndex = 9;
            this.labelInput.Text = "입력 데이터";
            // 
            // comboBoxPort
            // 
            this.comboBoxPort.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxPort.Location = new System.Drawing.Point(90, 38);
            this.comboBoxPort.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.comboBoxPort.Name = "comboBoxPort";
            this.comboBoxPort.Size = new System.Drawing.Size(100, 23);
            this.comboBoxPort.TabIndex = 0;
            // 
            // comboBoxBaud
            // 
            this.comboBoxBaud.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxBaud.Items.AddRange(new object[] {
            "4800",
            "9600",
            "38400",
            "115200"});
            this.comboBoxBaud.Location = new System.Drawing.Point(280, 38);
            this.comboBoxBaud.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.comboBoxBaud.Name = "comboBoxBaud";
            this.comboBoxBaud.Size = new System.Drawing.Size(100, 23);
            this.comboBoxBaud.TabIndex = 1;
            // 
            // labelPort
            // 
            this.labelPort.Location = new System.Drawing.Point(21, 40);
            this.labelPort.Name = "labelPort";
            this.labelPort.Size = new System.Drawing.Size(70, 20);
            this.labelPort.TabIndex = 12;
            this.labelPort.Text = "COM Port";
            // 
            // labelBaud
            // 
            this.labelBaud.Location = new System.Drawing.Point(210, 40);
            this.labelBaud.Name = "labelBaud";
            this.labelBaud.Size = new System.Drawing.Size(70, 20);
            this.labelBaud.TabIndex = 13;
            this.labelBaud.Text = "Baudrate";
            // 
            // textBoxStatus
            // 
            this.textBoxStatus.Font = new System.Drawing.Font("Consolas", 10F);
            this.textBoxStatus.ForeColor = System.Drawing.Color.Blue;
            this.textBoxStatus.Location = new System.Drawing.Point(581, 35);
            this.textBoxStatus.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.textBoxStatus.Name = "textBoxStatus";
            this.textBoxStatus.ReadOnly = true;
            this.textBoxStatus.Size = new System.Drawing.Size(370, 27);
            this.textBoxStatus.TabIndex = 14;
            // 
            // textBoxID1
            // 
            this.textBoxID1.Font = new System.Drawing.Font("Consolas", 10F);
            this.textBoxID1.Location = new System.Drawing.Point(117, 328);
            this.textBoxID1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.textBoxID1.Name = "textBoxID1";
            this.textBoxID1.Size = new System.Drawing.Size(41, 27);
            this.textBoxID1.TabIndex = 16;
            this.textBoxID1.Text = "0x30";
            // 
            // textBoxID2
            // 
            this.textBoxID2.Font = new System.Drawing.Font("Consolas", 10F);
            this.textBoxID2.Location = new System.Drawing.Point(258, 328);
            this.textBoxID2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.textBoxID2.Name = "textBoxID2";
            this.textBoxID2.Size = new System.Drawing.Size(41, 27);
            this.textBoxID2.TabIndex = 17;
            this.textBoxID2.Text = "0x31";
            // 
            // labelID1
            // 
            this.labelID1.Location = new System.Drawing.Point(23, 327);
            this.labelID1.Name = "labelID1";
            this.labelID1.Size = new System.Drawing.Size(83, 28);
            this.labelID1.TabIndex = 18;
            this.labelID1.Text = "ID1(HEX)";
            this.labelID1.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // labelID2
            // 
            this.labelID2.Location = new System.Drawing.Point(165, 327);
            this.labelID2.Name = "labelID2";
            this.labelID2.Size = new System.Drawing.Size(83, 28);
            this.labelID2.TabIndex = 19;
            this.labelID2.Text = "ID2(HEX)";
            this.labelID2.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // listView_vhfCh
            // 
            this.listView_vhfCh.HideSelection = false;
            this.listView_vhfCh.Location = new System.Drawing.Point(888, 105);
            this.listView_vhfCh.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.listView_vhfCh.Name = "listView_vhfCh";
            this.listView_vhfCh.Size = new System.Drawing.Size(298, 282);
            this.listView_vhfCh.TabIndex = 20;
            this.listView_vhfCh.UseCompatibleStateImageBehavior = false;
            // 
            // label1
            // 
            this.label1.Location = new System.Drawing.Point(886, 80);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(120, 20);
            this.label1.TabIndex = 21;
            this.label1.Text = "VHF 채널";
            // 
            // button_search
            // 
            this.button_search.Location = new System.Drawing.Point(1038, 406);
            this.button_search.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.button_search.Name = "button_search";
            this.button_search.Size = new System.Drawing.Size(91, 30);
            this.button_search.TabIndex = 22;
            this.button_search.Text = "채널 검색";
            this.button_search.Click += new System.EventHandler(this.button_search_Click);
            // 
            // buttonChUp
            // 
            this.buttonChUp.Location = new System.Drawing.Point(684, 325);
            this.buttonChUp.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.buttonChUp.Name = "buttonChUp";
            this.buttonChUp.Size = new System.Drawing.Size(89, 30);
            this.buttonChUp.TabIndex = 7;
            this.buttonChUp.Text = "채널 상향";
            this.buttonChUp.Click += new System.EventHandler(this.buttonChUp_Click);
            // 
            // buttonCall
            // 
            this.buttonCall.Location = new System.Drawing.Point(443, 326);
            this.buttonCall.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.buttonCall.Name = "buttonCall";
            this.buttonCall.Size = new System.Drawing.Size(111, 30);
            this.buttonCall.TabIndex = 5;
            this.buttonCall.Text = "리모트 동작";
            this.buttonCall.Click += new System.EventHandler(this.buttonCall_Click);
            // 
            // buttonTest
            // 
            this.buttonTest.Location = new System.Drawing.Point(1040, 444);
            this.buttonTest.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.buttonTest.Name = "buttonTest";
            this.buttonTest.Size = new System.Drawing.Size(89, 30);
            this.buttonTest.TabIndex = 24;
            this.buttonTest.Text = "채널 이동";
            this.buttonTest.Click += new System.EventHandler(this.buttonTest_Click);
            // 
            // listView_remoteIP
            // 
            this.listView_remoteIP.Alignment = System.Windows.Forms.ListViewAlignment.Default;
            this.listView_remoteIP.HideSelection = false;
            this.listView_remoteIP.Location = new System.Drawing.Point(888, 574);
            this.listView_remoteIP.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.listView_remoteIP.Name = "listView_remoteIP";
            this.listView_remoteIP.Size = new System.Drawing.Size(298, 147);
            this.listView_remoteIP.TabIndex = 25;
            this.listView_remoteIP.UseCompatibleStateImageBehavior = false;
            this.listView_remoteIP.View = System.Windows.Forms.View.List;
            // 
            // label2
            // 
            this.label2.Location = new System.Drawing.Point(886, 538);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(120, 20);
            this.label2.TabIndex = 26;
            this.label2.Text = "리모트 함정";
            // 
            // textBox_remoteIP
            // 
            this.textBox_remoteIP.Font = new System.Drawing.Font("Consolas", 10F);
            this.textBox_remoteIP.Location = new System.Drawing.Point(167, 548);
            this.textBox_remoteIP.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.textBox_remoteIP.Name = "textBox_remoteIP";
            this.textBox_remoteIP.Size = new System.Drawing.Size(471, 27);
            this.textBox_remoteIP.TabIndex = 15;
            // 
            // button_addRemoteIP
            // 
            this.button_addRemoteIP.Location = new System.Drawing.Point(646, 548);
            this.button_addRemoteIP.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.button_addRemoteIP.Name = "button_addRemoteIP";
            this.button_addRemoteIP.Size = new System.Drawing.Size(101, 30);
            this.button_addRemoteIP.TabIndex = 16;
            this.button_addRemoteIP.Text = "리모트 추가";
            this.button_addRemoteIP.Click += new System.EventHandler(this.button_addRemoteIP_Click);
            // 
            // label3
            // 
            this.label3.Location = new System.Drawing.Point(20, 553);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(106, 20);
            this.label3.TabIndex = 29;
            this.label3.Text = "리모트 함정 IP";
            // 
            // button_delRemoteIP
            // 
            this.button_delRemoteIP.Location = new System.Drawing.Point(753, 548);
            this.button_delRemoteIP.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.button_delRemoteIP.Name = "button_delRemoteIP";
            this.button_delRemoteIP.Size = new System.Drawing.Size(101, 30);
            this.button_delRemoteIP.TabIndex = 17;
            this.button_delRemoteIP.Text = "리모트 삭제";
            this.button_delRemoteIP.Click += new System.EventHandler(this.button_delRemoteIP_Click);
            // 
            // combobox_myIP
            // 
            this.combobox_myIP.Font = new System.Drawing.Font("Consolas", 10F);
            this.combobox_myIP.FormattingEnabled = true;
            this.combobox_myIP.Location = new System.Drawing.Point(167, 597);
            this.combobox_myIP.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.combobox_myIP.Name = "combobox_myIP";
            this.combobox_myIP.Size = new System.Drawing.Size(471, 28);
            this.combobox_myIP.TabIndex = 18;
            // 
            // label4
            // 
            this.label4.Location = new System.Drawing.Point(20, 601);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(80, 20);
            this.label4.TabIndex = 32;
            this.label4.Text = "내 함정 IP";
            // 
            // button_openMyIP
            // 
            this.button_openMyIP.Location = new System.Drawing.Point(646, 597);
            this.button_openMyIP.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.button_openMyIP.Name = "button_openMyIP";
            this.button_openMyIP.Size = new System.Drawing.Size(101, 30);
            this.button_openMyIP.TabIndex = 19;
            this.button_openMyIP.Text = "IP 열기";
            this.button_openMyIP.Click += new System.EventHandler(this.button_openMyIP_Click);
            // 
            // button_closeMyIP
            // 
            this.button_closeMyIP.Location = new System.Drawing.Point(753, 597);
            this.button_closeMyIP.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.button_closeMyIP.Name = "button_closeMyIP";
            this.button_closeMyIP.Size = new System.Drawing.Size(101, 30);
            this.button_closeMyIP.TabIndex = 20;
            this.button_closeMyIP.Text = "IP 닫기";
            this.button_closeMyIP.UseVisualStyleBackColor = true;
            this.button_closeMyIP.Click += new System.EventHandler(this.button_closeMyIP_Click);
            // 
            // textBox_udpListenStatus
            // 
            this.textBox_udpListenStatus.Font = new System.Drawing.Font("Consolas", 10F);
            this.textBox_udpListenStatus.Location = new System.Drawing.Point(165, 644);
            this.textBox_udpListenStatus.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.textBox_udpListenStatus.Name = "textBox_udpListenStatus";
            this.textBox_udpListenStatus.ReadOnly = true;
            this.textBox_udpListenStatus.Size = new System.Drawing.Size(473, 27);
            this.textBox_udpListenStatus.TabIndex = 35;
            // 
            // labelUdpListenStatus
            // 
            this.labelUdpListenStatus.Location = new System.Drawing.Point(18, 648);
            this.labelUdpListenStatus.Name = "labelUdpListenStatus";
            this.labelUdpListenStatus.Size = new System.Drawing.Size(80, 20);
            this.labelUdpListenStatus.TabIndex = 34;
            this.labelUdpListenStatus.Text = "UDP 상태";
            // 
            // textBox_recvText
            // 
            this.textBox_recvText.Font = new System.Drawing.Font("Consolas", 10F);
            this.textBox_recvText.Location = new System.Drawing.Point(165, 694);
            this.textBox_recvText.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.textBox_recvText.Name = "textBox_recvText";
            this.textBox_recvText.Size = new System.Drawing.Size(587, 27);
            this.textBox_recvText.TabIndex = 34;
            // 
            // label5
            // 
            this.label5.Location = new System.Drawing.Point(18, 698);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(105, 18);
            this.label5.TabIndex = 35;
            this.label5.Text = "수신 데이터";
            // 
            // dateTimePickerSchedule
            // 
            this.dateTimePickerSchedule.CustomFormat = "yyyy-MM-dd HH:mm:ss";
            this.dateTimePickerSchedule.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dateTimePickerSchedule.Location = new System.Drawing.Point(168, 376);
            this.dateTimePickerSchedule.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.dateTimePickerSchedule.Name = "dateTimePickerSchedule";
            this.dateTimePickerSchedule.ShowUpDown = true;
            this.dateTimePickerSchedule.Size = new System.Drawing.Size(180, 25);
            this.dateTimePickerSchedule.TabIndex = 9;
            this.dateTimePickerSchedule.Value = new System.DateTime(2025, 11, 15, 7, 21, 14, 543);
            // 
            // checkBoxScheduleEnable
            // 
            this.checkBoxScheduleEnable.AutoSize = true;
            this.checkBoxScheduleEnable.Location = new System.Drawing.Point(369, 382);
            this.checkBoxScheduleEnable.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.checkBoxScheduleEnable.Name = "checkBoxScheduleEnable";
            this.checkBoxScheduleEnable.Size = new System.Drawing.Size(94, 19);
            this.checkBoxScheduleEnable.TabIndex = 10;
            this.checkBoxScheduleEnable.Text = "예약 재생";
            this.checkBoxScheduleEnable.CheckedChanged += new System.EventHandler(this.checkBoxScheduleEnable_CheckedChanged);
            // 
            // checkBoxChangeCh
            // 
            this.checkBoxChangeCh.AutoSize = true;
            this.checkBoxChangeCh.Location = new System.Drawing.Point(888, 413);
            this.checkBoxChangeCh.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.checkBoxChangeCh.Name = "checkBoxChangeCh";
            this.checkBoxChangeCh.Size = new System.Drawing.Size(129, 19);
            this.checkBoxChangeCh.TabIndex = 21;
            this.checkBoxChangeCh.Text = "방송 채널 변경";
            // 
            // textBoxInput2
            // 
            this.textBoxInput2.Font = new System.Drawing.Font("Consolas", 10F);
            this.textBoxInput2.Location = new System.Drawing.Point(168, 446);
            this.textBoxInput2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.textBoxInput2.Multiline = true;
            this.textBoxInput2.Name = "textBoxInput2";
            this.textBoxInput2.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            this.textBoxInput2.Size = new System.Drawing.Size(584, 78);
            this.textBoxInput2.TabIndex = 13;
            // 
            // label6
            // 
            this.label6.Location = new System.Drawing.Point(18, 454);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(109, 20);
            this.label6.TabIndex = 38;
            this.label6.Text = "추가 데이터";
            // 
            // buttonGPIO
            // 
            this.buttonGPIO.Location = new System.Drawing.Point(888, 446);
            this.buttonGPIO.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.buttonGPIO.Name = "buttonGPIO";
            this.buttonGPIO.Size = new System.Drawing.Size(146, 30);
            this.buttonGPIO.TabIndex = 23;
            this.buttonGPIO.Text = "송신(PTT) 신호";
            this.buttonGPIO.Click += new System.EventHandler(this.buttonGPIO_Click);
            // 
            // buttonBroadcast
            // 
            this.buttonBroadcast.Location = new System.Drawing.Point(766, 446);
            this.buttonBroadcast.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.buttonBroadcast.Name = "buttonBroadcast";
            this.buttonBroadcast.Size = new System.Drawing.Size(89, 30);
            this.buttonBroadcast.TabIndex = 14;
            this.buttonBroadcast.Text = "방송";
            this.buttonBroadcast.Click += new System.EventHandler(this.buttonBroadcast_Click);
            // 
            // buttonLocal
            // 
            this.buttonLocal.Location = new System.Drawing.Point(560, 326);
            this.buttonLocal.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.buttonLocal.Name = "buttonLocal";
            this.buttonLocal.Size = new System.Drawing.Size(108, 30);
            this.buttonLocal.TabIndex = 6;
            this.buttonLocal.Text = "리모트 종료";
            this.buttonLocal.Click += new System.EventHandler(this.buttonLocal_Click);
            // 
            // buttonChDown
            // 
            this.buttonChDown.Location = new System.Drawing.Point(779, 325);
            this.buttonChDown.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.buttonChDown.Name = "buttonChDown";
            this.buttonChDown.Size = new System.Drawing.Size(89, 30);
            this.buttonChDown.TabIndex = 8;
            this.buttonChDown.Text = "채널 하향";
            this.buttonChDown.Click += new System.EventHandler(this.buttonChDown_Click);
            // 
            // checkBox_checkAck
            // 
            this.checkBox_checkAck.AutoSize = true;
            this.checkBox_checkAck.Location = new System.Drawing.Point(760, 376);
            this.checkBox_checkAck.Name = "checkBox_checkAck";
            this.checkBox_checkAck.Size = new System.Drawing.Size(129, 19);
            this.checkBox_checkAck.TabIndex = 39;
            this.checkBox_checkAck.Text = "장비 응답 확인";
            this.checkBox_checkAck.UseVisualStyleBackColor = true;
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1200, 746);
            this.Controls.Add(this.checkBox_checkAck);
            this.Controls.Add(this.buttonLocal);
            this.Controls.Add(this.buttonBroadcast);
            this.Controls.Add(this.buttonGPIO);
            this.Controls.Add(this.label6);
            this.Controls.Add(this.label5);
            this.Controls.Add(this.textBox_recvText);
            this.Controls.Add(this.button_closeMyIP);
            this.Controls.Add(this.button_openMyIP);
            this.Controls.Add(this.combobox_myIP);
            this.Controls.Add(this.label4);
            this.Controls.Add(this.button_delRemoteIP);
            this.Controls.Add(this.textBox_remoteIP);
            this.Controls.Add(this.button_addRemoteIP);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.listView_remoteIP);
            this.Controls.Add(this.buttonTest);
            this.Controls.Add(this.buttonCall);
            this.Controls.Add(this.buttonChDown);
            this.Controls.Add(this.buttonChUp);
            this.Controls.Add(this.button_search);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.listView_vhfCh);
            this.Controls.Add(this.textBoxReceived);
            this.Controls.Add(this.textBoxSent);
            this.Controls.Add(this.textBoxInput);
            this.Controls.Add(this.buttonOpen);
            this.Controls.Add(this.buttonClose);
            this.Controls.Add(this.buttonWrite);
            this.Controls.Add(this.buttonPowerOn);
            this.Controls.Add(this.labelReceived);
            this.Controls.Add(this.labelSent);
            this.Controls.Add(this.labelInput);
            this.Controls.Add(this.comboBoxPort);
            this.Controls.Add(this.comboBoxBaud);
            this.Controls.Add(this.labelPort);
            this.Controls.Add(this.labelBaud);
            this.Controls.Add(this.textBoxStatus);
            this.Controls.Add(this.textBoxID1);
            this.Controls.Add(this.textBoxID2);
            this.Controls.Add(this.labelID1);
            this.Controls.Add(this.labelID2);
            this.Controls.Add(this.checkBoxChangeCh);
            this.Controls.Add(this.textBoxInput2);
            this.Controls.Add(this.checkBoxScheduleEnable);
            this.Controls.Add(this.dateTimePickerSchedule);
            this.Controls.Add(this.labelUdpListenStatus);
            this.Controls.Add(this.textBox_udpListenStatus);
            this.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.Name = "Form1";
            this.Text = "Serial HEX 통신";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.Form1_FormClosing);
            this.Load += new System.EventHandler(this.Form1_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        private System.Windows.Forms.ListView listView_vhfCh;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Button button_search;
        private System.Windows.Forms.Button buttonChUp;
        private System.Windows.Forms.Button buttonCall;
        private System.Windows.Forms.Button buttonTest;
        private System.Windows.Forms.ListView listView_remoteIP;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.TextBox textBox_remoteIP;
        private System.Windows.Forms.Button button_addRemoteIP;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Button button_delRemoteIP;
        private System.Windows.Forms.ComboBox combobox_myIP;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.Button button_openMyIP;
        private System.Windows.Forms.Button button_closeMyIP;
        private System.Windows.Forms.TextBox textBox_udpListenStatus;
        private System.Windows.Forms.Label labelUdpListenStatus;
        private System.Windows.Forms.TextBox textBox_recvText;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.DateTimePicker dateTimePickerSchedule;
        private System.Windows.Forms.CheckBox checkBoxScheduleEnable;
        private System.Windows.Forms.CheckBox checkBoxChangeCh;
        private System.Windows.Forms.TextBox textBoxInput2;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.Button buttonGPIO;
        private System.Windows.Forms.Button buttonBroadcast;
        private System.Windows.Forms.Button buttonLocal;
        private System.Windows.Forms.Button buttonChDown;
        private System.Windows.Forms.CheckBox checkBox_checkAck;

        #endregion

        // private System.Windows.Forms.Button buttonPowerOn;
        // 컨트롤 선언만 남기고, 생성 및 배치는 Form1.cs에서 직접 처리
        // 컨트롤 선언 제거: Form1.cs에서 직접 선언
    }
}

