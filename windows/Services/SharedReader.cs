using R1.Retail;

namespace R1KeyboardEmulator.Services;

internal sealed class SharedReader : IAsyncDisposable
{
    private readonly ReaderClient client = new("R1 Keyboard Emulator");

    public SharedReader(Action<string, string> readTag, Action<string> showStatus, Action<ReaderLog> showLog)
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
            ReaderState.Restarting => "Riavvio automatico del servizio R1…",
            ReaderState.Faulted => "Servizio fermo · vedi Log servizio",
            _ => "Servizio disconnesso",
        }), null);
        client.LogReceived += entry => ui.Post(_ => showLog(entry), null);
    }

    public Task ConnectAsync(bool nfc, bool uhf) =>
        client.ConnectAsync(nfc && uhf ? ReadingMode.Both : nfc ? ReadingMode.Nfc : ReadingMode.Rfid);

    public Task DisconnectAsync() => client.DisconnectAsync();
    public Task RestartAsync() => client.RestartAsync();

    public ValueTask DisposeAsync() => client.DisposeAsync();
}
