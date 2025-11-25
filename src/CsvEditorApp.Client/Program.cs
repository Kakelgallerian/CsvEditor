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

// Ensure we reference a type in the application assembly that contains our ImportEffects and reducers
var applicationAssembly = typeof(CsvEditorApp.Application.Effects.ImportEffects).Assembly;
var clientAssembly = typeof(CsvEditorApp.Client.App).Assembly;
var domainAssembly = typeof(CsvEditorApp.Domain.Entities.LocalRecord).Assembly;

builder.Services.AddFluxor(options =>
{
    options.ScanAssemblies(applicationAssembly, clientAssembly, domainAssembly)
           .UseRouting()
           .UseReduxDevTools();
});

builder.Services.AddScoped<ILocalDbService, LocalDbService>();
builder.Services.AddScoped<IDatasetRepository, DatasetRepository>();
await builder.Build().RunAsync();
