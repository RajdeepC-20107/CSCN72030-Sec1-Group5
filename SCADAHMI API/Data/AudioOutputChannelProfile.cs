namespace SCADAHMI_API.Data;

/// <summary>Persistent EQ settings keyed by stable CoreAudio UID and physical channel index.</summary>
public sealed class AudioOutputChannelProfile
{
    public string Uid { get; set; } = "";
    public string CoreAudioUid { get; set; } = "";
    public int ChannelIndex { get; set; }
    public string Name { get; set; } = "";
    public int OutputChannels { get; set; }
    public string ProfileJson { get; set; } = "[]";
    public bool IsActiveOutput { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
