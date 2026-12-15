using SCADAHMI_Project;

namespace SCADAHMI_API.Contracts.DTOs;

public sealed record AudioOutputChannelDto(
    string Uid, string CoreAudioUid, string Name, int ChannelIndex,
    int OutputChannels, double NominalRate, IReadOnlyList<EqualizerBandDto> Bands)
{
    public static AudioOutputChannelDto From(AudioOutputChannel channel) => new(
        channel.Uid, channel.CoreAudioUid, channel.Name, channel.ChannelIndex,
        channel.OutputChannels, channel.NominalRate,
        channel.Equalizer.Bands.Select(b => new EqualizerBandDto(b.Type.ToString(), b.FreqHz, b.GainDb, b.Q)).ToArray());
}

public sealed record EqualizerBandDto(string Type, double FrequencyHz, double GainDb, double Q);
