using System.Text.Json.Serialization;
using Wavelength.Core.Rendering;

namespace Wavelength.Web.Interop;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(WaveformScene))]
internal sealed partial class SceneJsonContext : JsonSerializerContext;
