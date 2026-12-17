using System.Diagnostics;

namespace R1KeyboardEmulator.Services;

internal sealed class SharedReader : IAsyncDisposable
{
    private readonly CancellationTokenSource lifetime = new();
    private CancellationTokenSource? session;
    private readonly Task worker;
    private string? mode;

    // Called on the WinForms thread so tag and status updates arrive in order.
    public SharedReader(Action<string, string> readTag, Action<string> showStatus)
    {
        worker = RunAsync(readTag, showStatus);
    }

    public void SetModes(bool nfc, bool uhf)
    {
        string? selected = nfc ? (uhf ? "--combined" : "--nfc-continuous")
                               : (uhf ? "--uhf-continuous" : null);
        if (selected == mode) return;
        mode = selected;
        session?.Cancel();
    }

    private async Task RunAsync(Action<string, string> readTag, Action<string> showStatus)
    {
        try
        {
            while (!lifetime.IsCancellationRequested)
            {
                if (mode is null)
                {
                    showStatus("Seleziona NFC, RFID o entrambi");
                    await Task.Delay(250, lifetime.Token);
                    continue;
                }

                showStatus("Connessione R1 in corso…");
                using var tokenSource = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
                session = tokenSource;
                try
                {
                    await ScanAsync(mode, tokenSource.Token, readTag, showStatus);
                }
                catch (OperationCanceledException) when (tokenSource.IsCancellationRequested) { }
                catch (Exception ex) when (ex is IOException or InvalidOperationException
                                           or System.ComponentModel.Win32Exception)
                {
                    showStatus("Errore lettore R1: " + ex.Message);
                }
                finally
                {
                    session = null;
                }
                if (!tokenSource.IsCancellationRequested)
                    await Task.Delay(1500, lifetime.Token);
            }
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
    }

    private static async Task ScanAsync(string mode, CancellationToken token,
                                        Action<string, string> readTag, Action<string> showStatus)
    {
        string eventName = @"Local\R1Stop-" + Guid.NewGuid().ToString("N");
        using var stopEvent = new EventWaitHandle(false, EventResetMode.AutoReset, eventName);
        var info = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "r1-hid.exe"))
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            CreateNoWindow = true,
        };
        info.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "hidapi.dll"));
        info.ArgumentList.Add(mode);
        info.ArgumentList.Add(eventName);
        info.Environment["R1_READ_BEEP"] = "1";
        info.Environment.Remove("R1_UHF_POWER_DBM");

        using var helper = Process.Start(info) ?? throw new IOException("Impossibile avviare r1-hid.exe.");
        try
        {
            while (await helper.StandardOutput.ReadLineAsync(token) is { } line)
            {
                token.ThrowIfCancellationRequested();
                if (line == "CONTINUOUS_READY")
                    showStatus("R1 connesso · lettura attiva");
                else if (line.StartsWith("UID=", StringComparison.Ordinal))
                    readTag("NFC", "C" + line[4..]);
                else if (line.StartsWith("EPC=", StringComparison.Ordinal))
                    readTag("RFID", line[4..]);
            }
            await helper.WaitForExitAsync(token);
            showStatus(helper.ExitCode == 2 ? "R1 non connesso · riconnessione automatica"
                                          : $"Lettura terminata ({helper.ExitCode}) · nuovo tentativo");
        }
        finally
        {
            stopEvent.Set();
            var drain = helper.StandardOutput.ReadToEndAsync();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try { await helper.WaitForExitAsync(timeout.Token); }
            catch (OperationCanceledException) when (timeout.IsCancellationRequested)
            {
                if (!helper.HasExited) helper.Kill();
                await helper.WaitForExitAsync();
            }
            await drain;
        }
    }

    public async ValueTask DisposeAsync()
    {
        lifetime.Cancel();
        await worker;
        lifetime.Dispose();
    }
}
