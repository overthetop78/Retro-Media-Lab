using RetroMediaLab.Infrastructure.Settings;
using RetroMediaLab.Tests.Application.TestInfrastructure;
namespace RetroMediaLab.Tests.Application.SettingsStorage;
internal static class StorageLocationScenarios
{
    public static async Task Paths()
    {
        var result=RetroMediaLab.App.Services.Storage.StoragePaths.ResolveDataDirectory("virtual-roaming");
        Assert.Equal(Path.Combine("virtual-roaming","Retro Media Lab"),result);
        var module=RetroMediaLab.Emulation.Functions.EmulationStoragePathFunctions.ModuleDirectory(result,"sega");
        var configurations=RetroMediaLab.Emulation.Functions.EmulationStoragePathFunctions.ConfigurationsDirectory(module,"Dreamcast");
        var id=Guid.Parse("4d98f113-8653-420e-bd03-a3008043bdbe");
        Assert.Equal(Path.Combine(result,"Emulation","Machines","sega","Dreamcast","Configurations",id.ToString("N")),
            RetroMediaLab.Emulation.Functions.EmulationStoragePathFunctions.ConfigurationDirectory(configurations,id));
        var files=new SyntheticData();
        await SettingsRoundTripScenarios.Store(files).SaveAsync(new AppSettings());
        Assert.All(files.Calls,call=>Assert.StartsWith("virtual",call[(call.IndexOf(':')+1)..]));
        Assert.Equal(new[]{SettingsRoundTripScenarios.PathName},files.Files.Keys);
    }
}
