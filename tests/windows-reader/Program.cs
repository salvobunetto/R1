using ReaderChecks;
using R1KeyboardEmulator.Services;

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static void Until(Func<bool> ready, string message)
    => Require(SpinWait.SpinUntil(ready, TimeSpan.FromSeconds(4)), message);

Radio.Reset();
using (var reader = new TestReader())
{
    int rfReads = 0;
    reader.UhfTagRead += (_, _) => Interlocked.Increment(ref rfReads);
    reader.SetReadingMode(nfc: true, uhf: true);
    Require(reader.EnsureConnection(), "The combined reader did not start.");
    Until(() => Volatile.Read(ref Radio.Starts) >= 2, "The combined reader did not complete an empty window.");
    Require(Radio.Beeps == 0 && reader.HostBeeps == 0, "An empty window beeped.");

    Radio.Epc = "E2800102";
    Until(() => Volatile.Read(ref Radio.Beeps) == 1, "A new RFID tag did not beep between windows.");
    var started = Volatile.Read(ref Radio.Starts);
    Until(() => Volatile.Read(ref Radio.Starts) >= started + 3, "The combined reader stopped after the beep.");
    Require(Radio.Beeps == 1 && rfReads == 1, "A tag left in place emitted twice.");
    Require(Radio.HfScans > 0 && Radio.Conflicts == 0, "A combined NFC command overlapped RFID.");
}

Radio.Reset();
using (var reader = new TestReader())
{
    Radio.Epc = "E2800102";
    reader.SetReadingMode(nfc: false, uhf: true);
    Require(reader.EnsureConnection(), "RFID did not start.");
    Until(() => reader.HostBeeps == 1, "RFID mode did not play its host beep.");
    Require(Radio.Starts == 1 && Radio.Stops == 0 && Radio.Beeps == 0, "The beep interrupted RFID inventory.");

    reader.SetReadingMode(nfc: true, uhf: false);
    Until(() => Volatile.Read(ref Radio.HfScans) > 0, "NFC did not start after RFID.");
    Require(Radio.Stops == 1 && Radio.Conflicts == 0, "NFC started before RFID stopped.");
}

Radio.Reset();
using (var reader = new TestReader())
{
    Radio.BlockReads = true;
    reader.SetReadingMode(nfc: false, uhf: true);
    Require(reader.EnsureConnection(), "RFID did not start for the stop-timeout check.");
    Require(Radio.ReadEntered.Wait(TimeSpan.FromSeconds(3)), "The simulated SDK call never started.");
    try
    {
        reader.SetReadingMode(nfc: true, uhf: false);
        Require(Radio.Running && Radio.Stops == 0 && Radio.HfScans == 0,
            "A mode change reused the handle before the previous worker stopped.");
    }
    finally { Radio.ReleaseRead.Set(); }
    Until(() => Volatile.Read(ref Radio.Stops) > 0, "The previous RFID worker did not finish cleanup.");
    Require(reader.EnsureConnection(), "The reader did not recover once the SDK call returned.");
    Until(() => Volatile.Read(ref Radio.HfScans) > 0, "The recovered reader did not start NFC.");
    Require(Radio.Conflicts == 0, "Recovery overlapped the old and new modes.");
}

Console.WriteLine("OK: combined windows, one beep per tag, continuous RFID, mode transition and SDK timeout recovery.");

sealed class TestReader : R1Device
{
    private int _hostBeeps;
    public TestReader()
    {
        CombinedNfcWindowMs = CombinedUhfWindowMs = 30;
        CombinedRfSettleMs = ModuleSwitchDelayMs = 0;
        NfcReadBurstAttempts = 1;
    }

    public int HostBeeps => Volatile.Read(ref _hostBeeps);
    protected override void PlayHostBeep() => Interlocked.Increment(ref _hostBeeps);
}
