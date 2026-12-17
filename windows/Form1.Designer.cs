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
            tabPageServiceLog = new TabPage();
            textBoxServiceLog = new RichTextBox();
            listViewReadHistory = new ListView();
            columnReadTime = new ColumnHeader();
            columnReadType = new ColumnHeader();
            columnReadCode = new ColumnHeader();
            panelReadFeedback = new Panel();
            checkBoxRfid = new CheckBox();
            checkBoxNfc = new CheckBox();
            labelStatus = new Label();
            buttonConnectService = new Button();
            buttonDisconnectService = new Button();
            buttonRestartService = new Button();
            labelLastRead = new Label();
            textBoxLastRead = new TextBox();
            buttonCopyLastRead = new Button();
            buttonToggleLog = new Button();
            buttonResetSettings = new Button();
            tabControlMain.SuspendLayout();
            tabPageReader.SuspendLayout();
            tabPageSettings.SuspendLayout();
            tabPageServiceLog.SuspendLayout();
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
            tabControlMain.Controls.Add(tabPageServiceLog);
            tabControlMain.Location = new Point(12, 36);
            tabControlMain.Name = "tabControlMain";
            tabControlMain.SelectedIndex = 0;
            tabControlMain.Size = new Size(411, 272);
            tabControlMain.TabIndex = 1;
            // 
            // tabPageReader
            // 
            tabPageReader.Controls.Add(buttonToggleLog);
            tabPageReader.Controls.Add(buttonCopyLastRead);
            tabPageReader.Controls.Add(textBoxLastRead);
            tabPageReader.Controls.Add(labelLastRead);
            tabPageReader.Controls.Add(labelStatus);
            tabPageReader.Controls.Add(buttonConnectService);
            tabPageReader.Controls.Add(buttonDisconnectService);
            tabPageReader.Controls.Add(buttonRestartService);
            tabPageReader.Controls.Add(panelReadFeedback);
            tabPageReader.Controls.Add(listViewReadHistory);
            tabPageReader.Location = new Point(4, 24);
            tabPageReader.Name = "tabPageReader";
            tabPageReader.Padding = new Padding(3);
            tabPageReader.Size = new Size(403, 244);
            tabPageReader.TabIndex = 0;
            tabPageReader.Text = "Lettura";
            tabPageReader.UseVisualStyleBackColor = true;
            // 
            // tabPageSettings
            // 
            tabPageSettings.Controls.Add(buttonResetSettings);
            tabPageSettings.Controls.Add(checkBoxNfc);
            tabPageSettings.Controls.Add(checkBoxRfid);
            tabPageSettings.Location = new Point(4, 24);
            tabPageSettings.Name = "tabPageSettings";
            tabPageSettings.Padding = new Padding(3);
            tabPageSettings.Size = new Size(403, 244);
            tabPageSettings.TabIndex = 1;
            tabPageSettings.Text = "Impostazioni";
            tabPageSettings.UseVisualStyleBackColor = true;
            //
            // tabPageServiceLog
            //
            tabPageServiceLog.Controls.Add(textBoxServiceLog);
            tabPageServiceLog.Name = "tabPageServiceLog";
            tabPageServiceLog.Padding = new Padding(8);
            tabPageServiceLog.Text = "Log servizio";
            tabPageServiceLog.UseVisualStyleBackColor = true;
            //
            // textBoxServiceLog
            //
            textBoxServiceLog.AccessibleName = "Log servizio R1";
            textBoxServiceLog.BackColor = SystemColors.Window;
            textBoxServiceLog.DetectUrls = false;
            textBoxServiceLog.Dock = DockStyle.Fill;
            textBoxServiceLog.Name = "textBoxServiceLog";
            textBoxServiceLog.ReadOnly = true;
            textBoxServiceLog.TabIndex = 0;
            // 
            // listViewReadHistory
            // 
            listViewReadHistory.Columns.AddRange(new ColumnHeader[] { columnReadTime, columnReadType, columnReadCode });
            listViewReadHistory.FullRowSelect = true;
            listViewReadHistory.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            listViewReadHistory.HideSelection = false;
            listViewReadHistory.Location = new Point(8, 175);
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
            panelReadFeedback.Location = new Point(8, 78);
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
            // buttonConnectService
            //
            buttonConnectService.Enabled = false;
            buttonConnectService.Location = new Point(8, 38);
            buttonConnectService.Name = "buttonConnectService";
            buttonConnectService.Size = new Size(95, 29);
            buttonConnectService.TabIndex = 0;
            buttonConnectService.Text = "Connetti";
            buttonConnectService.UseVisualStyleBackColor = true;
            buttonConnectService.Click += buttonConnectService_Click;
            //
            // buttonDisconnectService
            //
            buttonDisconnectService.Enabled = false;
            buttonDisconnectService.Location = new Point(109, 38);
            buttonDisconnectService.Name = "buttonDisconnectService";
            buttonDisconnectService.Size = new Size(95, 29);
            buttonDisconnectService.TabIndex = 1;
            buttonDisconnectService.Text = "Disconnetti";
            buttonDisconnectService.UseVisualStyleBackColor = true;
            buttonDisconnectService.Click += buttonDisconnectService_Click;
            //
            // buttonRestartService
            //
            buttonRestartService.Enabled = false;
            buttonRestartService.Location = new Point(210, 38);
            buttonRestartService.Name = "buttonRestartService";
            buttonRestartService.Size = new Size(125, 29);
            buttonRestartService.TabIndex = 2;
            buttonRestartService.Text = "Riavvia servizio";
            buttonRestartService.UseVisualStyleBackColor = true;
            buttonRestartService.Click += buttonRestartService_Click;
            // 
            // labelLastRead
            // 
            labelLastRead.AutoSize = true;
            labelLastRead.Location = new Point(8, 93);
            labelLastRead.Name = "labelLastRead";
            labelLastRead.Size = new Size(77, 15);
            labelLastRead.TabIndex = 4;
            labelLastRead.Text = "Ultima lettura";
            // 
            // textBoxLastRead
            // 
            textBoxLastRead.Location = new Point(8, 112);
            textBoxLastRead.Name = "textBoxLastRead";
            textBoxLastRead.ReadOnly = true;
            textBoxLastRead.Size = new Size(288, 23);
            textBoxLastRead.TabIndex = 5;
            // 
            // buttonCopyLastRead
            // 
            buttonCopyLastRead.Enabled = false;
            buttonCopyLastRead.Location = new Point(302, 111);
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
            buttonToggleLog.Location = new Point(298, 144);
            buttonToggleLog.Name = "buttonToggleLog";
            buttonToggleLog.Size = new Size(97, 25);
            buttonToggleLog.TabIndex = 16;
            buttonToggleLog.TabStop = false;
            buttonToggleLog.Text = "Mostra storico";
            buttonToggleLog.UseVisualStyleBackColor = true;
            buttonToggleLog.Click += buttonToggleLog_Click;
            // 
            // 
            // 
            // 
            // 
            // 
            // 
            // 
            // 
            // 
            // 
            // 
            // 
            // 
            // 
            // 
            // 
            // 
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
            ClientSize = new Size(435, 320);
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
            tabPageServiceLog.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label label1;
        private TabControl tabControlMain;
        private TabPage tabPageReader;
        private TabPage tabPageSettings;
        private TabPage tabPageServiceLog;
        private RichTextBox textBoxServiceLog;
        private ListView listViewReadHistory;
        private ColumnHeader columnReadTime;
        private ColumnHeader columnReadType;
        private ColumnHeader columnReadCode;
        private Panel panelReadFeedback;
        private CheckBox checkBoxRfid;
        private CheckBox checkBoxNfc;
        private Label labelStatus;
        private Button buttonConnectService;
        private Button buttonDisconnectService;
        private Button buttonRestartService;
        private Label labelLastRead;
        private TextBox textBoxLastRead;
        private Button buttonCopyLastRead;
        private Button buttonToggleLog;
        private Button buttonResetSettings;
    }
}
