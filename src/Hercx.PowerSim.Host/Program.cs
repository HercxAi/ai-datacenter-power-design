using System.Text.Json;
using Hercx.PowerSim.Simulation;

var scenario = args.Length > 0 && Enum.TryParse<PlantScenario>(args[0], ignoreCase: true, out var parsed)
    ? parsed
    : PlantScenario.Normal;

var plant = new PowerPlantSimulator();
plant.ApplyScenario(scenario);
for (var i = 0; i < 20; i++)
{
    plant.Tick(1.0);
}

var telemetry = plant.CaptureTelemetry();
var json = JsonSerializer.Serialize(telemetry, new JsonSerializerOptions { WriteIndented = true });

var repoRoot = FindRepoRoot();
var telemetryDir = Path.Combine(repoRoot, "dashboard", "telemetry");
Directory.CreateDirectory(telemetryDir);
var livePath = Path.Combine(telemetryDir, "live.json");
await File.WriteAllTextAsync(livePath, json);

Console.WriteLine($"Hercx PowerSim — scenario {telemetry.Scenario}");
Console.WriteLine($"Facility {telemetry.FacilityLoadMw:F1} MW | IT {telemetry.ItLoadMw:F1} MW | PUE {telemetry.Pue:F3}");
Console.WriteLine($"Utility A {telemetry.UtilityAMw:F1} MW | Utility B {telemetry.UtilityBMw:F1} MW | BESS {telemetry.BessMw:F1} MW | Gens {telemetry.GeneratorMw:F1} MW");
Console.WriteLine(telemetry.RedundancyStatus);
Console.WriteLine($"Telemetry written to {livePath}");

static string FindRepoRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null)
    {
        if (File.Exists(Path.Combine(dir.FullName, "Hercx.PowerSim.sln")))
        {
            return dir.FullName;
        }

        dir = dir.Parent;
    }

    return Directory.GetCurrentDirectory();
}
