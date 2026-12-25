using System.Globalization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Wavelength.Web;
using Wavelength.Web.Interop;
using Wavelength.Web.State;

var german = CultureInfo.GetCultureInfo("de-DE");
CultureInfo.DefaultThreadCurrentCulture = german;
CultureInfo.DefaultThreadCurrentUICulture = german;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.Services.AddSingleton<AudioImporter>();
builder.Services.AddSingleton<StudioState>();

await Browser.LoadAsync();
await builder.Build().RunAsync();
