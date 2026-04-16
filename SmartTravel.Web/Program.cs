using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using SmartTravel.Web;
using SmartTravel.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<WebAppState>();

builder.Services.AddHttpClient("ApiClient", client =>
{
    // Use the remote API address to stay in sync with MAUI
    client.BaseAddress = new Uri("http://43.131.3.78:5000/");
});

await builder.Build().RunAsync();
