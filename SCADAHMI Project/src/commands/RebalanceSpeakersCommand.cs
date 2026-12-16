namespace SCADAHMI_Project;

/// <summary>
/// Command that rebalances stereo speakers for the people in the theatre.
/// Every speaker's focus moves to the middle of the target positions, and the
/// volumes are redistributed by how far each speaker is from that point, so a
/// speaker that is further away is louder and a closer one is quieter. The
/// average volume of the speakers stays the same, and no speaker goes above
/// its maximum volume (FR-006).
/// </summary>
public sealed class RebalanceSpeakersCommand
    : IDeviceCommand<RebalanceSpeakersCommandArgs>
{
    bool IDeviceCommand<RebalanceSpeakersCommandArgs>.Execute(
        DeviceRegistry deviceRegistry,
        RebalanceSpeakersCommandArgs args
    ) {
        Dictionary<Guid, StereoSpeaker> subscribed = deviceRegistry.GetDevicesOfType<StereoSpeaker>()
            .ToDictionary(d => d.Guid);

        List<StereoSpeaker> speakers = args.Speakers
            .Select(s => subscribed.GetValueOrDefault(s.Guid))
            .OfType<StereoSpeaker>()
            .DistinctBy(s => s.Guid)
            .ToList();

        List<Position3D> targets = args.Targets
            .Where(t => double.IsFinite(t.X) && double.IsFinite(t.Y) && double.IsFinite(t.Z))
            .ToList();

        if (speakers.Count == 0 || targets.Count == 0)
        {
            return false;
        }

        Position3D focus = new(
            targets.Average(t => t.X),
            targets.Average(t => t.Y),
            targets.Average(t => t.Z));

        double[] distances = speakers.Select(s => Distance(s.Position, focus)).ToArray();
        double meanDistance = distances.Average();
        double meanVolume = speakers.Average(s => s.Volume);

        bool changed = false;

        for (int i = 0; i < speakers.Count; i++)
        {
            StereoSpeaker speaker = speakers[i];

            if (speaker.FocusPosition != focus)
            {
                speaker.FocusPosition = focus;
                changed = true;
            }

            // With every speaker on the focus there is nothing to compare.
            if (meanDistance <= 0)
            {
                continue;
            }

            double held = Math.Clamp(meanVolume * distances[i] / meanDistance, 0, speaker.MaxVolume);

            if (speaker.Volume != held)
            {
                speaker.Volume = held;
                changed = true;
            }
        }

        return changed;
    }

    private static double Distance(Position3D from, Position3D to)
    {
        double dx = from.X - to.X;
        double dy = from.Y - to.Y;
        double dz = from.Z - to.Z;
        return Math.Sqrt(dx * dx + dy * dy + dz * dz);
    }
}
