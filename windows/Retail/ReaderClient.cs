using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;

namespace R1.Retail;

public enum ReadingMode { Nfc, Rfid, Both }
public enum TagType { Nfc, Rfid }
public enum ReaderState { Disconnected, Connecting, Reading, Waiting, Busy, Restarting, Faulted }
public enum LogLevel { Information, Warning, Error }

public sealed record ReaderOwner(string Application, int ProcessId, DateTimeOffset AcquiredAt);
public sealed record TagRead(TagType Type, string Code);
public sealed record ReaderLog(DateTimeOffset Timestamp, LogLevel Level, string Code,
                               string Message, ReaderOwner? Owner = null, int? ExitCode = null);

public sealed class ReaderClient : IAsyncDisposable
{
    private readonly SemaphoreSlim commands = new(1, 1);
    private readonly string directory;
    private readonly string application;
    private readonly string ownerPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "R1Reader", "owner.json");
    private CancellationTokenSource? session;
    private Task? worker;
    private ReadingMode mode = ReadingMode.Both;
    private volatile ReaderState state;
    private bool disposed;

    public ReaderClient(string? applicationName = null, string? nativeDirectory = null)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        using var process = Process.GetCurrentProcess();
        application = string.IsNullOrWhiteSpace(applicationName) ? process.ProcessName : applicationName;
        directory = Path.GetFullPath(nativeDirectory ?? AppContext.BaseDirectory);
    }

    public ReaderState State => state;
    public event Action<TagRead>? TagReceived;
    public event Action<ReaderState>? StateChanged;
    public event Action<ReaderLog>? LogReceived;

    public Task ConnectAsync(ReadingMode mode) => ChangeAsync(mode, true, false);
    public Task SetModeAsync(ReadingMode mode) => ChangeAsync(mode, null, false);
    public Task RestartAsync() => ChangeAsync(null, true, true);
    public Task ReconnectAsync() => ChangeAsync(null, true, false);
    public Task DisconnectAsync() => ChangeAsync(null, false, false);

    private async Task ChangeAsync(ReadingMode? selected, bool? connect, bool restart)
    {
        if (selected is { } value && !Enum.IsDefined(value))
            throw new ArgumentOutOfRangeException(nameof(selected));
        await commands.WaitAsync().ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            bool run = connect ?? worker is { IsCompleted: false };
            bool modeChanged = selected.HasValue && selected.Value != mode;
            if (selected.HasValue) mode = selected.Value;
            if (run && worker is { IsCompleted: false } && !restart && !modeChanged) return;
            await StopAsync().ConfigureAwait(false);
            if (run)
            {
                session = new CancellationTokenSource();
                var token = session.Token;
                var currentMode = mode;
                worker = Task.Run(() => RunAsync(currentMode, token));
            }
        }
        finally { commands.Release(); }
    }

    private async Task StopAsync()
    {
        if (session is null) return;
        session.Cancel();
        try { await worker!.ConfigureAwait(false); }
        finally
        {
            session.Dispose();
            session = null;
            worker = null;
            SetState(ReaderState.Disconnected);
        }
    }

    private async Task RunAsync(ReadingMode selected, CancellationToken token)
    {
        ReaderOwner? reportedOwner = null;
        bool retryOwnership = false;
        try
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(ownerPath)!);
                    using var lease = TryAcquire();
                    if (lease is null)
                    {
                        var owner = ReadCurrentOwner();
                        if (state != ReaderState.Busy || owner != reportedOwner)
                            Log(LogLevel.Warning, "ReaderBusy", "Lettore occupato da un'altra sessione R1.", owner);
                        reportedOwner = owner;
                        SetState(ReaderState.Busy);
                        await Task.Delay(1500, token).ConfigureAwait(false);
                        continue;
                    }

                    var previous = ReadOwner(lease);
                    if (previous is not null)
                        Log(LogLevel.Warning, "PreviousSessionUnclean", "La sessione precedente si è chiusa senza rilasciare il lettore.", previous);
                    var current = new ReaderOwner(application, Environment.ProcessId, DateTimeOffset.UtcNow);
                    lease.Position = 0;
                    lease.SetLength(0);
                    JsonSerializer.Serialize(lease, current);
                    lease.Flush();
                    Log(LogLevel.Information, "SessionStarted", $"Sessione R1 avviata ({selected}).", current);
                    try
                    {
                        await RunSessionAsync(selected, current, token).ConfigureAwait(false);
                        return;
                    }
                    finally
                    {
                        lease.SetLength(0);
                        Log(LogLevel.Information, "SessionStopped", "Sessione R1 fermata.", current);
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Log(LogLevel.Error, "OwnershipError", ex.Message);
                    if (retryOwnership)
                    {
                        ReportRestartFailure("Impossibile acquisire la sessione R1.");
                        return;
                    }
                    retryOwnership = true;
                    AnnounceRestart();
                    await Task.Delay(1500, token).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        finally
        {
            if (state != ReaderState.Faulted || token.IsCancellationRequested)
                SetState(ReaderState.Disconnected);
        }
    }

    private async Task RunSessionAsync(ReadingMode selected, ReaderOwner owner, CancellationToken token)
    {
        int failures = 0;
        ReaderState? previousWait = null;
        while (!token.IsCancellationRequested)
        {
            ScanFailure failure;
            try { failure = await ScanAsync(selected, owner, failures != 0, token).ConfigureAwait(false); }
            catch (Exception ex) when (ex is IOException or Win32Exception or InvalidOperationException
                                       or UnauthorizedAccessException)
            {
                failure = new ScanFailure("ReaderError", ex.Message);
            }

            token.ThrowIfCancellationRequested();
            if (failure.WasReading || previousWait != failure.WaitState) failures = 0;
            previousWait = failure.WaitState;
            if (failures < 2)
            {
                Log(failure.WaitState.HasValue ? LogLevel.Warning : LogLevel.Error,
                    failure.Code, failure.Message, failure.WaitState == ReaderState.Busy ? null : owner, failure.ExitCode);
                failures++;
                if (failures == 1) AnnounceRestart(owner);
                else if (failure.WaitState is { } waiting)
                {
                    Log(LogLevel.Error, "ReaderStillUnavailable",
                        "Il riavvio non ha ripristinato la lettura. Riconnessione automatica in attesa.",
                        waiting == ReaderState.Busy ? null : owner, failure.ExitCode);
                }
                else
                {
                    ReportRestartFailure("La lettura è ferma. Usa Riavvia servizio per riprovare.", owner, failure.ExitCode);
                    return;
                }
            }
            if (failures >= 2 && failure.WaitState is { } waitState) SetState(waitState);
            await Task.Delay(1500, token).ConfigureAwait(false);
        }
    }

    private void AnnounceRestart(ReaderOwner? owner = null)
    {
        SetState(ReaderState.Restarting);
        Log(LogLevel.Warning, "AutomaticRestart", "Tentativo di riavvio automatico del servizio R1.", owner);
    }

    private void ReportRestartFailure(string message, ReaderOwner? owner = null, int? exitCode = null)
    {
        SetState(ReaderState.Faulted);
        Log(LogLevel.Error, "AutomaticRestartFailed", "Riavvio automatico non riuscito. " + message, owner, exitCode);
    }

    private sealed record ScanFailure(string Code, string Message, ReaderState? WaitState = null,
                                      int? ExitCode = null, bool WasReading = false);

    private FileStream? TryAcquire()
    {
        try { return new FileStream(ownerPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read); }
        catch (IOException ex) when ((ex.HResult & 0xffff) is 32 or 33) { return null; }
    }

    private ReaderOwner? ReadCurrentOwner()
    {
        try
        {
            using var file = new FileStream(ownerPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            return ReadOwner(file);
        }
        catch (IOException ex)
        {
            Log(LogLevel.Warning, "OwnerReadError", ex.Message);
            return null;
        }
    }

    private static ReaderOwner? ReadOwner(FileStream file)
    {
        if (file.Length == 0) return null;
        try { return JsonSerializer.Deserialize<ReaderOwner>(file); }
        catch (JsonException) { return null; } // The owner may be writing its details.
    }

    private async Task<ScanFailure> ScanAsync(ReadingMode selected, ReaderOwner owner, bool recovering,
                                             CancellationToken token)
    {
        if (!recovering) SetState(ReaderState.Connecting);
        string eventName = @"Local\R1Stop-" + Guid.NewGuid().ToString("N");
        using var stopEvent = new EventWaitHandle(false, EventResetMode.AutoReset, eventName);
        var info = new ProcessStartInfo(Path.Combine(directory, "r1-hid.exe"))
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        info.ArgumentList.Add(Path.Combine(directory, "hidapi.dll"));
        info.ArgumentList.Add(selected switch
        {
            ReadingMode.Nfc => "--nfc-continuous",
            ReadingMode.Rfid => "--uhf-continuous",
            _ => "--combined",
        });
        info.ArgumentList.Add(eventName);
        info.ArgumentList.Add(Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        info.Environment["R1_READ_BEEP"] = "1";
        info.Environment.Remove("R1_UHF_POWER_DBM");

        using var helper = Process.Start(info) ?? throw new IOException("Impossibile avviare r1-hid.exe.");
        var stderr = helper.StandardError.ReadToEndAsync();
        long? readingSince = null;
        try
        {
            using var watchdog = CancellationTokenSource.CreateLinkedTokenSource(token);
            while (true)
            {
                watchdog.CancelAfter(TimeSpan.FromSeconds(15));
                string? line;
                try { line = await helper.StandardOutput.ReadLineAsync(watchdog.Token).ConfigureAwait(false); }
                catch (OperationCanceledException) when (!token.IsCancellationRequested)
                {
                    throw new IOException("Il processo del lettore non risponde da 15 secondi.");
                }
                watchdog.CancelAfter(Timeout.InfiniteTimeSpan);
                if (line is null) break;
                token.ThrowIfCancellationRequested();
                if (line == "CONTINUOUS_READY")
                {
                    readingSince = Stopwatch.GetTimestamp();
                    SetState(ReaderState.Reading);
                    Log(LogLevel.Information, recovering ? "ReaderRecovered" : "ReaderConnected",
                        recovering ? "Lettura ripristinata." : "Lettore R1 connesso.", owner);
                }
                else if (line.StartsWith("UID=", StringComparison.Ordinal))
                    Notify(TagReceived, new TagRead(TagType.Nfc, line[4..]));
                else if (line.StartsWith("EPC=", StringComparison.Ordinal))
                    Notify(TagReceived, new TagRead(TagType.Rfid, line[4..]));
                else if (line != "HEARTBEAT")
                {
                    var level = line.Contains("FAILED", StringComparison.Ordinal)
                             || line is "READER_CONNECTION_LOST" or "UHF_STOP_RESPONSE=MISSING"
                        ? LogLevel.Warning : LogLevel.Information;
                    Log(level, "NativeMessage", line, owner);
                }
            }

            watchdog.CancelAfter(TimeSpan.FromSeconds(15));
            try { await helper.WaitForExitAsync(watchdog.Token).ConfigureAwait(false); }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                throw new IOException("Il processo del lettore non è terminato dopo la chiusura dell'output.");
            }
            var (code, message, waitState) = helper.ExitCode switch
            {
                2 => ("ReaderUnavailable", "Lettore R1 assente o non accessibile.", (ReaderState?)ReaderState.Waiting),
                5 => ("NativeReaderBusy", "Lettore occupato da un altro processo nativo R1.", (ReaderState?)ReaderState.Busy),
                _ => ("ReaderExited", "Il processo del lettore è terminato.", (ReaderState?)null),
            };
            bool wasReading = readingSince is { } started && Stopwatch.GetElapsedTime(started) >= TimeSpan.FromSeconds(10);
            return new ScanFailure(code, message, waitState, helper.ExitCode, wasReading);
        }
        finally
        {
            stopEvent.Set();
            var drain = helper.StandardOutput.ReadToEndAsync();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try { await helper.WaitForExitAsync(timeout.Token).ConfigureAwait(false); }
            catch (OperationCanceledException) when (timeout.IsCancellationRequested)
            {
                Log(LogLevel.Error, "StopTimeout", "Arresto forzato del processo del lettore.", owner);
                try { helper.Kill(); }
                catch (InvalidOperationException) when (helper.HasExited) { }
                await helper.WaitForExitAsync().ConfigureAwait(false);
            }
            await drain.ConfigureAwait(false);
            var diagnostic = (await stderr.ConfigureAwait(false)).Trim();
            if (diagnostic.Length != 0 && (!recovering || helper.ExitCode is not (2 or 5)))
                Log(LogLevel.Warning, "NativeDiagnostic", diagnostic, owner, helper.ExitCode);
        }
    }

    private void SetState(ReaderState value)
    {
        if (state == value) return;
        state = value;
        Notify(StateChanged, value);
    }

    private void Log(LogLevel level, string code, string message, ReaderOwner? owner = null, int? exitCode = null)
        => Notify(LogReceived, new ReaderLog(DateTimeOffset.UtcNow, level, code, message, owner, exitCode), false);

    private void Notify<T>(Action<T>? handlers, T value, bool reportErrors = true)
    {
        if (handlers is null) return;
        foreach (Action<T> handler in handlers.GetInvocationList())
        {
            try { handler(value); }
            catch (Exception ex)
            {
                if (reportErrors) Log(LogLevel.Error, "SubscriberError", ex.Message);
                else Trace.TraceError("R1 log subscriber: {0}", ex);
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        await commands.WaitAsync().ConfigureAwait(false);
        try
        {
            if (disposed) return;
            disposed = true;
            await StopAsync().ConfigureAwait(false);
        }
        finally { commands.Release(); }
    }
}
