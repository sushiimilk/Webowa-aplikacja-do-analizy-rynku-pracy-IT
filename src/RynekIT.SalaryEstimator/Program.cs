using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RynekIT.Application.Abstractions;
using RynekIT.Infrastructure;
using RynekIT.SalaryEstimator;

const string ApiUserSecretsId = "c780b191-562d-48d4-b0b7-6924229ac64d";

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.Development.json")
    .AddUserSecrets(ApiUserSecretsId)
    .Build();

await using var services = new ServiceCollection()
    .AddInfrastructure(configuration, isDevelopment: false)
    .BuildServiceProvider();
await using var scope = services.CreateAsyncScope();

var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
var report = await SalaryEstimation.RefreshAsync(db, CancellationToken.None);

Console.WriteLine($"Wiersze z kwotą (UoP + B2B): {report.KnownSalaries}");
Console.WriteLine($"Ukryte pensje do oszacowania: {report.HiddenSalaries}");
Console.WriteLine($"MAE mediany (typ umowy + poziom): {report.BaselineMae:F0} PLN");
Console.WriteLine($"MAE modelu (ML.NET): {report.ModelMae:F0} PLN ({report.ModelMae / report.BaselineMae - 1:P1})");