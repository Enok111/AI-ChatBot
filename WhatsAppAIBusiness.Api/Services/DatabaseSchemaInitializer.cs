using System.Text;
using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Services;

public class DatabaseSchemaInitializer : IDatabaseSchemaInitializer
{
    private const string GenericPlatformScript = "12_GenericMultiBusinessPlatform.sql";
    private readonly AppDbContext _dbContext;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<DatabaseSchemaInitializer> _logger;

    public DatabaseSchemaInitializer(
        AppDbContext dbContext,
        IWebHostEnvironment environment,
        ILogger<DatabaseSchemaInitializer> logger)
    {
        _dbContext = dbContext;
        _environment = environment;
        _logger = logger;
    }

    public async Task InitializeAsync()
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "SQL", GenericPlatformScript);
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("Database schema initializer skipped. SQL script not found at {ScriptPath}", scriptPath);
            return;
        }

        var script = await File.ReadAllTextAsync(scriptPath);
        var batches = SplitSqlBatches(script).ToList();
        if (batches.Count == 0)
        {
            _logger.LogWarning("Database schema initializer skipped. SQL script {ScriptName} is empty.", GenericPlatformScript);
            return;
        }

        try
        {
            _logger.LogInformation("Database schema initializer started. script={ScriptName} batchCount={BatchCount}", GenericPlatformScript, batches.Count);
            foreach (var batch in batches)
            {
                await _dbContext.Database.ExecuteSqlRawAsync(batch);
            }
            _logger.LogInformation("Database schema initializer completed. script={ScriptName}", GenericPlatformScript);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database schema initializer failed. script={ScriptName}", GenericPlatformScript);
            throw;
        }
    }

    private static IEnumerable<string> SplitSqlBatches(string script)
    {
        if (string.IsNullOrWhiteSpace(script))
        {
            yield break;
        }

        var batch = new StringBuilder();
        using var reader = new StringReader(script);
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (string.Equals(line.Trim(), "GO", StringComparison.OrdinalIgnoreCase))
            {
                var batchText = batch.ToString().Trim();
                if (!string.IsNullOrWhiteSpace(batchText))
                {
                    yield return batchText;
                }

                batch.Clear();
                continue;
            }

            batch.AppendLine(line);
        }

        var finalBatch = batch.ToString().Trim();
        if (!string.IsNullOrWhiteSpace(finalBatch))
        {
            yield return finalBatch;
        }
    }
}
