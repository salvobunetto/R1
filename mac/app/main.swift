import AppKit
import Foundation
import ApplicationServices

final class App: NSObject, NSApplicationDelegate, NSWindowDelegate {
    var window: NSWindow!
    let uhfPower = NSSlider(value: 25, minValue: 5, maxValue: 30, target: nil, action: nil)
    let powerChoice = NSButton(checkboxWithTitle: "Usa potenza attuale", target: nil, action: nil)
    let powerValue = NSTextField(labelWithString: "25 dBm")
    let powerInfo = NSTextField(labelWithString: "UHF attuale: non letta")
    let ntagInfo = NSTextField(labelWithString: "Potenza NTAG/HF: non disponibile con i comandi R1 verificati. L’antenna si attiva durante la lettura.")
    let status = NSTextField(labelWithString: "Pronto per la prova")
    let result = NSTextField(labelWithString: "—")
    let detail = NSTextField(labelWithString: "Collega il lettore via USB, poi premi Verifica lettore.")
    let log = NSTextView()
    var actions: [NSButton] = []
    var stop: NSButton!
    var copy: NSButton!
    var task: Process?
    var output = ""
    var identifier = ""
    var cancelled = false
    var timedOut = false
    var quitting = false
    let continuous = NSButton(checkboxWithTitle: "Lettura continua · rileggi dopo allontanamento", target: nil, action: nil)
    let keyboard = NSButton(checkboxWithTitle: "Scrivi nella app in primo piano", target: nil, action: nil)
    let enter = NSButton(checkboxWithTitle: "Invio finale", target: nil, action: nil)
    let beep = NSButton(checkboxWithTitle: "Bip del lettore solo alla nuova lettura", target: nil, action: nil)
    let delivery = NSTextField(labelWithString: "Tastiera: abilita Accessibilità, poi seleziona il campo di destinazione.")
    var readCount = 0
    var watchdog: Timer?
    var lastActivity = Date()
    var started = Date()

    func applicationDidFinishLaunching(_ notification: Notification) {
        NSApp.setActivationPolicy(.regular)
        let menu = NSMenu(); let item = NSMenuItem(); menu.addItem(item)
        let submenu = NSMenu(); submenu.addItem(withTitle: "Esci da R1 Lettore", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q"); item.submenu = submenu; NSApp.mainMenu = menu
        window = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 820, height: 850), styleMask: [.titled, .closable, .miniaturizable, .resizable], backing: .buffered, defer: false)
        window.title = "R1 · Lettore NFC e UHF"; window.minSize = NSSize(width: 720, height: 790); window.delegate = self
        let root = NSStackView(); root.orientation = .vertical; root.alignment = .leading; root.spacing = 18; root.translatesAutoresizingMaskIntoConstraints = false
        window.contentView!.addSubview(root)
        NSLayoutConstraint.activate([root.leadingAnchor.constraint(equalTo: window.contentView!.leadingAnchor, constant: 28), root.trailingAnchor.constraint(equalTo: window.contentView!.trailingAnchor, constant: -28), root.topAnchor.constraint(equalTo: window.contentView!.topAnchor, constant: 26), root.bottomAnchor.constraint(equalTo: window.contentView!.bottomAnchor, constant: -24)])
        let title = NSTextField(labelWithString: "R1 / Prova lettore"); title.font = .systemFont(ofSize: 28, weight: .bold); root.addArrangedSubview(title)
        let subtitle = NSTextField(labelWithString: "NFC Type A · UHF · USB nativo"); subtitle.textColor = .secondaryLabelColor; root.addArrangedSubview(subtitle)
        let row = NSStackView(); row.spacing = 10
        for (name, tag) in [("Verifica lettore", 0), ("Leggi NFC", 1), ("Leggi UHF", 2), ("NFC + UHF", 4)] { let b = NSButton(title: name, target: self, action: #selector(start(_:))); b.tag = tag; b.bezelStyle = .rounded; row.addArrangedSubview(b); actions.append(b) }
        stop = NSButton(title: "Ferma", target: self, action: #selector(cancel)); stop.bezelStyle = .rounded; stop.isEnabled = false; row.addArrangedSubview(stop); root.addArrangedSubview(row)
        continuous.state = .on; root.addArrangedSubview(continuous)
        let typingRow = NSStackView(); typingRow.spacing = 10
        keyboard.state = .on; beep.state = .on
        typingRow.addArrangedSubview(keyboard); typingRow.addArrangedSubview(enter)
        let permission = NSButton(title: "Abilita tastiera…", target: self, action: #selector(requestKeyboard)); permission.bezelStyle = .rounded; typingRow.addArrangedSubview(permission)
        root.addArrangedSubview(typingRow); root.addArrangedSubview(beep)
        delivery.font = .systemFont(ofSize: 12); delivery.maximumNumberOfLines = 2; delivery.lineBreakMode = .byWordWrapping; root.addArrangedSubview(delivery)
        let settings = NSStackView(); settings.orientation = .vertical; settings.alignment = .leading; settings.spacing = 8
        let settingsTitle = NSTextField(labelWithString: "IMPOSTAZIONI SEGNALE"); settingsTitle.font = .systemFont(ofSize: 11, weight: .semibold); settingsTitle.textColor = .secondaryLabelColor; settings.addArrangedSubview(settingsTitle)
        let uhfRow = NSStackView(); uhfRow.spacing = 10
        let uhfLabel = NSTextField(labelWithString: "Potenza UHF:")
        powerChoice.state = .on; powerChoice.target = self; powerChoice.action = #selector(powerChoiceChanged)
        uhfPower.numberOfTickMarks = 6; uhfPower.allowsTickMarkValuesOnly = false
        uhfPower.isContinuous = true; uhfPower.target = self; uhfPower.action = #selector(powerSliderChanged)
        uhfPower.isEnabled = false; uhfPower.widthAnchor.constraint(equalToConstant: 210).isActive = true
        uhfRow.addArrangedSubview(uhfLabel); uhfRow.addArrangedSubview(uhfPower); uhfRow.addArrangedSubview(powerValue); uhfRow.addArrangedSubview(powerChoice)
        settings.addArrangedSubview(uhfRow)
        let powerReadRow = NSStackView(); powerReadRow.spacing = 10
        let readPower = NSButton(title: "Leggi valore", target: self, action: #selector(start(_:))); readPower.tag = 3; readPower.bezelStyle = .rounded
        powerReadRow.addArrangedSubview(readPower); actions.append(readPower); powerReadRow.addArrangedSubview(powerInfo)
        settings.addArrangedSubview(powerReadRow)
        let uhfNote = NSTextField(labelWithString: "Il valore scelto vale solo durante la lettura UHF; alla fine viene ripristinata la potenza precedente.")
        uhfNote.textColor = .secondaryLabelColor; uhfNote.font = .systemFont(ofSize: 12)
        settings.addArrangedSubview(uhfNote)
        ntagInfo.textColor = .secondaryLabelColor; ntagInfo.font = .systemFont(ofSize: 12); ntagInfo.maximumNumberOfLines = 2; ntagInfo.lineBreakMode = .byWordWrapping
        settings.addArrangedSubview(ntagInfo); root.addArrangedSubview(settings)
        status.font = .systemFont(ofSize: 16, weight: .semibold); root.addArrangedSubview(status)
        detail.lineBreakMode = .byWordWrapping; detail.maximumNumberOfLines = 3; detail.textColor = .secondaryLabelColor; root.addArrangedSubview(detail)
        result.font = .monospacedSystemFont(ofSize: 25, weight: .medium); result.isSelectable = true; root.addArrangedSubview(result)
        copy = NSButton(title: "Copia identificativo", target: self, action: #selector(copyID)); copy.bezelStyle = .rounded; copy.isEnabled = false; root.addArrangedSubview(copy)
        let label = NSTextField(labelWithString: "LOG DELLA PROVA"); label.font = .systemFont(ofSize: 11, weight: .semibold); label.textColor = .secondaryLabelColor; root.addArrangedSubview(label)
        let scroll = NSScrollView(); scroll.hasVerticalScroller = true; scroll.borderType = .bezelBorder
        log.isEditable = false; log.isSelectable = true; log.font = .monospacedSystemFont(ofSize: 11, weight: .regular); log.autoresizingMask = [.width]; log.isHorizontallyResizable = false; log.textContainer?.widthTracksTextView = true
        scroll.documentView = log; root.addArrangedSubview(scroll)
        scroll.widthAnchor.constraint(equalTo: root.widthAnchor).isActive = true; scroll.heightAnchor.constraint(greaterThanOrEqualToConstant: 150).isActive = true
        let footer = NSTextField(labelWithString: "Attendi “Tag allontanato” prima di riavvicinarlo. Ferma per terminare."); footer.font = .systemFont(ofSize: 11); footer.textColor = .secondaryLabelColor; root.addArrangedSubview(footer)
        window.center(); window.makeKeyAndOrderFront(nil); NSApp.activate(ignoringOtherApps: true)
    }
    @objc func requestKeyboard() {
        let options = [kAXTrustedCheckOptionPrompt.takeUnretainedValue() as String: true] as CFDictionary
        let granted = AXIsProcessTrustedWithOptions(options)
        delivery.stringValue = granted ? "Tastiera pronta. Seleziona il campo in un'altra app prima di avvicinare il tag." : "Abilita R1 Lettore in Impostazioni di Sistema → Privacy e sicurezza → Accessibilità."
    }
    func sendIdentifier(_ id: String) {
        guard keyboard.state == .on, !cancelled, !timedOut else { return }
        guard !id.isEmpty, id.count <= 124, id.allSatisfy({ "0123456789ABCDEF".contains($0) }) else { return }
        guard AXIsProcessTrusted() else { delivery.stringValue = "ID non digitato: premi Abilita tastiera e autorizza R1 Lettore in Accessibilità."; return }
        guard let target = NSWorkspace.shared.frontmostApplication, target.processIdentifier != ProcessInfo.processInfo.processIdentifier else { delivery.stringValue = "ID non digitato: seleziona prima il campo in un'altra app, poi riavvicina il tag."; return }
        let source = CGEventSource(stateID: .privateState)
        // Small Unicode events also cover long EPCs without truncating an event.
        let utf16 = Array(id.utf16)
        for start in stride(from: 0, to: utf16.count, by: 16) {
            let part = Array(utf16[start..<min(start + 16, utf16.count)])
            guard let down = CGEvent(keyboardEventSource: source, virtualKey: 0, keyDown: true), let up = CGEvent(keyboardEventSource: source, virtualKey: 0, keyDown: false) else { delivery.stringValue = "Creazione evento tastiera non riuscita"; return }
            for event in [down, up] { event.flags = []; part.withUnsafeBufferPointer { event.keyboardSetUnicodeString(stringLength: $0.count, unicodeString: $0.baseAddress) } }
            guard NSWorkspace.shared.frontmostApplication?.processIdentifier == target.processIdentifier else { delivery.stringValue = "Digitazione interrotta: app in primo piano cambiata."; return }
            down.postToPid(target.processIdentifier); up.postToPid(target.processIdentifier)
        }
        if enter.state == .on {
            for pressed in [true, false] { let e = CGEvent(keyboardEventSource: source, virtualKey: 36, keyDown: pressed); e?.flags = []; e?.postToPid(target.processIdentifier) }
        }
        delivery.stringValue = "Tasti inviati a \(target.localizedName ?? "app")."
    }
    @objc func copyID() { NSPasteboard.general.clearContents(); NSPasteboard.general.setString(identifier, forType: .string) }
    @objc func powerChoiceChanged() { uhfPower.isEnabled = powerChoice.state == .off && task == nil }
    @objc func powerSliderChanged() {
        let rounded = Double(Int(uhfPower.doubleValue.rounded()))
        uhfPower.doubleValue = rounded; powerValue.stringValue = "\(Int(rounded)) dBm"
    }
    @objc func start(_ sender: NSButton) {
        guard task == nil else { return }
        let base = ["version", "nfc", "uhf", "power-get", "combined"][sender.tag]
        let combined = base == "combined"
        let repeated = (base == "nfc" || base == "uhf") && continuous.state == .on
        let looping = repeated || combined
        let mode = base + (repeated ? "-continuous" : "")
        guard let helper = Bundle.main.url(forResource: "r1_hid", withExtension: nil) else { status.stringValue = "Strumento di lettura mancante"; return }
        readCount = 0; continuous.isEnabled = false; beep.isEnabled = false; uhfPower.isEnabled = false; powerChoice.isEnabled = false; started = Date(); lastActivity = Date()
        output = ""; log.string = ""; identifier = ""; result.stringValue = "—"; copy.isEnabled = false; cancelled = false; timedOut = false
        status.stringValue = "Prova in corso…"; status.textColor = .labelColor
        detail.stringValue = combined ? "Avvicina un tag NFC Type A o UHF. Premi Ferma per terminare." : mode.hasPrefix("nfc") ? "Appoggia un tag NFC Type A e lascialo fermo." : mode.hasPrefix("uhf") ? "Avvicina un tag UHF. Al termine invio il comando di arresto." : mode == "power-get" ? "Leggo la potenza UHF corrente senza modificarla." : "Verifico apertura HID e versione del lettore."
        actions.forEach { $0.isEnabled = false }; stop.isEnabled = true
        let process = Process(); process.executableURL = helper; process.arguments = ["--" + mode]
        var env = ProcessInfo.processInfo.environment; env["R1_READ_BEEP"] = (combined || sender.tag == 1 || sender.tag == 2) && beep.state == .on ? "1" : "0"
        if (combined || sender.tag == 2) && powerChoice.state == .off { env["R1_UHF_POWER_DBM"] = String(Int(uhfPower.doubleValue.rounded())) }
        else { env.removeValue(forKey: "R1_UHF_POWER_DBM") }
        process.environment = env
        let pipe = Pipe(); process.standardOutput = pipe; process.standardError = pipe; task = process
        // One background reader owns the pipe; UI is updated only on the main queue.
        do { try process.run() } catch { task = nil; continuous.isEnabled = true; beep.isEnabled = true; powerChoice.isEnabled = true; powerChoiceChanged(); actions.forEach { $0.isEnabled = true }; stop.isEnabled = false; status.stringValue = "Avvio non riuscito"; detail.stringValue = error.localizedDescription; return }
        DispatchQueue.global(qos: .userInitiated).async {
            var pending = Data()
            while true {
                let chunk = pipe.fileHandleForReading.availableData
                if chunk.isEmpty { break }; pending.append(chunk)
                while let newline = pending.firstIndex(of: 10) {
                    let line = String(decoding: pending[..<newline], as: UTF8.self)
                    pending.removeSubrange(...newline)
                    DispatchQueue.main.async { self.consume(line, process: process) }
                }
            }
            process.waitUntilExit()
            DispatchQueue.main.async { self.finish(process, text: self.output, mode: mode) }
        }
        watchdog = Timer.scheduledTimer(withTimeInterval: 1, repeats: true) { [weak self, weak process] timer in
            guard let self = self, let process = process, self.task === process, process.isRunning else { timer.invalidate(); return }
            if self.cancelled || self.timedOut { return }
            if (looping && Date().timeIntervalSince(self.lastActivity) > 5) || (!looping && Date().timeIntervalSince(self.started) > 18) {
                self.timedOut = true; self.stopProcess(process)
            }
        }
    }
    func consume(_ line: String, process: Process) {
        guard task === process else { return }; lastActivity = Date()
        if line == "HEARTBEAT" { return }
        if line.hasPrefix("UHF_POWER_DBM=") { powerInfo.stringValue = "UHF attuale: " + line.dropFirst(14) + " dBm" }
        if line.hasPrefix("UID=") || line.hasPrefix("EPC=") {
            identifier = String(line.dropFirst(4)); sendIdentifier(identifier); result.stringValue = identifier; copy.isEnabled = true; readCount += 1
            status.stringValue = "Tag letto · letture: \(readCount)"; status.textColor = .systemGreen
            detail.stringValue = "Allontana il tag e attendi il messaggio di rimozione prima di riavvicinarlo."
        } else if line.hasPrefix("REMOVED=") {
            status.stringValue = "Tag allontanato · in attesa"; status.textColor = .labelColor
            detail.stringValue = "Riavvicina il tag per una nuova lettura. Letture: \(readCount)"
        } else if line == "READ_BEEP_FAILED" { delivery.stringValue = "Lettura ricevuta, ma il bip del lettore non è confermato." }
        else if line == "CONTINUOUS_READY" { status.stringValue = "Lettura continua attiva" }
        let event = line.hasPrefix("UID=") || line.hasPrefix("EPC=") || line.hasPrefix("REMOVED=")
        output += (event ? "[" + DateFormatter.localizedString(from: Date(), dateStyle: .none, timeStyle: .medium) + "] " : "") + line + "\n"
        if output.count > 24000 { output = String(output.suffix(20000)) }
        log.string = output; log.scrollToEndOfDocument(nil)
    }

    func stopProcess(_ process: Process) {
        guard process.isRunning else { return }; process.terminate(); stop.isEnabled = false
        status.stringValue = "Arresto in corso…"
        DispatchQueue.main.asyncAfter(deadline: .now() + 5) { [weak self, weak process] in
            guard let self = self, let process = process, self.task === process, process.isRunning else { return }
            self.timedOut = true; kill(process.processIdentifier, SIGKILL)
        }
    }
    @objc func cancel() { cancelled = true; if let p = task { stopProcess(p) } }
    func finish(_ process: Process, text: String, mode: String) {
        guard task === process else { return }; watchdog?.invalidate(); watchdog = nil; task = nil; continuous.isEnabled = true; beep.isEnabled = true; powerChoice.isEnabled = true; powerChoiceChanged(); output = text; log.string = text
        stop.isEnabled = false; actions.forEach { $0.isEnabled = true }
        let lines = text.components(separatedBy: .newlines)
        if timedOut { status.stringValue = "Tempo massimo superato"; detail.stringValue = "Chiusura forzata possibile: scollega e ricollega il lettore prima di riprovare." }
        else if process.terminationStatus == 7 { status.stringValue = "Risposta di arresto UHF mancante"; detail.stringValue = "Scollega e ricollega il lettore prima di riprovare." }
        else if process.terminationStatus == 9 { status.stringValue = "Potenza UHF non confermata"; detail.stringValue = "Regolazione o ripristino non riuscito: controlla il log." }
        else if process.terminationStatus == 8 { status.stringValue = "Controllo buzzer non riuscito"; detail.stringValue = "Configurazione o ripristino del buzzer non confermato: controlla il log." }
        else if cancelled { status.stringValue = "Prova interrotta"; detail.stringValue = "Puoi avviare una nuova prova." }
        else if process.terminationStatus == 0 {
            status.stringValue = mode == "power-get" ? powerInfo.stringValue : (identifier.isEmpty ? "Lettore disponibile" : (mode.hasPrefix("nfc") ? "UID NFC letto" : "EPC UHF letto")); status.textColor = .systemGreen
            detail.stringValue = lines.first(where: { $0.hasPrefix("HF_VERSION=") }).map { "Versione: " + $0.dropFirst(11) } ?? "Prova completata."
        } else {
            status.stringValue = "Prova non riuscita"; status.textColor = .systemOrange
            switch process.terminationStatus {
            case 2: detail.stringValue = "Lettore non trovato. Controlla cavo dati e collegamento USB."
            case 3: detail.stringValue = "Apertura HID non riuscita. Chiudi altre app che usano il lettore e riprova."
            case 5: detail.stringValue = "Nessun identificativo valido ricevuto. Riposiziona il tag e riprova."
            case 9: detail.stringValue = "Regolazione o ripristino della potenza UHF non riuscito. Controlla il log."
            case 8: detail.stringValue = "Configurazione o ripristino buzzer non riuscito. Controlla il log prima di riprovare."
            case 6: detail.stringValue = "Collega un solo lettore R1 per la prova."
            default: detail.stringValue = "Risposta assente o non valida. I dettagli sono nel log."
            }
        }
        if quitting { NSApp.reply(toApplicationShouldTerminate: true) }
    }
    func applicationShouldTerminate(_ sender: NSApplication) -> NSApplication.TerminateReply {
        if let process = task { quitting = true; cancelled = true; stopProcess(process); return .terminateLater }; return .terminateNow
    }
    func windowShouldClose(_ sender: NSWindow) -> Bool { NSApp.terminate(nil); return false }
}
let app = NSApplication.shared
let delegate = App(); app.delegate = delegate; app.run()
