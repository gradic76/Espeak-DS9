// ContentView.swift -- the app's one screen: continent, language and variant (instead of the Windows
// tree), rate, pitch and volume (not wired yet), Test and Add, the added voices, Help and About.
// Texts are Croatian for now; they move to localization files before the first release.
import SwiftUI
import AVFoundation

struct ContentView: View {
    @State private var continent = "Europa"
    @State private var languageCode = "hr"
    @State private var variant = ""          // "" = the default variant
    @State private var rate = 100.0
    @State private var pitch = 50.0
    @State private var volume = 100.0
    @State private var voices = VoiceStore.load()
    @State private var message: String?
    @State private var systemVoices: [String] = []

    private func countSystemVoices() {
        systemVoices = AVSpeechSynthesisVoice.speechVoices()
            .filter { $0.identifier.hasPrefix("hr.nemoviz.espeakds9") }
            .map { "\($0.name) (\($0.language))" }
    }

    private let sample = "Dobar dan, ovo je proba glasa eSpeak DS9."

    private var languagesHere: [Language] { Catalog.languages.filter { $0.continent == continent } }

    private var chosen: StoredVoice { StoredVoice(language: languageCode, variant: variant.isEmpty ? nil : variant) }

    var body: some View {
        NavigationStack {
            Form {
                Section("Glas") {
                    Picker("Kontinent", selection: $continent) {
                        ForEach(Catalog.continents, id: \.self) { Text($0) }
                    }
                    .onChange(of: continent) { _, _ in
                        if !languagesHere.contains(where: { $0.code == languageCode }) {
                            languageCode = languagesHere.first?.code ?? "hr"
                        }
                    }
                    Picker("Jezik", selection: $languageCode) {
                        ForEach(languagesHere, id: \.code) { Text($0.name).tag($0.code) }
                    }
                    Picker("Varijanta", selection: $variant) {
                        Text("zadana").tag("")
                        ForEach(Catalog.variants, id: \.self) { Text($0).tag($0) }
                    }
                }

                Section("Osnovne postavke") {
                    LabeledSlider(title: "Brzina (posto)", value: $rate, range: 20...420, step: 4)
                    LabeledSlider(title: "Visina", value: $pitch, range: 0...100, step: 1)
                    LabeledSlider(title: "Glasnoća (posto)", value: $volume, range: 0...200, step: 2)
                }

                Section {
                    Button("Test") {
                        let v = chosen
                        DispatchQueue.global(qos: .userInitiated).async {
                            let samples = Engine.shared.synthesize(sample, voice: v.engineName, ssml: false)
                            DispatchQueue.main.async { Player.shared.play(samples) }
                        }
                    }
                    Button("Dodaj") {
                        if !voices.contains(chosen) {
                            voices.append(chosen)
                            VoiceStore.save(voices)
                            message = "Glas \(chosen.displayName) je dodan. Izaberite ga u postavkama VoiceOvera, pod Govor."
                        } else {
                            message = "Glas \(chosen.displayName) je već dodan."
                        }
                    }
                }

                Section("Dodani glasovi") {
                    if voices.isEmpty {
                        Text("Još nema dodanih glasova.")
                    }
                    ForEach(voices, id: \.self) { Text($0.displayName) }
                        .onDelete { set in
                            voices.remove(atOffsets: set)
                            VoiceStore.save(voices)
                        }
                }

                // Temporary: does the voice reach the system? (2027-01-02, first test on the phone)
                Section("Dijagnostika") {
                    ForEach(VoiceStore.diagnostics, id: \.self) { Text($0) }
                    Text("Sustav vidi DS9 glasova: \(systemVoices.count)")
                    ForEach(systemVoices.filter { $0.hasPrefix("Proširenje") } + systemVoices.filter { !$0.hasPrefix("Proširenje") }.prefix(3), id: \.self) { Text($0) }
                    Button("Osvježi glasove u sustavu") {
                        AVSpeechSynthesisProviderVoice.updateSpeechVoices()
                        DispatchQueue.main.asyncAfter(deadline: .now() + 2) { countSystemVoices() }
                    }
                }

                Section {
                    Button("Pomoć") { message = "Pomoć je u pripremi." }
                    Button("O programu") {
                        let v = Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? ""
                        message = "eSpeak DS9 \(v)\n\nDizajn i projekt: Nemoguća vizija\nKodiranje: Claude (Anthropic)\n\nLicenca: GNU GPL, inačica 3."
                    }
                }
            }
            .navigationTitle("eSpeak DS9")
            .onAppear { VoiceStore.publishIfNeeded(); countSystemVoices() }
            .alert(message ?? "", isPresented: Binding(get: { message != nil }, set: { if !$0 { message = nil } })) {
                Button("U redu", role: .cancel) {}
            }
        }
    }
}

/// A slider with its name and value for VoiceOver (the value is read as a number, not a percentage of the range).
struct LabeledSlider: View {
    let title: String
    @Binding var value: Double
    let range: ClosedRange<Double>
    let step: Double

    var body: some View {
        VStack(alignment: .leading) {
            Text("\(title): \(Int(value))").accessibilityHidden(true)
            Slider(value: $value, in: range, step: step)
                .accessibilityLabel(title)
                .accessibilityValue("\(Int(value))")
        }
    }
}
