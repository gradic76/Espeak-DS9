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

    private static var store: UserDefaults { UserDefaults(suiteName: groupID) ?? .standard }

    static func load() -> [StoredVoice] {
        guard let data = store.data(forKey: key),
              let voices = try? JSONDecoder().decode([StoredVoice].self, from: data) else { return [] }
        return voices
    }

    static func save(_ voices: [StoredVoice]) {
        if let data = try? JSONEncoder().encode(voices) { store.set(data, forKey: key) }
        AVSpeechSynthesisProviderVoice.updateSpeechVoices()   // the system asks the extension again
    }

    /// The engine voice name for a system voice identifier ("hr.nemoviz.espeakds9.<language>.<variant>");
    /// read from the identifier itself, so it works also without the app group. Croatian when unknown.
    static func engineName(forIdentifier id: String) -> String {
        let prefix = "hr.nemoviz.espeakds9."
        guard id.hasPrefix(prefix) else { return "hr" }
        let rest = String(id.dropFirst(prefix.count))
        guard let dot = rest.lastIndex(of: ".") else { return rest }
        let language = String(rest[..<dot]), variant = String(rest[rest.index(after: dot)...])
        return variant == "default" ? language : "\(language)+\(variant)"
    }

    /// The default variant of every language voice in espeak-data (the extension's own bundle).
    static func defaults() -> [StoredVoice] {
        let fm = FileManager.default
        let dir = (Bundle.main.resourcePath ?? "") + "/espeak-data/voices"
        var result: [StoredVoice] = []
        if let files = fm.enumerator(atPath: dir) {
            for case let rel as String in files {
                if rel.hasPrefix("!v") || rel.hasPrefix("mb") || rel.hasPrefix("default") { continue }
                var isDir: ObjCBool = false
                if !fm.fileExists(atPath: dir + "/" + rel, isDirectory: &isDir) || isDir.boolValue { continue }
                result.append(StoredVoice(language: (rel as NSString).lastPathComponent, variant: nil))
            }
        }
        return result.sorted { $0.language < $1.language }
    }

    /// Whether the app group container is there (a free signature may leave it out).
    static var groupAvailable: Bool {
        FileManager.default.containerURL(forSecurityApplicationGroupIdentifier: groupID) != nil
    }
}
