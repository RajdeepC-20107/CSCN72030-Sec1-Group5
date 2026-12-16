using System;

namespace SCADAHMI_Project;

/// <summary>
/// Device representing any form of lights.
/// Data file value: light level in percent (0 = off, 100 = full brightness).
/// </summary>
public class Lights : DataFileDevice
{
    /// <summary>Parameterized constructor for a Lights object.</summary>
    /// <param name="dataFilePath">The data file to read. Defaults to the bundled lights.csv.</param>
    public Lights(string? dataFilePath = null)
        : base(dataFilePath ?? DataFilePaths.Lights) { }

    public override string Name { get; set; } = nameof(Lights);

    /// <summary>
    /// The current light level in percent, from the data file.
    /// It is kept between MinimumBrightness and MaximumBrightness.
    /// </summary>
    public double Brightness { get; private set; } = 100;
    
    /// <summary>
    /// The level the lights have been asked to be at, in percent. The data
    /// file overwrites <see cref="Brightness"/> on every poll, so the level
    /// set by the operator or by the automatic rules is kept here.
    /// It is held between MinimumBrightness and MaximumBrightness.
    /// </summary>
    public double TargetBrightness
    {
        get;
        set => field = Math.Clamp(value, MinimumBrightness, MaximumBrightness);
    } = 100;

    /// <summary>
    /// The level the lights had when the current show started, in percent,
    /// or null when no show has recorded one. It is used to bring the lights
    /// back when the show ends.
    /// </summary>
    public double? LevelBeforeShow { get; set; }

    /// <summary>
    /// The level the show rules last gave the lights, in percent, or null
    /// when no show has recorded one. A target that differs from it means
    /// the operator changed the lights by hand since.
    /// </summary>
    public double? AutomaticLevel { get; set; }

    /// <summary>
    /// Whether the lights have been dimmed or not.
    /// </summary>
    public bool IsDimmed { get; set; } = false;

    /// <summary>
    /// The minimum brightness a light can be (0%)
    /// </summary>
    private static readonly ushort MIN_BRIGHTNESS = 0;

    /// <summary>
    /// The maximum brightness a light can be (100%)
    /// </summary>
    private static readonly ushort MAX_BRIGHTNESS = 100;

    /// <summary>
    /// The minimum brightness of the light.
    /// </summary>
    public ushort MinimumBrightness
    {
        get;
        set { 
            field = Math.Clamp(value, MIN_BRIGHTNESS, MAX_BRIGHTNESS); 
            if(MaximumBrightness < field) {
                MaximumBrightness = field;
            }
            Brightness = Math.Clamp(Brightness, MinimumBrightness, MaximumBrightness);
            TargetBrightness = Math.Clamp(TargetBrightness, MinimumBrightness, MaximumBrightness);
        }
    } = 10;

    /// <summary>
    /// The maximum brightness of the light
    /// </summary>
    public ushort MaximumBrightness { 
        get; set
        {
            field = Math.Clamp(value, MIN_BRIGHTNESS, MAX_BRIGHTNESS);
            if(MinimumBrightness > field) {
                MinimumBrightness = field;
            }
            Brightness = Math.Clamp(Brightness, MinimumBrightness, MaximumBrightness);
            TargetBrightness = Math.Clamp(TargetBrightness, MinimumBrightness, MaximumBrightness);
        } 
    } = 100;

    /// <summary>
    /// The red value of the light in RGB.
    /// </summary>
    public byte Red { get; set; } = 255;

    /// <summary>
    /// The green value of the light in RGB.
    /// </summary>
    public byte Green { get; set; } = 255;
    
    /// <summary>
    /// The blue value of the light in RGB.
    /// </summary>
    public byte Blue { get; set; } = 255;

    protected override void OnSample(DeviceReading reading)
    {
        Brightness = Math.Clamp(reading.Value, MinimumBrightness, MaximumBrightness);
    }
}
