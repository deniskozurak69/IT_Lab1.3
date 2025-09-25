using System.Text.Json;
using System.Text.Json.Serialization;
using TableDbManagement.Models;
using Microsoft.Extensions.Logging;

namespace TableDbManagement.Services
{
    public class DatabaseService
    {
        private readonly string _dataPath;
        private readonly ILogger<DatabaseService> _logger;

        public DatabaseService(IWebHostEnvironment env, ILogger<DatabaseService> logger)
        {
            _dataPath = Path.Combine(env.ContentRootPath, "Data");
            _logger = logger;
            Directory.CreateDirectory(_dataPath);
        }

        public async Task<Database> LoadDatabaseAsync(string databaseName)
        {
            string filePath = Path.Combine(_dataPath, $"{databaseName}.json");
            _logger.LogInformation("Loading database from {FilePath}", filePath);

            if (!File.Exists(filePath))
            {
                _logger.LogWarning("Database file not found: {FilePath}", filePath);
                return new Database { Name = databaseName };
            }

            try
            {
                string jsonString = await File.ReadAllTextAsync(filePath);
                _logger.LogDebug("JSON content: {JsonString}", jsonString);

                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    Converters = { new JsonStringEnumConverter() }
                };
                var database = JsonSerializer.Deserialize<Database>(jsonString, options);

                if (database == null)
                {
                    _logger.LogError("Deserialization returned null for {FilePath}", filePath);
                    return new Database { Name = databaseName };
                }

                _logger.LogInformation("Loaded database {DatabaseName} with {TableCount} tables", databaseName, database.Tables.Count);
                return database;
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Error deserializing database from {FilePath}", filePath);
                return new Database { Name = databaseName };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error loading database {DatabaseName}", databaseName);
                return new Database { Name = databaseName };
            }
        }

        public async Task SaveDatabaseAsync(Database database)
        {
            string filePath = Path.Combine(_dataPath, $"{database.Name}.json");
            _logger.LogInformation("Saving database to {FilePath}", filePath);

            try
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    WriteIndented = true,
                    Converters = { new JsonStringEnumConverter() }
                };
                string jsonString = JsonSerializer.Serialize(database, options);
                await File.WriteAllTextAsync(filePath, jsonString);
                _logger.LogInformation("Saved database {DatabaseName}", database.Name);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving database {DatabaseName}", database.Name);
                throw;
            }
        }

        public List<string> GetDatabaseNames()
        {
            var names = Directory.GetFiles(_dataPath, "*.json")
                                .Select(Path.GetFileNameWithoutExtension)
                                .ToList();
            _logger.LogInformation("Found {Count} databases in {DataPath}", names.Count, _dataPath);
            return names;
        }

        public bool DatabaseExists(string databaseName)
        {
            string filePath = Path.Combine(_dataPath, $"{databaseName}.json");
            bool exists = File.Exists(filePath);
            _logger.LogInformation("Checking database {DatabaseName}: {Exists}", databaseName, exists);
            return exists;
        }
        public void RemoveDatabase(string databaseName)
        {
            string filePath = Path.Combine(_dataPath, $"{databaseName}.json");
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
                _logger.LogInformation("Deleted database file {FilePath}", filePath);
            }
            else
            {
                _logger.LogWarning("Database file {FilePath} not found for deletion", filePath);
            }
        }
    }
}