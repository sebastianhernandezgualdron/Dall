using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dall.App.Models;

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(AppSettings))]
public partial class AppSettingsJsonContext : JsonSerializerContext
{
}
