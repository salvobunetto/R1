using R1KeyboardEmulator.SDK;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Media;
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
        public int CombinedNfcWindowMs { get; set; } = 85;
        public int CombinedUhfWindowMs { get; set; } = 250;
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
        private bool _combinedUhfBeepPending;
        private readonly Stopwatch _radioClock = Stopwatch.StartNew();
        private bool _disposed;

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
        private readonly Dictionary<string, long> _activeUhfTags = new();
        private readonly Dictionary<string, long> _recentUhfEmits = new();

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
        private bool Connect()
        {
            if (IsConnected) return true;
            lock (_apiLock)
            {
                if (!_hf.OpenUsb()) return false;
            }
            IsConnected = true;
            ConnectionChanged?.Invoke(this, EventArgs.Empty);
            return true;
        }

        private void CloseConnectionWhenIdle()
        {
            if (_taskCombined is { IsCompleted: false } || _taskUhf is { IsCompleted: false } ||
                _taskHf is { IsCompleted: false }) return;
            bool wasConnected = IsConnected;
            if (wasConnected)
            {
                lock (_apiLock)
                {
                    try { _hf.CloseUsb(); }
                    catch (Exception ex) { Debug.WriteLine("R1 USB close: " + ex.Message); }
                }
            }

            IsConnected = IsNfcRunning = IsUhfRunning = false;
            _hfRfReady = _uhfBuzzerConfigured = _readBeepFailureLogged = _combinedUhfBeepPending = false;
            _appliedUhfPowerDbm = null;
            if (wasConnected) ConnectionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            lock (_moduleLock)
            {
                _disposed = true;
                StopCombined();
                StopUhf();
                StopNfc();
                CloseConnectionWhenIdle();
            }
        }

        public void SetReadingMode(bool nfc, bool uhf)
        {
            lock (_moduleLock)
            {
                if (_disposed || (nfc == NfcEnabled && uhf == UhfEnabled)) return;
                NfcEnabled = nfc;
                UhfEnabled = uhf;
                if (IsConnected && !RefreshModuleTasks()) CloseConnectionWhenIdle();
            }
        }

        public bool EnsureConnection(CancellationToken cancellationToken = default)
        {
            lock (_moduleLock)
            {
                if (_disposed || cancellationToken.IsCancellationRequested || !Connect()) return false;
                if (IsReadingModeRunning() || RefreshModuleTasks()) return true;
                CloseConnectionWhenIdle();
                return false;
            }
        }

        private bool IsReadingModeRunning()
        {
            static bool Running(Task? task, CancellationTokenSource? token)
                => task is { IsCompleted: false } && token is { IsCancellationRequested: false };
            return (NfcEnabled, UhfEnabled) switch
            {
                (true, true) => Running(_taskCombined, _ctsCombined),
                (true, false) => Running(_taskHf, _ctsHf),
                (false, true) => Running(_taskUhf, _ctsUhf),
                _ => _taskCombined == null && _taskHf == null && _taskUhf == null && !IsUhfRunning
            };
        }

        private bool RefreshModuleTasks()
        {
            bool hadPolling = _taskCombined != null || _taskHf != null || _taskUhf != null;
            if (!StopCombined() || !StopUhf() || !StopNfc() || !StopUhfInventoryForCombined()) return false;
            if (hadPolling) Thread.Sleep(Math.Max(0, ModuleSwitchDelayMs));
            return (NfcEnabled, UhfEnabled) switch
            {
                (true, true) => StartCombined(),
                (true, false) => StartNfc(),
                (false, true) => StartUhf(),
                _ => true
            };
        }

        private bool StartCombined()
        {
            lock (_apiLock)
                if (!EnsureHfReadyLocked()) return false;
            if (!StartUhfInventoryForCombined()) return false;

            ResetUhfPresence();
            ResetNfcPresence();
            _ctsCombined = new CancellationTokenSource();
            var token = _ctsCombined.Token;
            _taskCombined = Task.Run(async () =>
            {
                int failures = 0;
                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        try
                        {
                            await PollCombinedCycleAsync(token);
                            failures = 0;
                        }
                        catch (Exception ex) when (!token.IsCancellationRequested)
                        {
                            Debug.WriteLine("NFC/RFID: " + ex.Message);
                            if (IsUhfRunning || ++failures >= 3) break;
                            await Task.Delay(150, token);
                        }
                    }
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { }
                finally
                {
                    _combinedUhfBeepPending = false;
                    StopUhfInventoryForCombined();
                    IsNfcRunning = false;
                }
            });
            return true;
        }

        private bool StopCombined() => StopPolling(ref _ctsCombined, ref _taskCombined);

        private async Task PollCombinedCycleAsync(CancellationToken token)
        {
            // The SDK exposes one USB handle: no HF commands while UHF is active.
            if (!IsUhfRunning && !StartUhfInventoryForCombined())
                throw new InvalidOperationException("Avvio RFID non riuscito.");
            try
            {
                await Task.Delay(Math.Max(0, CombinedRfSettleMs), token);
                await PollRadioWindowAsync(CombinedUhfWindowMs, UhfPollIntervalMs,
                    () => PollUhfBurst(CombinedUhfDrainReadLimit, token), token);
            }
            finally
            {
                StopUhfInventoryForCombined();
            }

            token.ThrowIfCancellationRequested();
            if (IsUhfRunning) throw new InvalidOperationException("Arresto RFID non riuscito.");
            await Task.Delay(Math.Max(0, CombinedRfSettleMs), token);
            if (_combinedUhfBeepPending)
            {
                _combinedUhfBeepPending = false;
                SignalReadBeep();
            }

            IsNfcRunning = true;
            try { await PollRadioWindowAsync(CombinedNfcWindowMs, NfcPollIntervalMs, PollNfcOnce, token); }
            finally { IsNfcRunning = false; }
        }

        private async Task PollRadioWindowAsync(int duration, int interval, Action scan, CancellationToken token)
        {
            var end = _radioClock.ElapsedMilliseconds + Math.Max(1, duration);
            do
            {
                token.ThrowIfCancellationRequested();
                scan();
                await Task.Delay(Math.Max(1, interval), token);
            }
            while (_radioClock.ElapsedMilliseconds < end);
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

        private bool StopUhfInventoryForCombined()
        {
            lock (_apiLock)
            {
                if (!IsUhfRunning) return true;
                try
                {
                    if (!_uhf.StopInventory()) return false;
                    IsUhfRunning = false;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("R1 RFID stop: " + ex.Message);
                    return false;
                }
            }

            CheckUhfRemoval();
            return true;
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
        private bool StartUhf()
        {
            if (!StartUhfInventoryForCombined()) return false;
            ResetUhfPresence();
            _ctsUhf = new CancellationTokenSource();
            var token = _ctsUhf.Token;
            _taskUhf = Task.Run(async () =>
            {
                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        PollUhfBurst(UhfDrainReadLimit, token);
                        await Task.Delay(Math.Max(1, UhfPollIntervalMs), token);
                    }
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { }
                finally { StopUhfInventoryForCombined(); }
            });
            return true;
        }

        private bool StopUhf() => StopPolling(ref _ctsUhf, ref _taskUhf);

        private static bool StopPolling(ref CancellationTokenSource? cancellation, ref Task? polling)
        {
            cancellation?.Cancel();
            try
            {
                // A timed-out worker still owns the native handle. Keep it until it exits.
                if (polling != null && !polling.Wait(1000)) return false;
            }
            catch (AggregateException ex) { Debug.WriteLine("R1 polling: " + ex.GetBaseException().Message); }
            cancellation?.Dispose();
            cancellation = null;
            polling = null;
            return true;
        }

        private void PollUhfBurst(int maxReads, CancellationToken token)
        {
            for (int i = 0; i < Math.Max(1, maxReads); i++)
            {
                token.ThrowIfCancellationRequested();
                if (!TryReadUhfTag()) break;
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
                var now = _radioClock.ElapsedMilliseconds;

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
                UhfTagRead?.Invoke(this, args);
                SignalUhfReadBeep();
            }
        }

        private bool WasRecentlyEmittedUhf(string epc, long now)
        {
            int suppressMs = Math.Max(0, UhfRepeatSuppressMs);

            if (_recentUhfEmits.TryGetValue(epc, out long lastEmit) && now - lastEmit < suppressMs)
            {
                return true;
            }

            CleanupRecentUhfEmits(now);
            return false;
        }

        private void SignalUhfReadBeep()
        {
            if (!BeepOnRead || !IsConnected) return;
            if (NfcEnabled && UhfEnabled)
                _combinedUhfBeepPending = true;
            else
                PlayHostBeep();
        }

        protected virtual void PlayHostBeep()
        {
            try { SystemSounds.Beep.Play(); }
            catch (Exception ex) { Debug.WriteLine("R1 audio: " + ex.Message); }
        }

        private void CleanupRecentUhfEmits(long now)
        {
            if (_recentUhfEmits.Count == 0)
                return;

            int keepMs = Math.Max(UhfRepeatSuppressMs, UhfRemovalTimeoutMs) * 2;
            List<string>? expired = null;

            foreach (var tag in _recentUhfEmits)
            {
                if (now - tag.Value > keepMs)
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

                var now = _radioClock.ElapsedMilliseconds;
                int timeout = NfcEnabled && UhfEnabled ? Math.Max(1600, UhfRemovalTimeoutMs) : UhfRemovalTimeoutMs;
                List<string>? removedTags = null;

                foreach (var tag in _activeUhfTags)
                {
                    if (now - tag.Value > timeout)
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
        private void ResetNfcPresence()
        {
            lock (_nfcLock)
            {
                _nfcTagPresent = false;
                _currentNfcTag = null;
                _pendingNfcTag = null;
                _pendingNfcReadCount = 0;
                _nfcConsecutiveMisses = 0;
                _lastNfcEmitTag = null;
                _lastNfcEmitAt = DateTime.MinValue;
            }
        }

        private bool StartNfc()
        {
            lock (_apiLock)
                if (!EnsureHfReadyLocked()) return false;
            ResetNfcPresence();
            _ctsHf = new CancellationTokenSource();
            var token = _ctsHf.Token;
            _taskHf = Task.Run(async () =>
            {
                IsNfcRunning = true;
                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        PollNfcOnce();
                        await Task.Delay(Math.Max(1, NfcPollIntervalMs), token);
                    }
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { }
                finally { IsNfcRunning = false; }
            });
            return true;
        }

        private bool StopNfc() => StopPolling(ref _ctsHf, ref _taskHf);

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

            }

            if (args != null)
            {
                NfcTagRead?.Invoke(this, args);
                SignalReadBeep();
            }
        }

        private void SignalReadBeep()
        {
            if (!BeepOnRead || !IsConnected) return;
            if (!_readBeepFailureLogged && !IsUhfRunning)
            {
                try
                {
                    lock (_apiLock)
                    {
                        if (_hf.Beep(ReadBeepDurationMs)) return;
                    }
                }
                catch (Exception ex) { Debug.WriteLine("R1 buzzer: " + ex.Message); }
                _readBeepFailureLogged = true;
            }
            PlayHostBeep();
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

    }
}
