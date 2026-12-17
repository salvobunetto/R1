using System.Diagnostics;
using R1.Retail;

namespace R1KeyboardEmulator.Services;

internal sealed class SharedReader : IAsyncDisposable
{
    private readonly ReaderClient client = new("R1 Keyboard Emulator");

    public SharedReader(Action<string, string> readTag, Action<string> showStatus)
    {
        var ui = SynchronizationContext.Current
                 ?? throw new InvalidOperationException("Il lettore deve essere creato dal thread WinForms.");
        client.TagReceived += tag => ui.Post(_ => readTag(
            tag.Type == TagType.Nfc ? "NFC" : "RFID", tag.Code), null);
        client.StateChanged += state => ui.Post(_ => showStatus(state switch
        {
            ReaderState.Connecting => "Connessione R1 in corso…",
            ReaderState.Reading => "R1 connesso · lettura attiva",
            ReaderState.Waiting => "R1 non connesso · riconnessione automatica",
            ReaderState.Busy => "Lettore occupato · nuovo tentativo",
            _ => "Lettura disattivata",
        }), null);
        client.LogReceived += entry =>
        {
            string owner = entry.Owner is { } current
                ? $" ({current.Application}, PID {current.ProcessId})" : "";
            Debug.WriteLine($"R1 {entry.Level} {entry.Code}: {entry.Message}{owner}");
        };
    }

    public async void SetModes(bool nfc, bool uhf)
    {
        try
        {
            if (nfc || uhf)
                await client.ConnectAsync(nfc && uhf ? ReadingMode.Both : nfc ? ReadingMode.Nfc : ReadingMode.Rfid);
            else
                await client.DisconnectAsync();
        }
        catch (Exception ex) { Debug.WriteLine("R1: " + ex.Message); }
    }

    public ValueTask DisposeAsync() => client.DisposeAsync();
}
