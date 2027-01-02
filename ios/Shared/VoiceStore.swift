// VoiceStore.swift -- the voices the user added in the app (language + variant), shared with the
// speech synthesis extension; the extension offers them as system voices.
import AVFoundation
import Security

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

    /// Where the list lives, shared by the app and the extension. The app group first: its name may
    /// differ from ours when the signing tool renames the identifiers, so the names from the signing
    /// profile are tried too. Without a group, a keychain access group of the team (free profiles
    /// usually allow "TEAM.*"). nil: nothing shared is reachable.
    enum Place { case group(String), keychain(String) }

    static var place: Place? {
        for id in groupCandidates where FileManager.default.containerURL(forSecurityApplicationGroupIdentifier: id) != nil {
            return .group(id)
        }
        for group in keychainCandidates where Keychain.probe(group: group) {
            return .keychain(group)
        }
        return nil
    }

    static var groupCandidates: [String] {
        var ids = [groupID]
        // AltStore registers the group as "<our name>.<TEAM>" and lists the real names in ALTAppGroups.
        let alt = Bundle.main.object(forInfoDictionaryKey: "ALTAppGroups") as? [String] ?? []
        for g in alt + Profile.current.appGroups + Profile.signed.appGroups where !ids.contains(g) { ids.append(g) }
        return ids
    }

    static var keychainCandidates: [String] {
        var groups: [String] = []
        if let team = Profile.current.team { groups.append("\(team).hr.nemoviz.espeakds9.shared") }
        // What the signature really allows (the signing tool may narrow the profile's "TEAM.*").
        // Build 4 (2027-01-02): Sideloadly signs "TEAM.*" instead of our group, and TEAM.<name> gets
        // -34018; the keychain seems to take the signed value literally, so "TEAM.*" itself is tried too
        // (the app and the extension both carry it).
        for g in Profile.signed.keychainGroups {
            var names = [g]
            if g.hasSuffix("*") { names.insert(String(g.dropLast()) + "hr.nemoviz.espeakds9.shared", at: 0) }
            for name in names where !groups.contains(name) { groups.append(name) }
        }
        return groups
    }

    /// The added voices, or nil when no shared place is reachable or nothing was ever saved there.
    static func loadShared() -> [StoredVoice]? {
        guard let place = place else { return nil }
        let data: Data?
        switch place {
        case .group(let id): data = UserDefaults(suiteName: id)?.data(forKey: key)
        case .keychain(let group): data = Keychain.read(group: group)
        }
        guard let d = data else { return nil }
        return try? JSONDecoder().decode([StoredVoice].self, from: d)
    }

    static func load() -> [StoredVoice] {
        if let shared = loadShared() { return shared }
        guard let data = UserDefaults.standard.data(forKey: key),
              let voices = try? JSONDecoder().decode([StoredVoice].self, from: data) else { return [] }
        return voices
    }

    static func save(_ voices: [StoredVoice]) {
        guard let data = try? JSONEncoder().encode(voices) else { return }
        UserDefaults.standard.set(data, forKey: key)
        switch place {
        case .group(let id)?: UserDefaults(suiteName: id)?.set(data, forKey: key)
        case .keychain(let group)?: _ = Keychain.write(data, group: group)
        case nil: break
        }
        AVSpeechSynthesisProviderVoice.updateSpeechVoices()   // the system asks the extension again
    }

    /// The app writes its list once, so that from then on the extension offers only the added voices.
    static func publishIfNeeded() {
        if place != nil && loadShared() == nil { save(load()) }
    }

    /// For the diagnostics section: what the signature allows and where the list goes.
    static var diagnostics: [String] {
        let p = Profile.current
        var lines = ["Identifikator: \(Bundle.main.bundleIdentifier ?? "-")",
                     "Tim: \(p.team ?? "nema profila")",
                     "Grupe u profilu: \(p.appGroups.isEmpty ? "nema" : p.appGroups.joined(separator: ", "))",
                     "Privjesnik u profilu: \(p.keychainGroups.isEmpty ? "nema" : p.keychainGroups.joined(separator: ", "))",
                     "Privjesnik u potpisu: \(Profile.signed.keychainGroups.isEmpty ? "nema" : Profile.signed.keychainGroups.joined(separator: ", "))",
                     "Grupe u potpisu: \(Profile.signed.appGroups.isEmpty ? "nema" : Profile.signed.appGroups.joined(separator: ", "))",
                     "AltStore grupe: \((Bundle.main.object(forInfoDictionaryKey: "ALTAppGroups") as? [String])?.joined(separator: ", ") ?? "nema")"]
        switch place {
        case .group(let id)?:
            lines.append("Popis ide u zajedničku mapu \(id)")
        case .keychain(let group)?:
            lines.append("Popis ide u privjesnik \(group)")
        case nil:
            let codes = keychainCandidates.map { "\($0) \(Keychain.lastStatus[$0] ?? 0)" }.joined(separator: ", ")
            lines.append("Zajedničko mjesto nedostupno (privjesnik: \(codes))")
        }
        lines.append("Zadani privjesnik: \(Keychain.defaultGroup ?? "nepoznat")")
        return lines
    }

    /// The engine voice name for a system voice identifier ("hr.nemoviz.espeakds9.<language>.<variant>");
    /// read from the identifier itself, so it works also without a shared place. Croatian when unknown.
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

    /// Whether a shared place is reachable (a free signature may leave the app group out).
    static var groupAvailable: Bool { place != nil }
}

/// The signing profile inside the bundle (embedded.mobileprovision): a signed plist, read as text.
struct Profile {
    var team: String?
    var appGroups: [String] = []
    var keychainGroups: [String] = []

    static let current: Profile = {
        var p = Profile()
        guard let url = Bundle.main.url(forResource: "embedded", withExtension: "mobileprovision"),
              let raw = try? Data(contentsOf: url),
              let start = raw.range(of: Data("<?xml".utf8)),
              let end = raw.range(of: Data("</plist>".utf8), in: start.lowerBound..<raw.endIndex),
              let obj = try? PropertyListSerialization.propertyList(from: raw.subdata(in: start.lowerBound..<end.upperBound),
                                                                    options: [], format: nil),
              let plist = obj as? [String: Any]
        else { return p }
        p.team = (plist["TeamIdentifier"] as? [String])?.first ?? (plist["ApplicationIdentifierPrefix"] as? [String])?.first
        let ent = plist["Entitlements"] as? [String: Any] ?? [:]
        p.appGroups = ent["com.apple.security.application-groups"] as? [String] ?? []
        p.keychainGroups = ent["keychain-access-groups"] as? [String] ?? []
        return p
    }()

    /// The entitlements of the running binary's own signature (an XML plist inside the executable),
    /// which is what the system enforces; the profile only says what may be signed.
    static let signed: Profile = {
        var p = Profile()
        guard let path = Bundle.main.executablePath,
              let raw = try? Data(contentsOf: URL(fileURLWithPath: path), options: .alwaysMapped) else { return p }
        var from = raw.startIndex
        while let start = raw.range(of: Data("<?xml".utf8), in: from..<raw.endIndex),
              let end = raw.range(of: Data("</plist>".utf8), in: start.lowerBound..<raw.endIndex) {
            from = end.upperBound
            guard let obj = try? PropertyListSerialization.propertyList(from: raw.subdata(in: start.lowerBound..<end.upperBound),
                                                                        options: [], format: nil),
                  let ent = obj as? [String: Any], ent["application-identifier"] != nil || ent["keychain-access-groups"] != nil
            else { continue }
            p.team = ent["com.apple.developer.team-identifier"] as? String
            p.appGroups = ent["com.apple.security.application-groups"] as? [String] ?? []
            p.keychainGroups = ent["keychain-access-groups"] as? [String] ?? []
            break
        }
        return p
    }()
}

/// One keychain item holding the voice list, in an access group both the app and the extension may use.
enum Keychain {
    private static let service = "hr.nemoviz.espeakds9.voices"
    static var lastStatus: [String: OSStatus] = [:]

    private static func query(_ group: String) -> [String: Any] {
        [kSecClass as String: kSecClassGenericPassword, kSecAttrService as String: service,
         kSecAttrAccount as String: "voices", kSecAttrAccessGroup as String: group]
    }

    /// Whether the group is usable: an item is there, or one can be written (an empty one, = nothing saved).
    static func probe(group: String) -> Bool {
        var status = SecItemCopyMatching(query(group) as CFDictionary, nil)
        if status == errSecItemNotFound {
            var add = query(group)
            add[kSecValueData as String] = Data()
            add[kSecAttrAccessible as String] = kSecAttrAccessibleAfterFirstUnlock
            status = SecItemAdd(add as CFDictionary, nil)
        }
        lastStatus[group] = status
        return status == errSecSuccess || status == errSecDuplicateItem
    }

    /// The saved list; nil when nothing was saved yet.
    static func read(group: String) -> Data? {
        var q = query(group)
        q[kSecReturnData as String] = true
        var out: AnyObject?
        guard SecItemCopyMatching(q as CFDictionary, &out) == errSecSuccess,
              let d = out as? Data, !d.isEmpty else { return nil }
        return d
    }

    /// The access group the system gives an item saved without one (the first group the signature allows).
    static var defaultGroup: String? {
        let probe: [String: Any] = [kSecClass as String: kSecClassGenericPassword,
                                    kSecAttrService as String: service, kSecAttrAccount as String: "default-probe"]
        var add = probe
        add[kSecValueData as String] = Data()
        let added = SecItemAdd(add as CFDictionary, nil)
        var q = probe
        q[kSecReturnAttributes as String] = true
        var out: AnyObject?
        let status = SecItemCopyMatching(q as CFDictionary, &out)
        SecItemDelete(probe as CFDictionary)
        guard status == errSecSuccess, let attrs = out as? [String: Any] else { return "greška \(added)/\(status)" }
        return attrs[kSecAttrAccessGroup as String] as? String
    }

    static func write(_ data: Data, group: String) -> Bool {
        let status = SecItemUpdate(query(group) as CFDictionary, [kSecValueData as String: data] as CFDictionary)
        if status == errSecItemNotFound {
            var add = query(group)
            add[kSecValueData as String] = data
            add[kSecAttrAccessible as String] = kSecAttrAccessibleAfterFirstUnlock
            return SecItemAdd(add as CFDictionary, nil) == errSecSuccess
        }
        return status == errSecSuccess
    }
}
