using System.Text.Json;
using System.Text.Json.Serialization;

namespace Soenneker.Validators.Email.Disposable.Online;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, GenerationMode = JsonSourceGenerationMode.Metadata,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, ReadCommentHandling = JsonCommentHandling.Skip, UseStringEnumConverter = true)]
[JsonSerializable(typeof(DisposableDomainBuffer))]
internal partial class DisposableDomainsJsonContext : JsonSerializerContext
{
}
