namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal static class PicoMulticastConstants
{
    internal const byte ModeIsInclude = 1;
    internal const byte ModeIsExclude = 2;
    internal const byte ChangeToIncludeMode = 3;
    internal const byte ChangeToExcludeMode = 4;
    internal const byte AllowNewSources = 5;
    internal const byte BlockOldSources = 6;
    internal const byte EventDeleteGroup = 0;
    internal const byte EventCreateGroup = 1;
    internal const byte EventUpdateGroup = 2;
    internal const byte EventQueryReceived = 3;
    internal const byte EventReportReceived = 4;
    internal const byte EventTimerExpired = 5;
    internal const byte NoReport = 1;
}

internal sealed unsafe class PicoMulticastParameters
{
    internal byte Event;
    internal byte State;
    internal byte GeneralQuery;
    internal byte FilterMode;
    internal byte LastHost;
    internal ushort MaximumResponseTime;
    internal PicoAddress Link;
    internal PicoAddress Group;
    internal PicoTree? Filter;
    internal PicoFrame* Frame;
}

internal sealed class PicoMulticastGroup
{
    internal byte FilterMode;
    internal ushort ReferenceCount;
    internal PicoAddress Address;
    internal PicoTree Sources = null!;
}

internal sealed unsafe class PicoMulticastFilterParameters
{
    internal PicoMulticastParameters? Parameters;
    internal PicoTree? Allow;
    internal PicoTree? Block;
    internal PicoTree? Filter;
    internal ushort Sources;
    internal byte Protocol;
    internal byte RecordType;
    internal PicoMulticastGroup? Group;
    internal void* Link;
}

internal delegate sbyte PicoMulticastGenerateFilter(
    PicoMulticastFilterParameters filter, PicoMulticastParameters parameters);
