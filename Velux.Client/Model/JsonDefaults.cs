using System.Text.Json;
using System.Text.Json.Serialization;

namespace Velux.Client.Model;

// Fælles JSON-indstillinger, så klienten læser og skriver JSON på samme måde som API'et.
internal static class JsonDefaults
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        ReferenceHandler = ReferenceHandler.IgnoreCycles
    };
}
