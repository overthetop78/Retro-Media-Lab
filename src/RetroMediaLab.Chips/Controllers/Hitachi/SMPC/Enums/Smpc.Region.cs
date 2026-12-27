namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public enum SmpcRegion : byte
{
    AutoDetect = 0,
    Japan = 1,
    AsiaNtsc = 2,
    NorthAmerica = 4,
    CentralSouthAmericaNtsc = 5, // Historical code; reserved since Sega STN-31.
    Korea = 6, // Historical code; reserved since Sega STN-31.
    AsiaPal = 10, // Historical code; reserved since Sega STN-31.
    Europe = 12,
    CentralSouthAmericaPal = 13 // Historical code; reserved since Sega STN-31.
}
