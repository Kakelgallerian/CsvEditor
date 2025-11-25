using CsvEditorApp.Client;
using CsvEditorApp.Domain.Interfaces;
using CsvEditorApp.Infrastructure;
using CsvEditorApp.Infrastructure.Persistence;
using Fluxor;
using Fluxor.Blazor.Web.ReduxDevTools;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

// Scan explicit assemblies: Application (effects), Client (features/UI), Domain (events/entities)
var applicationAssembly = typeof(CsvEditorApp.Application.Effects.DatasetEffects).Assembly;
var clientAssembly = typeof(CsvEditorApp.Client.App).Assembly;
var domainAssembly = typeof(CsvEditorApp.Domain.Entities.LocalRecord).Assembly;

builder.Services.AddFluxor(options =>
{
    options.ScanAssemblies(applicationAssembly, clientAssembly, domainAssembly)
           .UseRouting()
           .UseReduxDevTools();
});

// 2. Register Infrastructure Services (ILocalDbService implemented in CsvEditorApp.Infrastructure.Persistence)
builder.Services.AddScoped<ILocalDbService, LocalDbService>();

// 3. Register Domain Contracts with Infrastructure Implementations (IDatasetRepository implemented in CsvEditorApp.Infrastructure)
builder.Services.AddScoped<IDatasetRepository, DatasetRepository>();

await builder.Build().RunAsync();
