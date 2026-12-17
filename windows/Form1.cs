using R1KeyboardEmulator.Services;
using R1.Retail;
using System.Diagnostics;

namespace R1KeyboardEmulator
{
    public partial class Form1 : Form
    {
        private const int ExpandedClientHeight = 431;
        private const int CollapsedClientHeight = 320;
        private const int ExpandedTabHeight = 383;
        private const int CollapsedTabHeight = 272;
        private const int ReadFeedbackIntervalMs = 120;
        private const int ReadFeedbackTicks = 7;

        private static readonly Color ReadFeedbackIdleColor = Color.White;
        private static readonly Color ReadFeedbackActiveColor = Color.FromArgb(34, 197, 94);

        private SharedReader? _device;
        private bool _closing;
        private bool _serviceRequested = true;
        private bool _serviceCommandRunning;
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
            if (_device != null || _closing)
                return;

            _device = new SharedReader((source, value) =>
            {
                if (_closing) return;
                try { TypeText(value); }
                catch (Exception ex) { Debug.WriteLine("Keyboard error: " + ex.Message); }
                AppendLog(source, value);
            }, SetStatus, AppendServiceLog);
            ApplyReaderOptions();
        }

        public static void TypeText(string text, bool appendEnter = true)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            SendKeys.SendWait(text);

            if (appendEnter)
                SendKeys.SendWait("{ENTER}");
        }

        private async void ApplyReaderOptions()
        {
            UpdateServiceButtons();
            if (_device == null || _closing || !_serviceRequested) return;
            try
            {
                if (HasReadingMode)
                    await _device.ConnectAsync(checkBoxNfc.Checked, checkBoxRfid.Checked);
                else
                {
                    await _device.DisconnectAsync();
                    SetStatus("Seleziona NFC, RFID o entrambi");
                }
            }
            catch (Exception ex) { ShowServiceError(ex); }
        }

        private bool HasReadingMode => checkBoxNfc.Checked || checkBoxRfid.Checked;

        private void UpdateServiceButtons()
        {
            bool ready = _device != null && !_serviceCommandRunning && !_closing;
            buttonConnectService.Enabled = ready && !_serviceRequested && HasReadingMode;
            buttonDisconnectService.Enabled = ready && _serviceRequested && HasReadingMode;
            buttonRestartService.Enabled = ready && _serviceRequested && HasReadingMode;
            tabPageSettings.Enabled = !_serviceCommandRunning;
        }

        private async Task RunServiceCommandAsync(Func<SharedReader, Task> command)
        {
            if (_device is not { } device || _serviceCommandRunning || _closing) return;
            _serviceCommandRunning = true;
            UpdateServiceButtons();
            try { await command(device); }
            catch (Exception ex) { ShowServiceError(ex); }
            finally
            {
                _serviceCommandRunning = false;
                UpdateServiceButtons();
            }
        }

        private async void buttonConnectService_Click(object sender, EventArgs e)
        {
            await RunServiceCommandAsync(async device =>
            {
                await device.ConnectAsync(checkBoxNfc.Checked, checkBoxRfid.Checked);
                _serviceRequested = true;
            });
        }

        private async void buttonDisconnectService_Click(object sender, EventArgs e)
        {
            await RunServiceCommandAsync(async device =>
            {
                _serviceRequested = false;
                await device.DisconnectAsync();
                SetStatus("Servizio disconnesso");
            });
        }

        private async void buttonRestartService_Click(object sender, EventArgs e)
        {
            await RunServiceCommandAsync(device => device.RestartAsync());
        }

        private void ShowServiceError(Exception ex)
        {
            AppendServiceLog(new ReaderLog(DateTimeOffset.Now, LogLevel.Error, "CommandError", ex.Message));
            SetStatus("Errore servizio R1 · vedi Log servizio");
        }

        private void AppendServiceLog(ReaderLog entry)
        {
            if (_closing || Disposing || IsDisposed) return;

            string level = entry.Level switch
            {
                LogLevel.Error => "ERRORE",
                LogLevel.Warning => "AVVISO",
                _ => "INFO",
            };
            string owner = entry.Owner is { } current
                ? $" · {current.Application}, PID {current.ProcessId}, sessione {current.AcquiredAt.ToLocalTime():dd/MM HH:mm:ss}"
                : "";
            string exit = entry.ExitCode is { } code ? $" · uscita {code}" : "";
            textBoxServiceLog.AppendText(
                $"{entry.Timestamp.ToLocalTime():HH:mm:ss} [{level}] {entry.Message}{owner}{exit}{Environment.NewLine}");

            const int maxLogLength = 48000;
            if (textBoxServiceLog.TextLength > maxLogLength)
            {
                string text = textBoxServiceLog.Text;
                int firstLine = text.IndexOf('\n', text.Length - maxLogLength);
                textBoxServiceLog.Select(0, firstLine + 1);
                textBoxServiceLog.SelectedText = "";
            }
            textBoxServiceLog.SelectionStart = textBoxServiceLog.TextLength;
            textBoxServiceLog.ScrollToCaret();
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
        }

        private ReaderSettings BuildCurrentSettings()
        {
            return new ReaderSettings
            {
                RfidEnabled = checkBoxRfid.Checked,
                NfcEnabled = checkBoxNfc.Checked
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

        protected override async void OnFormClosing(FormClosingEventArgs e)
        {
            if (_device != null || _closing)
            {
                e.Cancel = true;
                if (_closing) return;
                _closing = true;
                Enabled = false;
                await Task.Yield();
                try { await _device!.DisposeAsync(); }
                catch (Exception ex) { Debug.WriteLine("Reader stop error: " + ex.Message); }
                finally { _device = null; _closing = false; }
                Close();
                return;
            }

            _lastReadClearTimer.Dispose();
            _readFeedbackTimer.Dispose();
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
            if (!_loadingSettings) ApplyReaderOptions();
            SaveCurrentSettings();
        }

        private void checkBoxNfc_CheckedChanged(object sender, EventArgs e)
        {
            if (!_loadingSettings) ApplyReaderOptions();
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
