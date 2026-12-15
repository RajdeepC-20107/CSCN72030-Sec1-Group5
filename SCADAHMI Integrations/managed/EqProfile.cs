public sealed record EqProfile(IReadOnlyList<EqBand> Bands)
{
    public const double MaxBoostDb = 6.0;
    public const double MaxCutDb = -18.0;
    public const double HeadroomMarginDb = 0.5;
    public const int MaxBands = 16;
}
public sealed record ChannelEqProfile(int ChannelIndex, EqProfile Profile);
