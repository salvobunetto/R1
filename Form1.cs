using R1KeyboardEmulator.Services;
using System.Diagnostics;

namespace R1KeyboardEmulator
{
    public partial class Form1 : Form
    {
        private const int ExpandedClientHeight = 391;
        private const int CollapsedClientHeight = 280;
        private const int ExpandedTabHeight = 343;
        private const int CollapsedTabHeight = 232;
        private const int ReadFeedbackIntervalMs = 120;
        private const int ReadFeedbackTicks = 7;

        private static readonly Color ReadFeedbackIdleColor = Color.White;
        private static readonly Color ReadFeedbackActiveColor = Color.FromArgb(34, 197, 94);

        private R1Device? _device;
        private R1DeviceMonitor? _monitor;
        private readonly System.Windows.Forms.Timer _lastReadClearTimer;
        private readonly System.Windows.Forms.Timer _readFeedbackTimer;
        private int _readFeedbackTick;
        private bool _logVisible;
        private bool _loadingSettings;

        public Form1()
        {
            InitializeComponent();
            _lastReadClearTimer = new System.Windows.Forms.Timer
            {
                Interval = 60_000
            };
            _lastReadClearTimer.Tick += lastReadClearTimer_Tick;
            _readFeedbackTimer = new System.Windows.Forms.Timer
            {
                Interval = ReadFeedbackIntervalMs
            };
            _readFeedbackTimer.Tick += readFeedbackTimer_Tick;
            LoadSettingsToUi();
            ApplyWindowIcon();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            ConnectReader();
        }

        void ConnectReader()
        {
            if (_device != null)
                return;

            _device = new R1Device
            {
                KeyboardEnabledForUHF = true,
                KeyboardEnabledForNFC = true,
                ForceUppercase = true,
            };

            _device.UhfTagRead += (s, eTag) =>
            {
                Debug.WriteLine("UHF: " + eTag.EPC);
                try { TypeText(eTag.EPC); }
                catch (Exception ex) { Debug.WriteLine("UHF keyboard error: " + ex.Message); }
                AppendLog("RFID", eTag.EPC);
            };

            _device.NfcTagRead += (s, eNfc) =>
            {
                Debug.WriteLine("NFC: " + eNfc.UID);
                string uid = string.Concat("C", eNfc.UID);
                try { TypeText(uid); }
                catch (Exception ex) { Debug.WriteLine("NFC keyboard error: " + ex.Message); }
                AppendLog("NFC", uid);
            };

            _device.ConnectionChanged += (s, e) => SetStatus(BuildStatusText());

            ApplyReaderOptions();

            if (_device.Connect())
            {
                _device.StartEnabledModules();
                SetStatus("R1 connesso");
            }
            else
            {
                SetStatus("R1 non connesso, riconnessione automatica attiva");
            }

            _monitor = new R1DeviceMonitor(_device);
            _monitor.Start();
        }

        public static void TypeText(string text, bool appendEnter = true)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            SendKeys.SendWait(text);

            if (appendEnter)
                SendKeys.SendWait("{ENTER}");
        }

        private void ApplyReaderOptions()
        {
            if (_device == null)
                return;

            ApplyReaderDelayOptions();
            _device.SetUhfEnabled(checkBoxRfid.Checked);
            _device.SetNfcEnabled(checkBoxNfc.Checked);
            SetStatus(BuildStatusText());
        }

        private void ApplyReaderDelayOptions()
        {
            if (_device == null)
                return;

            _device.UhfPollIntervalMs = (int)numericRfidPollDelay.Value;
            _device.NfcPollIntervalMs = (int)numericNfcPollDelay.Value;
            _device.UhfRepeatSuppressMs = (int)numericRfidRepeatDelay.Value;
            _device.NfcRepeatSuppressMs = (int)numericNfcRepeatDelay.Value;
        }

        private void LoadSettingsToUi()
        {
            _loadingSettings = true;

            try
            {
                ApplySettingsToUi(ReaderSettingsStore.Load());
            }
            finally
            {
                _loadingSettings = false;
            }
        }

        private void ApplySettingsToUi(ReaderSettings settings)
        {
            checkBoxRfid.Checked = settings.RfidEnabled;
            checkBoxNfc.Checked = settings.NfcEnabled;
            SetNumericValue(numericRfidPollDelay, settings.RfidPollDelayMs);
            SetNumericValue(numericNfcPollDelay, settings.NfcPollDelayMs);
            SetNumericValue(numericRfidRepeatDelay, settings.RfidRepeatDelayMs);
            SetNumericValue(numericNfcRepeatDelay, settings.NfcRepeatDelayMs);
        }

        private ReaderSettings BuildCurrentSettings()
        {
            return new ReaderSettings
            {
                RfidEnabled = checkBoxRfid.Checked,
                NfcEnabled = checkBoxNfc.Checked,
                RfidPollDelayMs = (int)numericRfidPollDelay.Value,
                NfcPollDelayMs = (int)numericNfcPollDelay.Value,
                RfidRepeatDelayMs = (int)numericRfidRepeatDelay.Value,
                NfcRepeatDelayMs = (int)numericNfcRepeatDelay.Value
            };
        }

        private void SaveCurrentSettings()
        {
            if (_loadingSettings)
                return;

            try
            {
                ReaderSettingsStore.Save(BuildCurrentSettings());
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Settings save error: " + ex.Message);
            }
        }

        private static void SetNumericValue(NumericUpDown numeric, int value)
        {
            decimal clampedValue = Math.Min(Math.Max(value, numeric.Minimum), numeric.Maximum);
            numeric.Value = clampedValue;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _lastReadClearTimer.Dispose();
            _readFeedbackTimer.Dispose();
            _monitor?.Dispose();
            _device?.Dispose();
            base.OnFormClosing(e);
        }

        private void ApplyWindowIcon()
        {
            string iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "r1keyboard.ico");

            if (!File.Exists(iconPath))
                return;

            try
            {
                using Icon icon = new(iconPath);
                Icon = (Icon)icon.Clone();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Icon load error: " + ex.Message);
            }
        }

        private void checkBoxRfid_CheckedChanged(object sender, EventArgs e)
        {
            _device?.SetUhfEnabled(checkBoxRfid.Checked);
            SaveCurrentSettings();
            SetStatus(BuildStatusText());
        }

        private void checkBoxNfc_CheckedChanged(object sender, EventArgs e)
        {
            _device?.SetNfcEnabled(checkBoxNfc.Checked);
            SaveCurrentSettings();
            SetStatus(BuildStatusText());
        }

        private void readingDelay_ValueChanged(object sender, EventArgs e)
        {
            ApplyReaderDelayOptions();
            SaveCurrentSettings();
        }

        private void buttonResetSettings_Click(object sender, EventArgs e)
        {
            _loadingSettings = true;

            try
            {
                ApplySettingsToUi(ReaderSettings.CreateDefault());
            }
            finally
            {
                _loadingSettings = false;
            }

            ApplyReaderOptions();
            SaveCurrentSettings();
            SetStatus("Impostazioni ripristinate");
        }

        private string BuildStatusText()
        {
            string connection = _device?.IsConnected == true ? "Connesso" : "In attesa del lettore";
            string rfid = checkBoxRfid.Checked ? "RFID attivo" : "RFID disattivato";
            string nfc = checkBoxNfc.Checked ? "NFC attivo" : "NFC disattivato";
            return $"{connection} - {rfid} - {nfc}";
        }

        private void SetStatus(string message)
        {
            if (Disposing || IsDisposed)
                return;

            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(() => SetStatus(message))); }
                catch (InvalidOperationException) { }
                return;
            }

            labelStatus.Text = message;
        }

        private void AppendLog(string source, string value)
        {
            if (Disposing || IsDisposed)
                return;

            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(() => AppendLog(source, value))); }
                catch (InvalidOperationException) { }
                return;
            }

            textBoxLastRead.Text = value;
            buttonCopyLastRead.Enabled = !string.IsNullOrWhiteSpace(value);
            RestartLastReadClearTimer();
            AddHistoryEntry(source, value);
            StartReadFeedback();
        }

        private void RestartLastReadClearTimer()
        {
            _lastReadClearTimer.Stop();
            _lastReadClearTimer.Start();
        }

        private void AddHistoryEntry(string source, string value)
        {
            string type = source.Equals("NFC", StringComparison.OrdinalIgnoreCase) ? "NFC" : "RFID";

            var item = new ListViewItem(DateTime.Now.ToString("HH:mm:ss"));
            item.SubItems.Add(type);
            item.SubItems.Add(value);
            item.ToolTipText = value;

            listViewReadHistory.Items.Insert(0, item);

            while (listViewReadHistory.Items.Count > 250)
                listViewReadHistory.Items.RemoveAt(listViewReadHistory.Items.Count - 1);
        }

        private void lastReadClearTimer_Tick(object? sender, EventArgs e)
        {
            _lastReadClearTimer.Stop();
            textBoxLastRead.Clear();
            buttonCopyLastRead.Enabled = false;
        }

        private void StartReadFeedback()
        {
            _readFeedbackTimer.Stop();
            _readFeedbackTick = 0;
            panelReadFeedback.BackColor = ReadFeedbackActiveColor;
            _readFeedbackTimer.Start();
        }

        private void readFeedbackTimer_Tick(object? sender, EventArgs e)
        {
            _readFeedbackTick++;

            if (_readFeedbackTick >= ReadFeedbackTicks)
            {
                _readFeedbackTimer.Stop();
                panelReadFeedback.BackColor = ReadFeedbackIdleColor;
                return;
            }

            panelReadFeedback.BackColor = _readFeedbackTick % 2 == 0
                ? ReadFeedbackActiveColor
                : ReadFeedbackIdleColor;
        }

        private void buttonCopyLastRead_Click(object sender, EventArgs e)
        {
            string value = textBoxLastRead.Text;

            if (string.IsNullOrWhiteSpace(value))
                return;

            try
            {
                Clipboard.SetText(value);
                SetStatus($"Copiato: {value}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Clipboard error: " + ex.Message);
                SetStatus("Copia non riuscita");
            }
        }

        private void buttonToggleLog_Click(object sender, EventArgs e)
        {
            SetLogVisible(!_logVisible);
        }

        private void SetLogVisible(bool visible)
        {
            _logVisible = visible;
            tabControlMain.Height = visible ? ExpandedTabHeight : CollapsedTabHeight;
            listViewReadHistory.Visible = visible;
            listViewReadHistory.Height = visible ? 172 : 86;
            buttonToggleLog.Text = visible ? "Nascondi" : "Mostra storico";
            ClientSize = new Size(ClientSize.Width, visible ? ExpandedClientHeight : CollapsedClientHeight);
        }
    }
}
