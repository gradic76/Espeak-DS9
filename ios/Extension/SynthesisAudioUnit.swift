// SynthesisAudioUnit.swift -- eSpeak DS9 as a system voice: a speech synthesis provider Audio Unit
// (iOS 17+). The system sends SSML; the engine makes the samples; the render block hands them out.
import AVFoundation

/// The extension's entry point (NSExtensionPrincipalClass and factoryFunction in Info.plist).
public class AudioUnitFactory: NSObject, AUAudioUnitFactory {
    var auAudioUnit: AUAudioUnit?

    public func beginRequest(with context: NSExtensionContext) {}

    @objc public func createAudioUnit(with componentDescription: AudioComponentDescription) throws -> AUAudioUnit {
        let unit = try SynthesisAudioUnit(componentDescription: componentDescription, options: [])
        auAudioUnit = unit
        return unit
    }
}

public class SynthesisAudioUnit: AVSpeechSynthesisProviderAudioUnit {
    private let format: AVAudioFormat
    private var outputBus: AUAudioUnitBus
    private var busses: AUAudioUnitBusArray!
    private let lock = NSLock()
    private var buffer: [Float32] = []
    private var position = 0

    public override init(componentDescription: AudioComponentDescription, options: AudioComponentInstantiationOptions = []) throws {
        format = AVAudioFormat(commonFormat: .pcmFormatFloat32, sampleRate: Engine.shared.sampleRate, channels: 1, interleaved: false)!
        outputBus = try AUAudioUnitBus(format: format)
        try super.init(componentDescription: componentDescription, options: options)
        busses = AUAudioUnitBusArray(audioUnit: self, busType: .output, busses: [outputBus])
    }

    public override var outputBusses: AUAudioUnitBusArray { busses }

    /// Only the voices added in the app (author, 2027-01-02: no clutter in the system). When no shared
    /// place reaches the extension (a signature without app group or keychain group), the default
    /// variant of every language, so the system still has voices.
    public override var speechVoices: [AVSpeechSynthesisProviderVoice] {
        get {
            let shared = VoiceStore.loadShared()
            var voices = (shared ?? VoiceStore.defaults()).map { $0.providerVoice }
            // Temporary (build 6, 2027-01-02): what the extension itself sees, as the name of an extra
            // voice, which the app's diagnostics list (the app already reaches the keychain, the
            // extension apparently not).
            let place: String
            switch VoiceStore.place {
            case .group(let id)?: place = "grupa \(id)"
            case .keychain(let g)?: place = "privjesnik \(g)"
            case nil: place = "nema (" + VoiceStore.keychainCandidates.map { "\($0) \(Keychain.lastStatus[$0] ?? 0)" }.joined(separator: ", ") + ")"
            }
            let time = DateFormatter.localizedString(from: Date(), dateStyle: .none, timeStyle: .medium)
            let info = "Proširenje \(time): \(place); popis \(shared.map { "\($0.count)" } ?? "nema"); " +
                "potpis \(Profile.signed.keychainGroups.joined(separator: " ")); zadani \(Keychain.defaultGroup ?? "-"); " +
                "\(Bundle.main.bundleIdentifier ?? "-")"
            voices.insert(AVSpeechSynthesisProviderVoice(name: info, identifier: "hr.nemoviz.espeakds9.diag.default",
                                                         primaryLanguages: ["hr-HR"], supportedLanguages: ["hr-HR"]), at: 0)
            return voices
        }
        set { }
    }

    public override func synthesizeSpeechRequest(_ speechRequest: AVSpeechSynthesisProviderRequest) {
        let voice = VoiceStore.engineName(forIdentifier: speechRequest.voice.identifier)
        let samples = Engine.shared.synthesize(speechRequest.ssmlRepresentation, voice: voice, ssml: true)
        lock.lock()
        buffer = samples.map { Float32($0) / 32768 }
        position = 0
        lock.unlock()
    }

    public override func cancelSpeechRequest() {
        lock.lock()
        buffer = []
        position = 0
        lock.unlock()
    }

    public override var internalRenderBlock: AUInternalRenderBlock {
        return { [unowned self] actionFlags, _, frameCount, _, outputData, _, _ in
            let list = UnsafeMutableAudioBufferListPointer(outputData)
            guard let out = list[0].mData?.assumingMemoryBound(to: Float32.self) else { return kAudioUnitErr_NoConnection }
            let frames = Int(frameCount)
            self.lock.lock()
            let available = max(0, self.buffer.count - self.position)
            let n = min(frames, available)
            for i in 0..<n { out[i] = self.buffer[self.position + i] }
            for i in n..<frames { out[i] = 0 }
            self.position += n
            let finished = self.position >= self.buffer.count
            if finished {
                self.buffer = []
                self.position = 0
            }
            self.lock.unlock()
            list[0].mDataByteSize = UInt32(frames * MemoryLayout<Float32>.size)
            if finished { actionFlags.pointee = .offlineUnitRenderAction_Complete }
            return noErr
        }
    }
}
