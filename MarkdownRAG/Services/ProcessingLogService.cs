using MarkdownRAG.Models;

namespace MarkdownRAG.Services;

public static class ProcessingLogService
{
    private static readonly string _baseFolder = "processing-logs";

    public static async Task<string> SaveProcessingLogAsync(IEnumerable<ProcessingLog> logs)
    {
        var logFileName = $"{DateTime.UtcNow:yyyy-MM-dd}-processing-log.json";
        var logFilePath = Path.Combine(_baseFolder, logFileName);
        Directory.CreateDirectory(_baseFolder);
        System.Text.Json.JsonSerializerOptions options = new() { WriteIndented = true };
        await File.WriteAllTextAsync(logFilePath, System.Text.Json.JsonSerializer.Serialize(logs, options));
        return logFilePath;
    }
}