// VoiceStore.swift -- the voices the user added in the app (language + variant), shared with the
// speech synthesis extension through the app group; the extension offers them as system voices.
import AVFoundation

struct StoredVoice: Codable, Hashable {
    let language: String    // the engine's voice file: hr, en-us
    let variant: String?    // a file in espeak-data/voices/!v, nil = the default

    /// The engine's voice name: "hr", "hr+michael".
    var engineName: String { variant.map { "\(language)+\($0)" } ?? language }

    var identifier: String { "hr.nemoviz.espeakds9.\(language).\(variant ?? "default")" }

    var displayName: String { variant.map { "eSpeak DS9 \(language) + \($0)" } ?? "eSpeak DS9 \(language)" }

    /// BCP 47 for the system: which language VoiceOver lists the voice under.
    var bcp47: String {
        let map = ["en": "en-GB", "en-us": "en-US", "en-sc": "en-GB", "en-n": "en-GB", "en-rp": "en-GB",
                   "en-wm": "en-GB", "en-wi": "en-JM", "pt": "pt-BR", "pt-pt": "pt-PT", "es-la": "es-419",
                   "fr-be": "fr-BE", "zh": "zh-CN", "zh-yue": "zh-HK", "vi-hue": "vi-VN", "vi-sgn": "vi-VN",
                   "hy-west": "hy", "fa-pin": "fa", "hr": "hr-HR", "sr": "sr-Latn", "bs": "bs"]
        return map[language] ?? language
    }

    var providerVoice: AVSpeechSynthesisProviderVoice {
        AVSpeechSynthesisProviderVoice(name: displayName, identifier: identifier,
                                       primaryLanguages: [bcp47], supportedLanguages: [bcp47])
    }
}

enum VoiceStore {
    static let groupID = "group.hr.nemoviz.espeakds9"
    private static let key = "voices"

    private static var defaults: UserDefaults { UserDefaults(suiteName: groupID) ?? .standard }

    static func load() -> [StoredVoice] {
        guard let data = defaults.data(forKey: key),
              let voices = try? JSONDecoder().decode([StoredVoice].self, from: data) else { return [] }
        return voices
    }

    static func save(_ voices: [StoredVoice]) {
        if let data = try? JSONEncoder().encode(voices) { defaults.set(data, forKey: key) }
        AVSpeechSynthesisProviderVoice.updateSpeechVoices()   // the system asks the extension again
    }

    /// The engine voice name for a system voice identifier; Croatian when unknown.
    static func engineName(forIdentifier id: String) -> String {
        load().first { $0.identifier == id }?.engineName ?? "hr"
    }
}
