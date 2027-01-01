// Engine.swift -- the eSpeak DS9 engine in the app and in the extension: synchronous, text in,
// 16-bit mono samples out (22050 Hz). espeak-data is in the bundle's resources.
import Foundation

// The engine calls a C function with the samples; it collects them here (one synthesis at a time).
private var collected: [Int16] = []
private let synthCallback: @convention(c) (UnsafeMutablePointer<Int16>?, Int32, UnsafeMutablePointer<espeak_EVENT>?) -> Int32 = { wav, count, _ in
    if let wav = wav, count > 0 {
        collected.append(contentsOf: UnsafeBufferPointer(start: wav, count: Int(count)))
    }
    return 0
}

final class Engine {
    static let shared = Engine()

    /// Samples per second of what synthesize() returns.
    let sampleRate: Double
    private let lock = NSLock()

    private init() {
        let path = Bundle.main.resourcePath ?? ""   // the folder that holds espeak-data
        let rate = espeak_Initialize(AUDIO_OUTPUT_SYNCHRONOUS, 500, path, 0)
        sampleRate = rate > 0 ? Double(rate) : 22050
        espeak_SetSynthCallback(synthCallback)
    }

    /// Speaks text with an engine voice name ("hr", "hr+michael"); ssml: the text is SSML (the system's request).
    func synthesize(_ text: String, voice: String, ssml: Bool, rate: Int? = nil) -> [Int16] {
        lock.lock()
        defer { lock.unlock() }
        collected = []
        _ = espeak_SetVoiceByName(voice)
        if let rate = rate { _ = espeak_SetParameter(espeakRATE, Int32(rate), 0) }
        var flags = UInt32(espeakCHARS_UTF8)
        if ssml { flags |= UInt32(espeakSSML) }
        text.withCString { p in
            _ = espeak_Synth(p, strlen(p) + 1, 0, POS_CHARACTER, 0, flags, nil, nil)
        }
        _ = espeak_Synchronize()
        let result = collected
        collected = []
        return result
    }
}
