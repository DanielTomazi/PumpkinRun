using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using PumpkinRun;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.Services.AddScoped(_ => new HttpClient());

await builder.Build().RunAsync();
