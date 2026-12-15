// listen: names what a sound resembles, with the classifier that ships with macOS (offline). Used by sfx_check.py --ears.
//     listen 1.0 a.wav b.wav      window in seconds, then files      ->  a.wav <tab> duck_quack 0.81, speech 0.12, ...
import AVFoundation
import Foundation
import SoundAnalysis

final class Sink: NSObject, SNResultsObserving {
    var best: [String: Double] = [:]
    func request(_ request: SNRequest, didProduce result: SNResult) {
        for c in (result as? SNClassificationResult)?.classifications ?? [] { best[c.identifier] = max(best[c.identifier] ?? 0, c.confidence) }
    }
}

let window = Double(CommandLine.arguments.dropFirst().first ?? "") ?? 1.0
for path in CommandLine.arguments.dropFirst(2) {
    let name = (path as NSString).lastPathComponent
    do {
        let file = try SNAudioFileAnalyzer(url: URL(fileURLWithPath: path)), ask = try SNClassifySoundRequest(classifierIdentifier: .version1), sink = Sink()
        ask.windowDuration = CMTime(seconds: window, preferredTimescale: 44100)
        ask.overlapFactor = 0.8
        try file.add(ask, withObserver: sink)
        file.analyze()
        let top = sink.best.sorted { $0.value > $1.value }.prefix(6).filter { $0.value >= 0.03 }
        print(name + "\t" + top.map { "\($0.key) \(String(format: "%.2f", $0.value))" }.joined(separator: ", "))
    } catch { print(name + "\terror: \(error.localizedDescription)") }
}
