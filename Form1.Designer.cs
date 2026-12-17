namespace R1KeyboardEmulator
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            label1 = new Label();
            tabControlMain = new TabControl();
            tabPageReader = new TabPage();
            tabPageSettings = new TabPage();
            listViewReadHistory = new ListView();
            columnReadTime = new ColumnHeader();
            columnReadType = new ColumnHeader();
            columnReadCode = new ColumnHeader();
            panelReadFeedback = new Panel();
            checkBoxRfid = new CheckBox();
            checkBoxNfc = new CheckBox();
            labelStatus = new Label();
            labelLastRead = new Label();
            textBoxLastRead = new TextBox();
            buttonCopyLastRead = new Button();
            buttonToggleLog = new Button();
            groupBoxReadingDelays = new GroupBox();
            labelRfidPollDelay = new Label();
            numericRfidPollDelay = new NumericUpDown();
            labelNfcPollDelay = new Label();
            numericNfcPollDelay = new NumericUpDown();
            labelRfidRepeatDelay = new Label();
            numericRfidRepeatDelay = new NumericUpDown();
            labelNfcRepeatDelay = new Label();
            numericNfcRepeatDelay = new NumericUpDown();
            buttonResetSettings = new Button();
            tabControlMain.SuspendLayout();
            tabPageReader.SuspendLayout();
            tabPageSettings.SuspendLayout();
            groupBoxReadingDelays.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)numericRfidPollDelay).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numericNfcPollDelay).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numericRfidRepeatDelay).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numericNfcRepeatDelay).BeginInit();
            SuspendLayout();
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            label1.Location = new Point(12, 9);
            label1.Name = "label1";
            label1.Size = new Size(170, 19);
            label1.TabIndex = 0;
            label1.Text = "R1 Keyboard Emulator";
            // 
            // tabControlMain
            // 
            tabControlMain.Controls.Add(tabPageReader);
            tabControlMain.Controls.Add(tabPageSettings);
            tabControlMain.Location = new Point(12, 36);
            tabControlMain.Name = "tabControlMain";
            tabControlMain.SelectedIndex = 0;
            tabControlMain.Size = new Size(411, 232);
            tabControlMain.TabIndex = 1;
            // 
            // tabPageReader
            // 
            tabPageReader.Controls.Add(buttonToggleLog);
            tabPageReader.Controls.Add(buttonCopyLastRead);
            tabPageReader.Controls.Add(textBoxLastRead);
            tabPageReader.Controls.Add(labelLastRead);
            tabPageReader.Controls.Add(labelStatus);
            tabPageReader.Controls.Add(panelReadFeedback);
            tabPageReader.Controls.Add(listViewReadHistory);
            tabPageReader.Location = new Point(4, 24);
            tabPageReader.Name = "tabPageReader";
            tabPageReader.Padding = new Padding(3);
            tabPageReader.Size = new Size(403, 204);
            tabPageReader.TabIndex = 0;
            tabPageReader.Text = "Lettura";
            tabPageReader.UseVisualStyleBackColor = true;
            // 
            // tabPageSettings
            // 
            tabPageSettings.Controls.Add(buttonResetSettings);
            tabPageSettings.Controls.Add(groupBoxReadingDelays);
            tabPageSettings.Controls.Add(checkBoxNfc);
            tabPageSettings.Controls.Add(checkBoxRfid);
            tabPageSettings.Location = new Point(4, 24);
            tabPageSettings.Name = "tabPageSettings";
            tabPageSettings.Padding = new Padding(3);
            tabPageSettings.Size = new Size(403, 204);
            tabPageSettings.TabIndex = 1;
            tabPageSettings.Text = "Impostazioni";
            tabPageSettings.UseVisualStyleBackColor = true;
            // 
            // listViewReadHistory
            // 
            listViewReadHistory.Columns.AddRange(new ColumnHeader[] { columnReadTime, columnReadType, columnReadCode });
            listViewReadHistory.FullRowSelect = true;
            listViewReadHistory.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            listViewReadHistory.HideSelection = false;
            listViewReadHistory.Location = new Point(8, 135);
            listViewReadHistory.MultiSelect = false;
            listViewReadHistory.Name = "listViewReadHistory";
            listViewReadHistory.Size = new Size(387, 86);
            listViewReadHistory.TabIndex = 17;
            listViewReadHistory.UseCompatibleStateImageBehavior = false;
            listViewReadHistory.View = View.Details;
            listViewReadHistory.Visible = false;
            // 
            // columnReadTime
            // 
            columnReadTime.Text = "Ora";
            columnReadTime.Width = 82;
            // 
            // columnReadType
            // 
            columnReadType.Text = "Tipo";
            columnReadType.Width = 64;
            // 
            // columnReadCode
            // 
            columnReadCode.Text = "Codice letto";
            columnReadCode.Width = 225;
            // 
            // panelReadFeedback
            // 
            panelReadFeedback.BackColor = Color.White;
            panelReadFeedback.BorderStyle = BorderStyle.FixedSingle;
            panelReadFeedback.Location = new Point(8, 38);
            panelReadFeedback.Name = "panelReadFeedback";
            panelReadFeedback.Size = new Size(387, 8);
            panelReadFeedback.TabIndex = 18;
            // 
            // checkBoxRfid
            // 
            checkBoxRfid.AutoSize = true;
            checkBoxRfid.Checked = true;
            checkBoxRfid.CheckState = CheckState.Checked;
            checkBoxRfid.Location = new Point(16, 16);
            checkBoxRfid.Name = "checkBoxRfid";
            checkBoxRfid.Size = new Size(84, 19);
            checkBoxRfid.TabIndex = 1;
            checkBoxRfid.Text = "RFID (UHF)";
            checkBoxRfid.UseVisualStyleBackColor = true;
            checkBoxRfid.CheckedChanged += checkBoxRfid_CheckedChanged;
            // 
            // checkBoxNfc
            // 
            checkBoxNfc.AutoSize = true;
            checkBoxNfc.Checked = true;
            checkBoxNfc.CheckState = CheckState.Checked;
            checkBoxNfc.Location = new Point(121, 16);
            checkBoxNfc.Name = "checkBoxNfc";
            checkBoxNfc.Size = new Size(79, 19);
            checkBoxNfc.TabIndex = 2;
            checkBoxNfc.Text = "NFC (HF)";
            checkBoxNfc.UseVisualStyleBackColor = true;
            checkBoxNfc.CheckedChanged += checkBoxNfc_CheckedChanged;
            // 
            // labelStatus
            // 
            labelStatus.AutoEllipsis = true;
            labelStatus.Location = new Point(8, 12);
            labelStatus.Name = "labelStatus";
            labelStatus.Size = new Size(387, 23);
            labelStatus.TabIndex = 3;
            labelStatus.Text = "Avvio...";
            // 
            // labelLastRead
            // 
            labelLastRead.AutoSize = true;
            labelLastRead.Location = new Point(8, 53);
            labelLastRead.Name = "labelLastRead";
            labelLastRead.Size = new Size(77, 15);
            labelLastRead.TabIndex = 4;
            labelLastRead.Text = "Ultima lettura";
            // 
            // textBoxLastRead
            // 
            textBoxLastRead.Location = new Point(8, 72);
            textBoxLastRead.Name = "textBoxLastRead";
            textBoxLastRead.ReadOnly = true;
            textBoxLastRead.Size = new Size(288, 23);
            textBoxLastRead.TabIndex = 5;
            // 
            // buttonCopyLastRead
            // 
            buttonCopyLastRead.Enabled = false;
            buttonCopyLastRead.Location = new Point(302, 71);
            buttonCopyLastRead.Name = "buttonCopyLastRead";
            buttonCopyLastRead.Size = new Size(85, 25);
            buttonCopyLastRead.TabIndex = 6;
            buttonCopyLastRead.Text = "Copia";
            buttonCopyLastRead.UseVisualStyleBackColor = true;
            buttonCopyLastRead.Click += buttonCopyLastRead_Click;
            // 
            // buttonToggleLog
            // 
            buttonToggleLog.FlatAppearance.BorderSize = 0;
            buttonToggleLog.FlatStyle = FlatStyle.Flat;
            buttonToggleLog.ForeColor = SystemColors.GrayText;
            buttonToggleLog.Location = new Point(298, 104);
            buttonToggleLog.Name = "buttonToggleLog";
            buttonToggleLog.Size = new Size(97, 25);
            buttonToggleLog.TabIndex = 16;
            buttonToggleLog.TabStop = false;
            buttonToggleLog.Text = "Mostra storico";
            buttonToggleLog.UseVisualStyleBackColor = true;
            buttonToggleLog.Click += buttonToggleLog_Click;
            // 
            // groupBoxReadingDelays
            // 
            groupBoxReadingDelays.Controls.Add(labelRfidPollDelay);
            groupBoxReadingDelays.Controls.Add(numericRfidPollDelay);
            groupBoxReadingDelays.Controls.Add(labelNfcPollDelay);
            groupBoxReadingDelays.Controls.Add(numericNfcPollDelay);
            groupBoxReadingDelays.Controls.Add(labelRfidRepeatDelay);
            groupBoxReadingDelays.Controls.Add(numericRfidRepeatDelay);
            groupBoxReadingDelays.Controls.Add(labelNfcRepeatDelay);
            groupBoxReadingDelays.Controls.Add(numericNfcRepeatDelay);
            groupBoxReadingDelays.Location = new Point(16, 48);
            groupBoxReadingDelays.Name = "groupBoxReadingDelays";
            groupBoxReadingDelays.Size = new Size(379, 87);
            groupBoxReadingDelays.TabIndex = 7;
            groupBoxReadingDelays.TabStop = false;
            groupBoxReadingDelays.Text = "Delay lettura (ms)";
            // 
            // labelRfidPollDelay
            // 
            labelRfidPollDelay.AutoSize = true;
            labelRfidPollDelay.Location = new Point(12, 24);
            labelRfidPollDelay.Name = "labelRfidPollDelay";
            labelRfidPollDelay.Size = new Size(57, 15);
            labelRfidPollDelay.TabIndex = 8;
            labelRfidPollDelay.Text = "RFID poll";
            // 
            // numericRfidPollDelay
            // 
            numericRfidPollDelay.Location = new Point(96, 22);
            numericRfidPollDelay.Maximum = 1000;
            numericRfidPollDelay.Minimum = 1;
            numericRfidPollDelay.Name = "numericRfidPollDelay";
            numericRfidPollDelay.Size = new Size(80, 23);
            numericRfidPollDelay.TabIndex = 9;
            numericRfidPollDelay.Value = 5;
            numericRfidPollDelay.ValueChanged += readingDelay_ValueChanged;
            // 
            // labelNfcPollDelay
            // 
            labelNfcPollDelay.AutoSize = true;
            labelNfcPollDelay.Location = new Point(194, 24);
            labelNfcPollDelay.Name = "labelNfcPollDelay";
            labelNfcPollDelay.Size = new Size(54, 15);
            labelNfcPollDelay.TabIndex = 10;
            labelNfcPollDelay.Text = "NFC poll";
            // 
            // numericNfcPollDelay
            // 
            numericNfcPollDelay.Location = new Point(286, 22);
            numericNfcPollDelay.Maximum = 1000;
            numericNfcPollDelay.Minimum = 1;
            numericNfcPollDelay.Name = "numericNfcPollDelay";
            numericNfcPollDelay.Size = new Size(80, 23);
            numericNfcPollDelay.TabIndex = 11;
            numericNfcPollDelay.Value = 12;
            numericNfcPollDelay.ValueChanged += readingDelay_ValueChanged;
            // 
            // labelRfidRepeatDelay
            // 
            labelRfidRepeatDelay.AutoSize = true;
            labelRfidRepeatDelay.Location = new Point(12, 55);
            labelRfidRepeatDelay.Name = "labelRfidRepeatDelay";
            labelRfidRepeatDelay.Size = new Size(72, 15);
            labelRfidRepeatDelay.TabIndex = 12;
            labelRfidRepeatDelay.Text = "RFID ripeti";
            // 
            // numericRfidRepeatDelay
            // 
            numericRfidRepeatDelay.Increment = 500;
            numericRfidRepeatDelay.Location = new Point(96, 53);
            numericRfidRepeatDelay.Maximum = 60000;
            numericRfidRepeatDelay.Minimum = 500;
            numericRfidRepeatDelay.Name = "numericRfidRepeatDelay";
            numericRfidRepeatDelay.Size = new Size(80, 23);
            numericRfidRepeatDelay.TabIndex = 13;
            numericRfidRepeatDelay.Value = 8000;
            numericRfidRepeatDelay.ValueChanged += readingDelay_ValueChanged;
            // 
            // labelNfcRepeatDelay
            // 
            labelNfcRepeatDelay.AutoSize = true;
            labelNfcRepeatDelay.Location = new Point(194, 55);
            labelNfcRepeatDelay.Name = "labelNfcRepeatDelay";
            labelNfcRepeatDelay.Size = new Size(69, 15);
            labelNfcRepeatDelay.TabIndex = 14;
            labelNfcRepeatDelay.Text = "NFC ripeti";
            // 
            // numericNfcRepeatDelay
            // 
            numericNfcRepeatDelay.Increment = 50;
            numericNfcRepeatDelay.Location = new Point(286, 53);
            numericNfcRepeatDelay.Maximum = 10000;
            numericNfcRepeatDelay.Minimum = 100;
            numericNfcRepeatDelay.Name = "numericNfcRepeatDelay";
            numericNfcRepeatDelay.Size = new Size(80, 23);
            numericNfcRepeatDelay.TabIndex = 15;
            numericNfcRepeatDelay.Value = 650;
            numericNfcRepeatDelay.ValueChanged += readingDelay_ValueChanged;
            // 
            // buttonResetSettings
            // 
            buttonResetSettings.Location = new Point(284, 146);
            buttonResetSettings.Name = "buttonResetSettings";
            buttonResetSettings.Size = new Size(111, 27);
            buttonResetSettings.TabIndex = 16;
            buttonResetSettings.Text = "Reset default";
            buttonResetSettings.UseVisualStyleBackColor = true;
            buttonResetSettings.Click += buttonResetSettings_Click;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(435, 280);
            Controls.Add(tabControlMain);
            Controls.Add(label1);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Name = "Form1";
            Text = "R1 Keyboard Emulator";
            Load += Form1_Load;
            tabControlMain.ResumeLayout(false);
            tabPageReader.ResumeLayout(false);
            tabPageReader.PerformLayout();
            tabPageSettings.ResumeLayout(false);
            tabPageSettings.PerformLayout();
            groupBoxReadingDelays.ResumeLayout(false);
            groupBoxReadingDelays.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)numericRfidPollDelay).EndInit();
            ((System.ComponentModel.ISupportInitialize)numericNfcPollDelay).EndInit();
            ((System.ComponentModel.ISupportInitialize)numericRfidRepeatDelay).EndInit();
            ((System.ComponentModel.ISupportInitialize)numericNfcRepeatDelay).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label label1;
        private TabControl tabControlMain;
        private TabPage tabPageReader;
        private TabPage tabPageSettings;
        private ListView listViewReadHistory;
        private ColumnHeader columnReadTime;
        private ColumnHeader columnReadType;
        private ColumnHeader columnReadCode;
        private Panel panelReadFeedback;
        private CheckBox checkBoxRfid;
        private CheckBox checkBoxNfc;
        private Label labelStatus;
        private Label labelLastRead;
        private TextBox textBoxLastRead;
        private Button buttonCopyLastRead;
        private Button buttonToggleLog;
        private GroupBox groupBoxReadingDelays;
        private Label labelRfidPollDelay;
        private NumericUpDown numericRfidPollDelay;
        private Label labelNfcPollDelay;
        private NumericUpDown numericNfcPollDelay;
        private Label labelRfidRepeatDelay;
        private NumericUpDown numericRfidRepeatDelay;
        private Label labelNfcRepeatDelay;
        private NumericUpDown numericNfcRepeatDelay;
        private Button buttonResetSettings;
    }
}
