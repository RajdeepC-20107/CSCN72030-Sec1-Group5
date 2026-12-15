using System.Text.Json.Serialization;

namespace SCADAHMI_Project;

public sealed record SetEqualizerCommandArgs(
    string DeviceUid,
    EqProfile Profile,
    [property: JsonIgnore] Action<string, EqProfile> ApplyProfile
) : CommandArgs;
