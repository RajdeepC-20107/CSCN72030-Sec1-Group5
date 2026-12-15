public sealed record AudioDevice(
    uint Id,
    string Name,
    string Uid,
    int OutputChannels,
    double NominalRate,
    IReadOnlyList<int> SupportedRates);