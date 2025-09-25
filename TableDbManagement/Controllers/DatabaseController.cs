using Microsoft.AspNetCore.Mvc;
using System.Text.Json.Serialization;
using System.Text.Json;
using TableDbManagement.Models;
using TableDbManagement.Services;

namespace TableDbManagement.Controllers
{
    public class DatabaseController : Controller
    {
        private readonly DatabaseService _databaseService;
        private readonly ILogger<DatabaseController> _logger;

        public DatabaseController(DatabaseService databaseService, ILogger<DatabaseController> logger)
        {
            _databaseService = databaseService;
            _logger = logger;
        }

        public IActionResult Index()
        {
            var databases = _databaseService.GetDatabaseNames();
            return View(databases);
        }

        [HttpPost]
        public async Task<IActionResult> CreateDatabase(string databaseName)
        {
            if (string.IsNullOrWhiteSpace(databaseName))
            {
                TempData["Error"] = "Database name cannot be empty";
                return RedirectToAction("Index");
            }

            if (_databaseService.DatabaseExists(databaseName))
            {
                TempData["Error"] = "Database with that name already exists";
                return RedirectToAction("Index");
            }

            var database = new Database { Name = databaseName };
            await _databaseService.SaveDatabaseAsync(database);

            TempData["Success"] = $"Database '{databaseName}' created successfully";
            return RedirectToAction("View", new { databaseName });
        }

        [HttpGet]
        public async Task<IActionResult> Download(string databaseName)
        {
            if (string.IsNullOrWhiteSpace(databaseName))
            {
                _logger.LogWarning("Download requested with empty databaseName");
                TempData["Error"] = "Database name cannot be empty";
                return RedirectToAction("Index");
            }

            var database = await _databaseService.LoadDatabaseAsync(databaseName);
            if (database == null || string.IsNullOrEmpty(database.Name))
            {
                _logger.LogWarning("Database {DatabaseName} not found for download", databaseName);
                TempData["Error"] = $"Database '{databaseName}' not found";
                return RedirectToAction("Index");
            }

            try
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    WriteIndented = true,
                    Converters = { new JsonStringEnumConverter() }
                };
                var jsonString = JsonSerializer.Serialize(database, options);
                var bytes = System.Text.Encoding.UTF8.GetBytes(jsonString);

                var contentType = "application/json";
                var fileName = $"{databaseName}.json";
                _logger.LogInformation("Downloading database {DatabaseName} as {FileName}", databaseName, fileName);
                return File(bytes, contentType, fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating download for database {DatabaseName}", databaseName);
                TempData["Error"] = "An error occurred while generating the download file";
                return RedirectToAction("View", new { databaseName });
            }
        }

        public async Task<IActionResult> View(string databaseName)
        {
            var database = await _databaseService.LoadDatabaseAsync(databaseName);
            if (database == null || string.IsNullOrEmpty(database.Name))
            {
                _logger.LogWarning("Database {DatabaseName} not found", databaseName);
                return NotFound();
            }

            ViewBag.DatabaseName = databaseName;
            return View(database);
        }

        [HttpPost]
        public async Task<IActionResult> Upload(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                _logger.LogWarning("No file uploaded or file is empty");
                TempData["Error"] = "Please select a valid JSON file to upload.";
                return RedirectToAction("Index");
            }

            if (!file.FileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Uploaded file {FileName} is not a JSON file", file.FileName);
                TempData["Error"] = "Only JSON files are allowed.";
                return RedirectToAction("Index");
            }

            try
            {
                using var stream = new MemoryStream();
                await file.CopyToAsync(stream);
                var jsonString = System.Text.Encoding.UTF8.GetString(stream.ToArray());

                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    Converters = { new JsonStringEnumConverter() }
                };
                var database = JsonSerializer.Deserialize<Database>(jsonString, options);

                if (database == null || string.IsNullOrEmpty(database.Name))
                {
                    _logger.LogWarning("Uploaded file {FileName} contains invalid or empty database name", file.FileName);
                    TempData["Error"] = "The uploaded JSON file does not contain a valid database.";
                    return RedirectToAction("Index");
                }

                string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(file.FileName);
                database.Name = fileNameWithoutExtension;
                if (_databaseService.DatabaseExists(fileNameWithoutExtension))
                {
                    TempData["Error"] = "Database with that name already exists";
                    return RedirectToAction("Index");
                }
                await _databaseService.SaveDatabaseAsync(database);
                _logger.LogInformation("Successfully uploaded and saved database {DatabaseName}", database.Name);
                TempData["Success"] = $"Database '{database.Name}' uploaded successfully.";
                return RedirectToAction("View", new { databaseName = database.Name });
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Error deserializing uploaded JSON file {FileName}", file.FileName);
                TempData["Error"] = "The uploaded file is not a valid JSON database file.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error processing uploaded file {FileName}", file.FileName);
                TempData["Error"] = "An error occurred while processing the uploaded file.";
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        public IActionResult Delete(string databaseName)
        {
            if (string.IsNullOrWhiteSpace(databaseName))
            {
                _logger.LogWarning("Delete requested with empty or null databaseName");
                TempData["Error"] = "Database name cannot be empty";
                return RedirectToAction("Index");
            }

            try
            {
                if (_databaseService.DatabaseExists(databaseName))
                {
                    _databaseService.RemoveDatabase(databaseName);
                    _logger.LogInformation("Database {DatabaseName} deleted successfully", databaseName);
                    TempData["Success"] = $"Database '{databaseName}' deleted successfully.";
                }
                else
                {
                    _logger.LogWarning("Database {DatabaseName} not found for deletion", databaseName);
                    TempData["Error"] = $"Database '{databaseName}' not found.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting database {DatabaseName}", databaseName);
                TempData["Error"] = $"An error occurred while deleting database '{databaseName}'.";
            }

            return RedirectToAction("Index");
        }
    }
}