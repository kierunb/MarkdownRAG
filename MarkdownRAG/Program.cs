using MarkdownRAG.Models;
using MarkdownRAG.Services;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

#region Host Configuration (DI, Logging, Configuration)

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration.AddUserSecrets<Program>();
builder.Logging.AddFile(o => o.RootPath = builder.Environment.ContentRootPath);

builder.Services.AddSingleton<AzureAiSearchService>();
builder.Services.AddSingleton<AzureFoundryService>();

using IHost host = builder.Build();

#endregion

#region Configuration and Dependency Injection

IConfiguration config = host.Services.GetRequiredService<IConfiguration>();
ILogger<Program> appLogger = host.Services.GetRequiredService<ILogger<Program>>();
AzureAiSearchService searchService = host.Services.GetRequiredService<AzureAiSearchService>();
AzureFoundryService foundryService = host.Services.GetRequiredService<AzureFoundryService>();

string markdownFolder = builder.Configuration["MarkdownFolder"]!;
string indexName = builder.Configuration["AzureAISearch:IndexName"]!;

var embeddingGenerator = foundryService.GetEmbeddingGenerator();

appLogger.LogInformation("Application host started and configured.");

#endregion


try
{
    ArgumentNullException.ThrowIfNullOrEmpty(
        config["AzureAISearch:IndexName"],
        "Azure AI Search index name is not configured."
    );
    ArgumentNullException.ThrowIfNullOrEmpty(
        config["MarkdownFolder"],
        "Azure Foundry markdown folder is not configured."
    );

    if (!Directory.Exists(markdownFolder))
    {
        appLogger.LogError("Markdown folder does not exist: {Folder}", markdownFolder);
        Environment.Exit(-1);
    }

    //HACK: Delete the index if it exists, for testing purposes
    //await searchService.DeleteIndexAsync(indexName);

    if (!await searchService.IndexExistsAsync(indexName))
        await searchService.CreateOrUpdateVectorIndexAsync(indexName);
    else
        appLogger.LogInformation("Index '{IndexName}' already exists.", indexName);

    MarkdownChunker markdownChunker = new(embeddingGenerator);

    string[] files = Directory.GetFiles(markdownFolder, "*.md", SearchOption.AllDirectories);
    List<ProcessingLog> processingLogs = [];
    int totalChunks = 0;
    int fileCount = 0;
    var sw = new Stopwatch();

    appLogger.LogInformation(
        "Found {Count} markdown files in folder: {Folder}",
        files.Length,
        markdownFolder
    );

    sw.Start();

    foreach (var file in files)
    {
        try
        {
            // TODO: if newer file exists, skip processing or delete the existing index entry for this file and reprocess it
            await searchService.DeleteDocumentsForFileNameAsync(
                fileName: Path.GetFileName(file),
                indexName
            );

            appLogger.LogInformation(
                "Processing file {FileCount}/{TotalFiles}: {File}",
                ++fileCount,
                files.Length,
                file
            );
            
            DocumentChunk[] documentChunks = await markdownChunker.CreateDocumentChunks(
                file,
                calculateEmbeddings: true
            );

            totalChunks += documentChunks.Length;
            
            appLogger.LogInformation(
                "Created {Count} document chunks for file: {File}",
                documentChunks.Length,
                file
            );

            appLogger.LogInformation(
                "Uploading {Count} document chunks for file: {File}",
                documentChunks.Length,
                file
            );
            
            await searchService.UploadDocumentChunksAsync(documentChunks, indexName);
            
            appLogger.LogInformation(
                "Uploaded {Count} document chunks for file: {File}",
                documentChunks.Length,
                file
            );

            processingLogs.Add(new ProcessingLog
            {
                FileName = Path.GetFileName(file),
                FilePath = file,
                FileSize = new FileInfo(file).Length,
                FileCreationTime = new FileInfo(file).CreationTime,
                FileHash = HashService.ComputeHash(File.ReadAllText(file)),
                ChunkCount = documentChunks.Length
            });

        }
        catch (Exception ex)
        {
            appLogger.LogError(ex, "Error processing file: {File}", file);
        }

    }

    string logFilePath = await ProcessingLogService.SaveProcessingLogAsync(processingLogs);
    appLogger.LogInformation("Processing log saved to: {LogFilePath}", logFilePath);

    sw.Stop();
    string elapsedTime = String.Format(
        "{0:00}:{1:00}:{2:00}.{3:00}",
        sw.Elapsed.Hours,
        sw.Elapsed.Minutes,
        sw.Elapsed.Seconds,
        sw.Elapsed.Milliseconds / 10
    );

    appLogger.LogInformation(
        "All files processed successfully. Total files: {FileCount}, Total document chunks: {ChunkCount}",
        files.Length,
        totalChunks
    );
    appLogger.LogInformation("Total processing time: {ElapsedTime}", elapsedTime);

    Environment.Exit(0);
}
catch (Exception ex)
{
    appLogger.LogError(ex, "An error occurred during processing.");
    Environment.Exit(-1);
}

//host.Run();
