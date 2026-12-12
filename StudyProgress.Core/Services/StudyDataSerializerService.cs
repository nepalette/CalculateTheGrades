using System.Text;
using System.Text.Json;
using System.Xml.Serialization;
using StudyProgress.Core.Models;

namespace StudyProgress.Core.Services;

public sealed class StudyDataSerializerService
{
    private readonly AppLoggerService? _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public StudyDataSerializerService(AppLoggerService? logger = null)
    {
        _logger = logger;
    }

    public string SerializeToJson(StudyWorkspaceData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return JsonSerializer.Serialize(data, JsonOptions);
    }

    public StudyWorkspaceData DeserializeFromJson(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        return JsonSerializer.Deserialize<StudyWorkspaceData>(json, JsonOptions)
               ?? new StudyWorkspaceData();
    }

    public void SaveJsonToFile(string filePath, StudyWorkspaceData data)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(data);

        try
        {
            string? dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(dir))
                Directory.CreateDirectory(dir);

            string json = SerializeToJson(data);
            File.WriteAllText(filePath, json, Encoding.UTF8);
            _logger?.Info($"Saved workspace data to JSON: {filePath}");
        }
        catch (Exception ex)
        {
            _logger?.Error($"Failed to save JSON to {filePath}", ex);
            throw;
        }
    }

    public StudyWorkspaceData LoadJsonFromFile(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        if (!File.Exists(filePath))
        {
            _logger?.Warn($"JSON file not found, returning empty workspace: {filePath}");
            return new StudyWorkspaceData();
        }

        try
        {
            string json = File.ReadAllText(filePath, Encoding.UTF8);
            var result = DeserializeFromJson(json);
            _logger?.Info($"Loaded workspace data from JSON: {filePath}");
            return result;
        }
        catch (Exception ex)
        {
            _logger?.Error($"Failed to load JSON from {filePath}", ex);
            throw;
        }
    }

    public string SerializeToXml(StudyWorkspaceData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        var serializer = new XmlSerializer(typeof(StudyWorkspaceData));
        using var stringWriter = new Utf8StringWriter();
        serializer.Serialize(stringWriter, data);
        return stringWriter.ToString();
    }

    public StudyWorkspaceData DeserializeFromXml(string xml)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(xml);

        var serializer = new XmlSerializer(typeof(StudyWorkspaceData));
        using var reader = new StringReader(xml);
        return serializer.Deserialize(reader) as StudyWorkspaceData ?? new StudyWorkspaceData();
    }

    public void ExportXmlToFile(string filePath, StudyWorkspaceData data)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(data);

        try
        {
            string? dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(dir))
                Directory.CreateDirectory(dir);

            string xml = SerializeToXml(data);
            File.WriteAllText(filePath, xml, Encoding.UTF8);
            _logger?.Info($"Exported workspace data to XML: {filePath}");
        }
        catch (Exception ex)
        {
            _logger?.Error($"Failed to export XML to {filePath}", ex);
            throw;
        }
    }

    private sealed class Utf8StringWriter : StringWriter
    {
        public override Encoding Encoding => Encoding.UTF8;
    }
}