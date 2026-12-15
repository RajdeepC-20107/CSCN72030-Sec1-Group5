namespace SCADAHMI_Project;

/// <summary>A single physical CoreAudio output channel, normally connected to one speaker.</summary>
public sealed class AudioOutputChannel : Device
{
    public override string Name { get; set; } = "AudioOutputChannel";

    public AudioOutputChannel(string uid, string coreAudioUid, string name, int channelIndex, int outputChannels, double nominalRate)
    {
        if (string.IsNullOrWhiteSpace(uid)) throw new ArgumentException("A stable output-channel UID is required.", nameof(uid));
        if (string.IsNullOrWhiteSpace(coreAudioUid)) throw new ArgumentException("A CoreAudio device UID is required.", nameof(coreAudioUid));
        if (channelIndex < 0 || channelIndex >= outputChannels) throw new ArgumentOutOfRangeException(nameof(channelIndex));
        Uid = uid;
        CoreAudioUid = coreAudioUid;
        Name = name;
        ChannelIndex = channelIndex;
        OutputChannels = outputChannels;
        NominalRate = nominalRate;
    }

    /// <summary>Stable identifier combining CoreAudio UID and channel index.</summary>
    public string Uid { get; }
    public string CoreAudioUid { get; }
    public int ChannelIndex { get; }
    public int OutputChannels { get; }
    public double NominalRate { get; }
    public EqProfile Equalizer { get; private set; } = new(Array.Empty<EqBand>());

    /// <summary>Replaces this channel's EQ profile after it has been restored or applied.</summary>
    public void SetEqualizer(EqProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        Equalizer = profile;
    }
}
