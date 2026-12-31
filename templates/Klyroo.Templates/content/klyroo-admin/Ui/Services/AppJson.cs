using System.Text.Json;
using System.Text.Json.Serialization;

namespace KlyrooAdminApp.Services;

/// <summary>The rows the browser keeps, listed once for the source generator so that no reflection is needed (the app can be trimmed).</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Customer))]
[JsonSerializable(typeof(Order))]
public sealed partial class AppJson : JsonSerializerContext;
