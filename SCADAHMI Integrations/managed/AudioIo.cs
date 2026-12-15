public sealed record AudioIo(
    string CaptureDevice,
    string PlaybackDevice,
    int SampleRate = 48000,
    int? CaptureSampleRate = null,
    int ChunkSize = 1024);