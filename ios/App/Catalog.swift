// Catalog.swift -- the languages (languages.txt: voice file, continent, Croatian name, shared with the
// Windows settings program) that have a voice file in espeak-data, and the variants (espeak-data/voices/!v).
import Foundation

struct Language: Hashable {
    let code: String
    let continent: String
    let name: String
}

enum Catalog {
    static let continents = ["Europa", "Azija", "Afrika", "Amerika", "Ostali jezici"]

    static let languages: [Language] = {
        let fm = FileManager.default
        let data = (Bundle.main.resourcePath ?? "") + "/espeak-data/voices"
        var known: [String: (String, String)] = [:]
        if let url = Bundle.main.url(forResource: "languages", withExtension: "txt"),
           let text = try? String(contentsOf: url, encoding: .utf8) {
            for line in text.split(separator: "\n") where !line.hasPrefix("#") {
                let p = line.split(separator: "|", omittingEmptySubsequences: false).map(String.init)
                if p.count == 3 { known[p[0]] = (p[1], p[2]) }
            }
        }
        var result: [Language] = []
        if let files = fm.enumerator(atPath: data) {
            for case let rel as String in files {
                if rel.hasPrefix("!v") || rel.hasPrefix("mb") || rel.hasPrefix("default") { continue }
                var dir: ObjCBool = false
                if !fm.fileExists(atPath: data + "/" + rel, isDirectory: &dir) || dir.boolValue { continue }
                let code = (rel as NSString).lastPathComponent
                let k = known[code]
                result.append(Language(code: code, continent: k?.0 ?? "Ostali jezici", name: k?.1 ?? code))
            }
        }
        return result.sorted { $0.name.localizedCompare($1.name) == .orderedAscending }
    }()

    static let variants: [String] = {
        let dir = (Bundle.main.resourcePath ?? "") + "/espeak-data/voices/!v"
        let names = (try? FileManager.default.contentsOfDirectory(atPath: dir)) ?? []
        return names.sorted { $0.localizedCaseInsensitiveCompare($1) == .orderedAscending }
    }()
}
