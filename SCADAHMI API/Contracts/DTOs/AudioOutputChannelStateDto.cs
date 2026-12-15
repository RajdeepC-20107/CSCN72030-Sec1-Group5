using SCADAHMI_Project;

namespace SCADAHMI_API.Contracts.DTOs;

public sealed record AudioOutputChannelStateDto(
    Guid Guid, string Name, string Uid, string CoreAudioUid, int ChannelIndex,
    int OutputChannels, double NominalRate, IReadOnlyList<EqualizerBandDto> Bands)
    : DeviceStateDto(Guid, Name)
{
    public AudioOutputChannelStateDto(AudioOutputChannel output) : this(
        output.Guid, output.Name, output.Uid, output.CoreAudioUid, output.ChannelIndex,
        output.OutputChannels, output.NominalRate,
        output.Equalizer.Bands.Select(b => new EqualizerBandDto(b.Type.ToString(), b.FreqHz, b.GainDb, b.Q)).ToArray()) { }
}
