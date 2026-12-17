using R1KeyboardEmulator.SDK;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using UHFAPP;

namespace R1KeyboardEmulator.Services
{
    /// <summary>
    /// Lettore combinato R1: UHF (RFID) + HF (NFC) con UNA sola connessione USB.
    /// Presence-lock stile UFR: legge una sola volta per 'sessione di presenza' del tag.
    /// </summary>
    public class R1Device : IDisposable
    {
        // ================================
        // CONFIG
        // ================================
        public bool KeyboardEnabledForUHF { get; set; } = false;
        public bool KeyboardEnabledForNFC { get; set; } = false;

        public bool KeyboardAppendEnter { get; set; } = true;
        public int KeyboardDelay { get; set; } = 5;   // ms tra i tasti

        public bool ForceUppercase { get; set; } = true;

        // Timeout dopo il quale consideriamo il TAG SPARITO (IDLE) se non vediamo più letture valide
        public int UhfRemovalTimeoutMs { get; set; } = 900;
        public int NfcRemovalTimeoutMs { get; set; } = 550;
        public int UhfPollIntervalMs { get; set; } = 5;
        public int NfcPollIntervalMs { get; set; } = 12;
        public int NfcStableReadCount { get; set; } = 2;
        public int NfcRemovalMissThreshold { get; set; } = 10;
        public int NfcReadBurstAttempts { get; set; } = 2;
        public int NfcReadBurstDelayMs { get; set; } = 3;
        public int NfcCandidateTimeoutMs { get; set; } = 80;
        public int ModuleSwitchDelayMs { get; set; } = 100;
        public int CombinedPollIntervalMs { get; set; } = 35;
        public bool PreferNfcWhenCombined { get; set; } = true;
        public int CombinedNfcWindowMs { get; set; } = 160;
        public int CombinedUhfWindowMs { get; set; } = 150;
        public int CombinedRfSettleMs { get; set; } = 18;
        public int UhfDrainReadLimit { get; set; } = 24;
        public int CombinedUhfDrainReadLimit { get; set; } = 10;
        public int UhfRepeatSuppressMs { get; set; } = 8000;
        public int NfcRepeatSuppressMs { get; set; } = 650;
        public bool DisableUhfBuzzerOnConnect { get; set; } = true;
        public bool BeepOnRead { get; set; } = true;
        public int ReadBeepDurationMs { get; set; } = 55;
        public bool ApplyUhfPowerOnStart { get; set; } = true;
        public byte UhfPowerDbm { get; set; } = 30;

        // ================================
        // API interne
        // ================================
        private readonly HF14443API _hf = new();
        private readonly UHFAPI _uhf = new();
        private readonly object _apiLock = new();
        private readonly object _moduleLock = new();

        private CancellationTokenSource? _ctsUhf;
        private CancellationTokenSource? _ctsHf;
        private CancellationTokenSource? _ctsCombined;
        private Task? _taskUhf;
        private Task? _taskHf;
        private Task? _taskCombined;
        private bool _hfRfReady;
        private bool _uhfBuzzerConfigured;
        private byte? _appliedUhfPowerDbm;
        private bool _readBeepFailureLogged;

        public bool IsConnected { get; private set; }
        public bool IsUhfRunning { get; private set; }
        public bool IsNfcRunning { get; private set; }
        public bool UhfEnabled { get; private set; }
        public bool NfcEnabled { get; private set; }

        // Eventi pubblici
        public event EventHandler? ConnectionChanged;
        public event EventHandler<TagReadEventArgs>? UhfTagRead;
        public event EventHandler<NfcTagEventArgs>? NfcTagRead;

        // ================================
        // PRESENCE LOCK UHF
        // ================================
        private readonly object _uhfLock = new();
        private readonly Dictionary<string, DateTime> _activeUhfTags = new();
        private readonly Dictionary<string, DateTime> _recentUhfEmits = new();

        // ================================
        // PRESENCE LOCK NFC
        // ================================
        private readonly object _nfcLock = new();
        private string? _currentNfcTag;     // ultimo UID "attivo"
        private bool _nfcTagPresent;        // siamo in stato PRESENTE?
        private DateTime _nfcLastValidRead; // ultima volta che abbiamo visto QUEL TAG
        private string? _pendingNfcTag;
        private int _pendingNfcReadCount;
        private DateTime _pendingNfcLastRead;
        private int _nfcConsecutiveMisses;
        private string? _lastNfcEmitTag;
        private DateTime _lastNfcEmitAt;


        // ================================
        // USB CONNECT / DISCONNECT
        // ================================
        public bool Connect()
        {
            if (IsConnected)
                return true;

            bool opened;
            lock (_apiLock)
            {
                opened = _hf.OpenUsb();

                if (opened)
                {
                    ConfigureUhfBuzzerLocked();
                    _readBeepFailureLogged = false;
                }
            }

            if (!opened)
            {
                Debug.WriteLine("R1Device → USB open FAILED.");
                return false;
            }

            IsConnected = true;
            Debug.WriteLine("R1Device → USB CONNECTED.");
            ConnectionChanged?.Invoke(this, EventArgs.Empty);
            return true;
        }

        public void Disconnect()
        {
            StopCombined();
            StopUhf();
            StopNfc();

            bool wasConnected = IsConnected;

            if (IsConnected)
            {
                lock (_apiLock)
                {
                    try { _hf.CloseUsb(); } catch { }
                }
            }

            IsConnected = false;
            _hfRfReady = false;
            _uhfBuzzerConfigured = false;
            _appliedUhfPowerDbm = null;
            _readBeepFailureLogged = false;
            Debug.WriteLine("R1Device → USB DISCONNECTED.");

            if (wasConnected)
                ConnectionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Dispose() => Disconnect();

        public void SetUhfEnabled(bool enabled)
        {
            lock (_moduleLock)
            {
                KeyboardEnabledForUHF = enabled;
                if (UhfEnabled == enabled)
                    return;

                UhfEnabled = enabled;

                if (!IsConnected)
                    return;

                RefreshModuleTasks();
            }
        }

        public void SetNfcEnabled(bool enabled)
        {
            lock (_moduleLock)
            {
                KeyboardEnabledForNFC = enabled;
                if (NfcEnabled == enabled)
                    return;

                NfcEnabled = enabled;

                if (!IsConnected)
                    return;

                RefreshModuleTasks();
            }
        }

        public void StartEnabledModules()
        {
            lock (_moduleLock)
            {
                if (!IsConnected)
                    return;

                RefreshModuleTasks();
            }
        }

        private void RefreshModuleTasks()
        {
            bool hadUhfRunning = IsUhfRunning;

            if (UhfEnabled && NfcEnabled)
            {
                StopUhf();
                StopNfc();

                if (hadUhfRunning)
                    Thread.Sleep(ModuleSwitchDelayMs);

                StartCombined();
                return;
            }

            StopCombined();

            if (!UhfEnabled)
                StopUhf();

            if (NfcEnabled && hadUhfRunning)
                Thread.Sleep(ModuleSwitchDelayMs);

            if (NfcEnabled)
                StartNfc();
            else
                StopNfc();

            if (UhfEnabled)
                StartUhf();
        }

        private void StartCombined()
        {
            if (!IsConnected)
                throw new InvalidOperationException("USB non connessa.");

            StopCombined();

            ResetUhfPresence();
            _nfcTagPresent = false;
            _currentNfcTag = null;
            _pendingNfcTag = null;
            _pendingNfcReadCount = 0;
            _nfcConsecutiveMisses = 0;
            _lastNfcEmitTag = null;
            _lastNfcEmitAt = DateTime.MinValue;

            _ctsCombined = new CancellationTokenSource();
            var token = _ctsCombined.Token;

            bool hfReady;
            lock (_apiLock)
            {
                hfReady = EnsureHfReadyLocked();
            }

            if (!hfReady)
            {
                Debug.WriteLine("NFC/RFID → HF TurnOn non riuscito.");
                _ctsCombined.Dispose();
                _ctsCombined = null;
                return;
            }

            _taskCombined = Task.Run(async () =>
            {
                Debug.WriteLine("NFC/RFID → polling coordinato a priorità NFC avviato.");
                IsNfcRunning = true;
                IsUhfRunning = false;

                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        if (PreferNfcWhenCombined)
                            await PollCombinedNfcPriorityAsync(token);
                        else
                            await PollCombinedBalancedAsync(token);
                    }
                }
                catch (OperationCanceledException)
                {
                }
                finally
                {
                    lock (_apiLock)
                    {
                        try { _uhf.StopInventory(); } catch { }
                    }

                    IsNfcRunning = false;
                    IsUhfRunning = false;
                    Debug.WriteLine("NFC/RFID → polling coordinato fermato.");
                }
            });
        }

        private void StopCombined()
        {
            try
            {
                _ctsCombined?.Cancel();
                _taskCombined?.Wait(1000);
            }
            catch { }

            _ctsCombined = null;
            _taskCombined = null;
        }

        private async Task PollCombinedNfcPriorityAsync(CancellationToken token)
        {
            try
            {
                await PollNfcWindowAsync(token);
                token.ThrowIfCancellationRequested();

                if (!StartUhfInventoryForCombined())
                    return;

                try
                {
                    await Task.Delay(Math.Max(0, CombinedRfSettleMs), token);
                    await PollUhfWindowAsync(token);
                }
                finally
                {
                    StopUhfInventoryForCombined();
                }

                await Task.Delay(Math.Max(0, CombinedRfSettleMs), token);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("NFC/RFID priority polling error: " + ex.Message);
            }
        }

        private async Task PollCombinedBalancedAsync(CancellationToken token)
        {
            try
            {
                if (!IsUhfRunning)
                    StartUhfInventoryForCombined();

                PollNfcOnce();

                if (IsUhfRunning)
                    PollUhfBurst(CombinedUhfDrainReadLimit);

                await Task.Delay(CombinedPollIntervalMs, token);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("NFC/RFID balanced polling error: " + ex.Message);
            }
        }

        private async Task PollNfcWindowAsync(CancellationToken token)
        {
            var end = DateTime.UtcNow.AddMilliseconds(Math.Max(NfcPollIntervalMs, CombinedNfcWindowMs));

            do
            {
                token.ThrowIfCancellationRequested();
                PollNfcOnce();
                await Task.Delay(Math.Max(1, NfcPollIntervalMs), token);
            }
            while (DateTime.UtcNow < end);
        }

        private async Task PollUhfWindowAsync(CancellationToken token)
        {
            var end = DateTime.UtcNow.AddMilliseconds(Math.Max(UhfPollIntervalMs, CombinedUhfWindowMs));

            do
            {
                token.ThrowIfCancellationRequested();
                PollUhfBurst(CombinedUhfDrainReadLimit);
                await Task.Delay(Math.Max(1, UhfPollIntervalMs), token);
            }
            while (DateTime.UtcNow < end);
        }

        private bool StartUhfInventoryForCombined()
        {
            lock (_apiLock)
            {
                ConfigureUhfPower();
                ConfigureUhfBuzzerLocked();

                if (!_uhf.StartInventory())
                {
                    IsUhfRunning = false;
                    Debug.WriteLine("NFC/RFID → UHF inventory non avviato nella finestra RFID.");
                    return false;
                }

                IsUhfRunning = true;
                return true;
            }
        }

        private void StopUhfInventoryForCombined()
        {
            lock (_apiLock)
            {
                try { _uhf.StopInventory(); } catch { }
            }

            IsUhfRunning = false;
            CheckUhfRemoval();
        }

        private bool EnsureHfReadyLocked()
        {
            if (_hfRfReady)
                return true;

            _hfRfReady = _hf.TurnOn();
            return _hfRfReady;
        }

        private void ConfigureUhfBuzzerLocked()
        {
            if (!DisableUhfBuzzerOnConnect || _uhfBuzzerConfigured)
                return;

            if (!_uhf.SetBuzzer(enabled: false))
            {
                Debug.WriteLine("UHF → buzzer automatico non disattivato.");
                return;
            }

            _uhfBuzzerConfigured = true;
        }

        private void ConfigureUhfPower()
        {
            if (!ApplyUhfPowerOnStart)
                return;

            byte power = Math.Clamp(UhfPowerDbm, (byte)5, (byte)30);

            if (_appliedUhfPowerDbm == power)
                return;

            if (!_uhf.SetPower(power, save: false))
            {
                Debug.WriteLine($"UHF → potenza non impostata ({power} dBm).");
                return;
            }

            _appliedUhfPowerDbm = power;
        }


        // ======================================================
        // UHF (RFID) INVENTORY CONTINUO + PRESENCE-LOCK
        // ======================================================
        public void StartUhf()
        {
            if (!IsConnected)
                throw new InvalidOperationException("USB non connessa.");

            StopUhf();

            ResetUhfPresence();

            _ctsUhf = new CancellationTokenSource();
            var token = _ctsUhf.Token;

            _taskUhf = Task.Run(async () =>
            {
                Debug.WriteLine("UHF → inventory avviato.");
                try
                {
                    bool started;
                    lock (_apiLock)
                    {
                        ConfigureUhfPower();
                        ConfigureUhfBuzzerLocked();
                        started = _uhf.StartInventory();
                    }

                    if (!started)
                    {
                        Debug.WriteLine("UHF → inventory non avviato.");
                        return;
                    }

                    IsUhfRunning = true;

                    while (!token.IsCancellationRequested)
                    {
                        try
                        {
                            PollUhfBurst(UhfDrainReadLimit);
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine("UHF read error: " + ex.Message);
                        }

                        await Task.Delay(UhfPollIntervalMs, token);
                    }
                }
                catch (OperationCanceledException)
                {
                }
                finally
                {
                    lock (_apiLock)
                    {
                        try { _uhf.StopInventory(); } catch { }
                    }

                    IsUhfRunning = false;
                    Debug.WriteLine("UHF → inventory fermato.");
                }

            });
        }

        public void StopUhf()
        {
            try
            {
                _ctsUhf?.Cancel();
                _taskUhf?.Wait(1000);
            }
            catch { }

            _ctsUhf = null;
            _taskUhf = null;
            IsUhfRunning = false;
        }

        private void PollUhfOnce()
        {
            TryReadUhfTag();
            CheckUhfRemoval();
        }

        private void PollUhfBurst(int maxReads)
        {
            int readLimit = Math.Max(1, maxReads);

            for (int i = 0; i < readLimit; i++)
            {
                if (!TryReadUhfTag())
                    break;
            }

            CheckUhfRemoval();
        }

        private bool TryReadUhfTag()
        {
            string epc = string.Empty;
            string tid = string.Empty;
            string rssi = string.Empty;
            string ant = string.Empty;
            bool ok;

            lock (_apiLock)
            {
                ok = _uhf.uhfGetReceived(ref epc, ref tid, ref rssi, ref ant);
            }

            if (ok && !string.IsNullOrWhiteSpace(epc))
                HandleUhfTag(epc);

            return ok;
        }

        private void ResetUhfPresence()
        {
            lock (_uhfLock)
            {
                _activeUhfTags.Clear();
            }
        }

        private void HandleUhfTag(string epc)
        {
            if (string.IsNullOrWhiteSpace(epc))
                return;

            TagReadEventArgs? args = null;

            lock (_uhfLock)
            {
                var now = DateTime.UtcNow;

                // Nuova opzione: uppercase
                if (ForceUppercase)
                    epc = epc.ToUpperInvariant();

                if (_activeUhfTags.ContainsKey(epc))
                {
                    _activeUhfTags[epc] = now;
                    return;
                }

                _activeUhfTags[epc] = now;

                if (WasRecentlyEmittedUhf(epc, now))
                    return;

                _recentUhfEmits[epc] = now;
                args = new TagReadEventArgs(epc);
            }

            if (args != null)
            {
                SignalUhfReadBeep();
                UhfTagRead?.Invoke(this, args);
            }
        }

        private bool WasRecentlyEmittedUhf(string epc, DateTime now)
        {
            int suppressMs = Math.Max(0, UhfRepeatSuppressMs);

            if (_recentUhfEmits.TryGetValue(epc, out DateTime lastEmit) &&
                (now - lastEmit).TotalMilliseconds < suppressMs)
            {
                return true;
            }

            CleanupRecentUhfEmits(now);
            return false;
        }

        private void SignalUhfReadBeep()
        {
            if (!BeepOnRead || !IsConnected)
                return;

            bool beeped = false;
            lock (_apiLock)
            {
                // Il comando HF del buzzer non è sicuro mentre l'inventario UHF è attivo.
                if (!_uhf.StopInventory())
                {
                    Debug.WriteLine("UHF → impossibile sospendere l'inventario per il beep.");
                    return;
                }

                try
                {
                    if (EnsureHfReadyLocked())
                        beeped = _hf.Beep(ReadBeepDurationMs);
                }
                finally
                {
                    if (!_uhf.StartInventory())
                    {
                        IsUhfRunning = false;
                        Debug.WriteLine("UHF → impossibile riavviare l'inventario dopo il beep.");
                    }
                }
            }

            if (!beeped)
                Debug.WriteLine("UHF → beep del lettore non disponibile.");
        }

        private void CleanupRecentUhfEmits(DateTime now)
        {
            if (_recentUhfEmits.Count == 0)
                return;

            int keepMs = Math.Max(UhfRepeatSuppressMs, UhfRemovalTimeoutMs) * 2;
            List<string>? expired = null;

            foreach (var tag in _recentUhfEmits)
            {
                if ((now - tag.Value).TotalMilliseconds > keepMs)
                {
                    expired ??= new List<string>();
                    expired.Add(tag.Key);
                }
            }

            if (expired == null)
                return;

            foreach (string tag in expired)
                _recentUhfEmits.Remove(tag);
        }


        private void CheckUhfRemoval()
        {
            lock (_uhfLock)
            {
                if (_activeUhfTags.Count == 0)
                    return;

                var now = DateTime.UtcNow;
                List<string>? removedTags = null;

                foreach (var tag in _activeUhfTags)
                {
                    if ((now - tag.Value).TotalMilliseconds > UhfRemovalTimeoutMs)
                    {
                        removedTags ??= new List<string>();
                        removedTags.Add(tag.Key);
                    }
                }

                if (removedTags == null)
                    return;

                foreach (string tag in removedTags)
                    _activeUhfTags.Remove(tag);
            }
        }


        // ======================================================
        // NFC (HF) POLLING CONTINUO + PRESENCE-LOCK
        // ======================================================
        public void StartNfc()
        {
            if (!IsConnected)
                throw new InvalidOperationException("USB non connessa.");

            StopNfc();

            _nfcTagPresent = false;
            _currentNfcTag = null;
            _pendingNfcTag = null;
            _pendingNfcReadCount = 0;
            _nfcConsecutiveMisses = 0;
            _lastNfcEmitTag = null;
            _lastNfcEmitAt = DateTime.MinValue;

            _ctsHf = new CancellationTokenSource();
            var token = _ctsHf.Token;

            bool rfEnabled;
            lock (_apiLock)
            {
                rfEnabled = EnsureHfReadyLocked();
            }

            if (!rfEnabled)
            {
                Debug.WriteLine("HF TurnOn error.");
                _ctsHf.Dispose();
                _ctsHf = null;
                return;
            }

            _taskHf = Task.Run(async () =>
            {
                Debug.WriteLine("NFC → polling avviato.");
                try
                {
                    IsNfcRunning = true;

                    while (!token.IsCancellationRequested)
                    {
                        try
                        {
                            PollNfcOnce();
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine("NFC error: " + ex.Message);
                        }

                        await Task.Delay(NfcPollIntervalMs, token);
                    }
                }
                catch (OperationCanceledException)
                {
                }
                finally
                {
                    IsNfcRunning = false;
                    Debug.WriteLine("NFC → polling fermato.");
                }

            });
        }

        public void StopNfc()
        {
            try
            {
                _ctsHf?.Cancel();
                _taskHf?.Wait(1000);
            }
            catch { }

            _ctsHf = null;
            _taskHf = null;
            IsNfcRunning = false;
        }

        private void PollNfcOnce()
        {
            int attempts = Math.Max(1, NfcReadBurstAttempts);
            bool sawTag = false;

            for (int i = 0; i < attempts; i++)
            {
                string? uid;

                lock (_apiLock)
                {
                    uid = _hf.GetBestUID();
                }

                if (!string.IsNullOrWhiteSpace(uid))
                {
                    sawTag = true;
                    HandleNfcTag(uid);
                }

                if (i < attempts - 1)
                    Thread.Sleep(Math.Max(0, NfcReadBurstDelayMs));
            }

            CheckNfcRemoval(sawTag);
        }

        private void HandleNfcTag(string uid)
        {
            if (string.IsNullOrWhiteSpace(uid))
                return;

            NfcTagEventArgs? args = null;

            lock (_nfcLock)
            {
                var now = DateTime.UtcNow;

                // Nuova opzione: uppercase
                if (ForceUppercase)
                    uid = uid.ToUpperInvariant();

                // Se è lo stesso UID già presente → aggiorna e basta
                if (_nfcTagPresent && uid == _currentNfcTag)
                {
                    _nfcLastValidRead = now;
                    _nfcConsecutiveMisses = 0;
                    return;
                }

                if (_pendingNfcTag == uid)
                {
                    _pendingNfcReadCount++;
                    _pendingNfcLastRead = now;
                }
                else
                {
                    _pendingNfcTag = uid;
                    _pendingNfcReadCount = 1;
                    _pendingNfcLastRead = now;
                }

                if (_pendingNfcReadCount < Math.Max(1, NfcStableReadCount))
                    return;

                // Nuova lettura valida
                _currentNfcTag = uid;
                _nfcTagPresent = true;
                _nfcLastValidRead = now;
                _nfcConsecutiveMisses = 0;
                _pendingNfcTag = null;
                _pendingNfcReadCount = 0;

                if (WasRecentlyEmittedNfc(uid, now))
                    return;

                _lastNfcEmitTag = uid;
                _lastNfcEmitAt = now;
                args = new NfcTagEventArgs(uid);

                // Keyboard
                //if (KeyboardEnabledForNFC)
                //    KeyboardEmulator.TypeText(uid, KeyboardAppendEnter, KeyboardDelay);
            }

            if (args != null)
            {
                SignalReadBeep();
                NfcTagRead?.Invoke(this, args);
            }
        }

        private void SignalReadBeep()
        {
            if (!BeepOnRead || !IsConnected)
                return;

            bool ok;
            lock (_apiLock)
            {
                ok = _hf.Beep(ReadBeepDurationMs);
            }

            if (ok)
            {
                _readBeepFailureLogged = false;
                return;
            }

            if (!_readBeepFailureLogged)
            {
                Debug.WriteLine("R1Device → beep del lettore non disponibile.");
                _readBeepFailureLogged = true;
            }
        }

        private bool WasRecentlyEmittedNfc(string uid, DateTime now)
        {
            return uid == _lastNfcEmitTag &&
                   (now - _lastNfcEmitAt).TotalMilliseconds < Math.Max(0, NfcRepeatSuppressMs);
        }


        private void CheckNfcRemoval(bool sawTag)
        {
            lock (_nfcLock)
            {
                var now = DateTime.UtcNow;

                if (sawTag)
                {
                    _nfcConsecutiveMisses = 0;
                }
                else
                {
                    _nfcConsecutiveMisses++;
                }

                if (_pendingNfcTag != null &&
                    (now - _pendingNfcLastRead).TotalMilliseconds > NfcCandidateTimeoutMs)
                {
                    _pendingNfcTag = null;
                    _pendingNfcReadCount = 0;
                }

                if (_nfcTagPresent)
                {
                    bool timeoutExpired = (now - _nfcLastValidRead).TotalMilliseconds > NfcRemovalTimeoutMs;
                    bool missesConfirmed = _nfcConsecutiveMisses >= Math.Max(1, NfcRemovalMissThreshold);

                    if (timeoutExpired && missesConfirmed)
                    {
                        // Tag considerato rimosso → ritorna a IDLE
                        string? removedTag = _currentNfcTag;
                        _nfcTagPresent = false;
                        _currentNfcTag = null;
                        _pendingNfcTag = null;
                        _pendingNfcReadCount = 0;
                        _nfcConsecutiveMisses = 0;

                        if (removedTag == _lastNfcEmitTag)
                        {
                            _lastNfcEmitTag = null;
                            _lastNfcEmitAt = DateTime.MinValue;
                        }
                    }
                }
            }
        }

        public bool Ping()
        {
            try
            {
                
                // chiamata leggera che NON blocca
                return IsConnected;
            }
            catch
            {
                return false;
            }
        }

    }
}
