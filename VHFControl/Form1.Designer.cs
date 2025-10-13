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
            this.checkBoxHexSend = new System.Windows.Forms.CheckBox();
            this.textBoxID1 = new System.Windows.Forms.TextBox();
            this.textBoxID2 = new System.Windows.Forms.TextBox();
            this.labelID1 = new System.Windows.Forms.Label();
            this.labelID2 = new System.Windows.Forms.Label();
            this.SuspendLayout();

            // textBoxReceived
            this.textBoxReceived.Location = new System.Drawing.Point(20, 105);
            this.textBoxReceived.Multiline = true;
            this.textBoxReceived.ReadOnly = true;
            this.textBoxReceived.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.textBoxReceived.Size = new System.Drawing.Size(400, 380);
            this.textBoxReceived.Font = new System.Drawing.Font("Consolas", 10);

            // textBoxSent
            this.textBoxSent.Location = new System.Drawing.Point(460, 105);
            this.textBoxSent.Multiline = true;
            this.textBoxSent.ReadOnly = true;
            this.textBoxSent.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.textBoxSent.Size = new System.Drawing.Size(400, 380);
            this.textBoxSent.Font = new System.Drawing.Font("Consolas", 10);

            // textBoxInput
            this.textBoxInput.Location = new System.Drawing.Point(100, 495);
            this.textBoxInput.Size = new System.Drawing.Size(640, 30);
            this.textBoxInput.Font = new System.Drawing.Font("Consolas", 10);

            // buttonOpen
            this.buttonOpen.Location = new System.Drawing.Point(400, 35);
            this.buttonOpen.Size = new System.Drawing.Size(80, 28);
            this.buttonOpen.Text = "열기";
            this.buttonOpen.Click += new System.EventHandler(this.buttonOpen_Click);

            // buttonClose
            this.buttonClose.Location = new System.Drawing.Point(490, 35);
            this.buttonClose.Size = new System.Drawing.Size(80, 28);
            this.buttonClose.Text = "닫기";
            this.buttonClose.Click += new System.EventHandler(this.buttonClose_Click);

            // buttonWrite
            this.buttonWrite.Location = new System.Drawing.Point(760, 495);
            this.buttonWrite.Size = new System.Drawing.Size(100, 30);
            this.buttonWrite.Text = "입력";
            this.buttonWrite.Click += new System.EventHandler(this.buttonWrite_Click);

            // buttonPowerOn
            this.buttonPowerOn.Location = new System.Drawing.Point(760, 535);
            this.buttonPowerOn.Size = new System.Drawing.Size(190, 30);
            this.buttonPowerOn.Text = "PowerOn";
            this.buttonPowerOn.Click += new System.EventHandler(this.buttonPowerOn_Click);

            // labelReceived
            this.labelReceived.Location = new System.Drawing.Point(20, 80);
            this.labelReceived.Size = new System.Drawing.Size(120, 20);
            this.labelReceived.Text = "수신값 (HEX)";

            // labelSent
            this.labelSent.Location = new System.Drawing.Point(460, 80);
            this.labelSent.Size = new System.Drawing.Size(120, 20);
            this.labelSent.Text = "송신값 (HEX)";

            // labelInput
            this.labelInput.Location = new System.Drawing.Point(20, 500);
            this.labelInput.Size = new System.Drawing.Size(80, 20);
            this.labelInput.Text = "입력 데이터";

            // comboBoxPort
            this.comboBoxPort.Location = new System.Drawing.Point(90, 37);
            this.comboBoxPort.Size = new System.Drawing.Size(100, 24);
            this.comboBoxPort.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;

            // comboBoxBaud
            this.comboBoxBaud.Location = new System.Drawing.Point(280, 37);
            this.comboBoxBaud.Size = new System.Drawing.Size(100, 24);
            this.comboBoxBaud.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxBaud.Items.AddRange(new object[] { "4800", "9600", "38400", "115200" });
            this.comboBoxBaud.SelectedIndex = 0;

            // labelPort
            this.labelPort.Location = new System.Drawing.Point(20, 40);
            this.labelPort.Size = new System.Drawing.Size(70, 20);
            this.labelPort.Text = "COM Port";

            // labelBaud
            this.labelBaud.Location = new System.Drawing.Point(210, 40);
            this.labelBaud.Size = new System.Drawing.Size(70, 20);
            this.labelBaud.Text = "Baudrate";

            // textBoxStatus
            this.textBoxStatus.Location = new System.Drawing.Point(580, 35);
            this.textBoxStatus.Size = new System.Drawing.Size(370, 28);
            this.textBoxStatus.ReadOnly = true;
            this.textBoxStatus.Font = new System.Drawing.Font("Consolas", 10);
            this.textBoxStatus.ForeColor = System.Drawing.Color.Blue;

            // checkBoxHexSend
            this.checkBoxHexSend.Location = new System.Drawing.Point(100, 535);
            this.checkBoxHexSend.Size = new System.Drawing.Size(140, 24);
            this.checkBoxHexSend.Text = "HEX 배열로 송신";

            // textBoxID1
            this.textBoxID1.Location = new System.Drawing.Point(660, 460);
            this.textBoxID1.Size = new System.Drawing.Size(40, 30);
            this.textBoxID1.Font = new System.Drawing.Font("Consolas", 10);

            // textBoxID2
            this.textBoxID2.Location = new System.Drawing.Point(770, 460);
            this.textBoxID2.Size = new System.Drawing.Size(40, 30);
            this.textBoxID2.Font = new System.Drawing.Font("Consolas", 10);

            // labelID1
            this.labelID1.Location = new System.Drawing.Point(600, 460);
            this.labelID1.Size = new System.Drawing.Size(50, 30);
            this.labelID1.Text = "ID1(HEX)";

            // labelID2
            this.labelID2.Location = new System.Drawing.Point(710, 460);
            this.labelID2.Size = new System.Drawing.Size(50, 30);
            this.labelID2.Text = "ID2(HEX)";

            // Form1
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1200, 800);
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
            this.Controls.Add(this.checkBoxHexSend);
            this.Controls.Add(this.textBoxID1);
            this.Controls.Add(this.textBoxID2);
            this.Controls.Add(this.labelID1);
            this.Controls.Add(this.labelID2);
            this.Name = "Form1";
            this.Text = "Serial HEX 통신";
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        // private System.Windows.Forms.Button buttonPowerOn;
        // 컨트롤 선언만 남기고, 생성 및 배치는 Form1.cs에서 직접 처리
        // 컨트롤 선언 제거: Form1.cs에서 직접 선언
    }
}

