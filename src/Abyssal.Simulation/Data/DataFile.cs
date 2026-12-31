using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Abyssal.Simulation.Data;

/// <summary>
/// Reads JSON data files strictly, so that a misspelled or missing field is an error. Data files
/// are embedded in the assembly that uses them.
/// </summary>
public static class DataFile
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    public static T Parse<T>(string json) =>
        JsonSerializer.Deserialize<T>(json, Options) ?? throw new InvalidDataException("The data file is empty.");

    /// <summary>Reads a file embedded with its file name, such as "materials.json", as its logical name.</summary>
    public static string ReadEmbedded(Assembly assembly, string fileName)
    {
        using var stream = assembly.GetManifestResourceStream(fileName)
            ?? throw new FileNotFoundException($"{assembly.GetName().Name} has no embedded file '{fileName}'.", fileName);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
