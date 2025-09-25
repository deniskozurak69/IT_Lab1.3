using Microsoft.AspNetCore.Mvc;
using TableDbManagement.Models;
using TableDbManagement.Services;

namespace TableDbManagement.Controllers
{
    public class TableController : Controller
    {
        private readonly DatabaseService _databaseService;

        public TableController(DatabaseService databaseService)
        {
            _databaseService = databaseService;
        }

        public async Task<IActionResult> Create(string databaseName)
        {
            ViewBag.DatabaseName = databaseName;
            ViewBag.FieldTypes = Enum.GetValues<FieldType>();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(string databaseName, string tableName,
            List<string> fieldNames, List<FieldType> fieldTypes)
        {
            if (string.IsNullOrWhiteSpace(tableName))
            {
                TempData["Error"] = "Table name cannot be empty";
                return RedirectToAction("Create", new { databaseName });
            }

            var database = await _databaseService.LoadDatabaseAsync(databaseName);

            if (database.GetTable(tableName) != null)
            {
                TempData["Error"] = "Table with that name already exists";
                return RedirectToAction("Create", new { databaseName });
            }

            if(fieldNames.Count != fieldNames.Distinct().Count())
            {
                TempData["Error"] = "All column names must be different";
                return RedirectToAction("Create", new { databaseName });
            }

            var table = new Table { Name = tableName };

            for (int i = 0; i < fieldNames.Count && i < fieldTypes.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(fieldNames[i]))
                {
                    table.Fields.Add(new Field
                    {
                        Name = fieldNames[i],
                        Type = fieldTypes[i]
                    });
                }
            }

            if (table.Fields.Count == 0)
            {
                TempData["Error"] = "At least one field is required";
                return RedirectToAction("Create", new { databaseName });
            }

            database.AddTable(table);
            await _databaseService.SaveDatabaseAsync(database);

            TempData["Success"] = $"Table '{tableName}' created successfully";
            return RedirectToAction("View", new { databaseName, tableName });
        }

        public async Task<IActionResult> View(string databaseName, string tableName)
        {
            var database = await _databaseService.LoadDatabaseAsync(databaseName);
            var table = database.GetTable(tableName);

            if (table == null)
                return NotFound();

            ViewBag.DatabaseName = databaseName;
            return View(table);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(string databaseName, string tableName)
        {
            var database = await _databaseService.LoadDatabaseAsync(databaseName);
            database.RemoveTable(tableName);
            await _databaseService.SaveDatabaseAsync(database);

            TempData["Success"] = $"Table '{tableName}' deleted successfully";
            return RedirectToAction("View", "Database", new { databaseName });
        }

        public async Task<IActionResult> AddRow(string databaseName, string tableName)
        {
            var database = await _databaseService.LoadDatabaseAsync(databaseName);
            var table = database.GetTable(tableName);

            if (table == null)
                return NotFound();

            ViewBag.DatabaseName = databaseName;
            ViewBag.TableName = tableName;
            return View(table);
        }

        [HttpPost]
        public async Task<IActionResult> AddRow(string databaseName, string tableName,
            Dictionary<string, string> values)
        {
            var database = await _databaseService.LoadDatabaseAsync(databaseName);
            var table = database.GetTable(tableName);

            if (table == null)
                return NotFound();

            if (table.ValidateRow(values, out List<string> errors))
            {
                table.AddRow(values);
                await _databaseService.SaveDatabaseAsync(database);
                TempData["Success"] = "Row added successfully";
                return RedirectToAction("View", new { databaseName, tableName });
            }
            else
            {
                TempData["Error"] = string.Join("; ", errors);
                ViewBag.DatabaseName = databaseName;
                ViewBag.TableName = tableName;
                ViewBag.Values = values;
                return View(table);
            }
        }

        public async Task<IActionResult> EditRow(string databaseName, string tableName, int rowId)
        {
            var database = await _databaseService.LoadDatabaseAsync(databaseName);
            var table = database.GetTable(tableName);

            if (table == null)
                return NotFound();

            var row = table.Rows.FirstOrDefault(r => r.Id == rowId);
            if (row == null)
                return NotFound();

            ViewBag.DatabaseName = databaseName;
            ViewBag.TableName = tableName;
            ViewBag.Row = row;
            return View(table);
        }

        [HttpPost]
        public async Task<IActionResult> EditRow(string databaseName, string tableName,
            int rowId, Dictionary<string, string> values)
        {
            var database = await _databaseService.LoadDatabaseAsync(databaseName);
            var table = database.GetTable(tableName);

            if (table == null)
                return NotFound();

            if (table.ValidateRow(values, out List<string> errors))
            {
                table.UpdateRow(rowId, values);
                await _databaseService.SaveDatabaseAsync(database);
                TempData["Success"] = "Row updated successfully";
                return RedirectToAction("View", new { databaseName, tableName });
            }
            else
            {
                TempData["Error"] = string.Join("; ", errors);
                return RedirectToAction("EditRow", new { databaseName, tableName, rowId });
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteRow(string databaseName, string tableName, int rowId)
        {
            var database = await _databaseService.LoadDatabaseAsync(databaseName);
            var table = database.GetTable(tableName);

            if (table != null)
            {
                table.Rows.RemoveAll(r => r.Id == rowId);
                await _databaseService.SaveDatabaseAsync(database);
                TempData["Success"] = "Row deleted successfully";
            }

            return RedirectToAction("View", new { databaseName, tableName });
        }

        public async Task<IActionResult> ManageColumns(string databaseName, string tableName)
        {
            var database = await _databaseService.LoadDatabaseAsync(databaseName);
            var table = database.GetTable(tableName);

            if (table == null)
                return NotFound();

            ViewBag.DatabaseName = databaseName;
            ViewBag.TableName = tableName;
            return View(table);
        }

        [HttpPost]
        public async Task<IActionResult> RenameColumn(string databaseName, string tableName,
            string oldName, string newName)
        {
            if (string.IsNullOrWhiteSpace(newName))
            {
                TempData["Error"] = "New column name cannot be empty";
                return RedirectToAction("ManageColumns", new { databaseName, tableName });
            }

            var database = await _databaseService.LoadDatabaseAsync(databaseName);
            var table = database.GetTable(tableName);

            if (table != null)
            {
                if (table.Fields.Any(f => f.Name == newName && f.Name != oldName))
                {
                    TempData["Error"] = "Column with this name already exists";
                }
                else
                {
                    table.RenameColumn(oldName, newName);
                    await _databaseService.SaveDatabaseAsync(database);
                    TempData["Success"] = $"Column renamed from '{oldName}' to '{newName}'";
                }
            }

            return RedirectToAction("ManageColumns", new { databaseName, tableName });
        }

        [HttpPost]
        public async Task<IActionResult> ReorderColumns(string databaseName, string tableName,
            List<string> columnOrder)
        {
            var database = await _databaseService.LoadDatabaseAsync(databaseName);
            var table = database.GetTable(tableName);

            if (table != null)
            {
                table.ReorderColumns(columnOrder);
                await _databaseService.SaveDatabaseAsync(database);
                TempData["Success"] = "Columns reordered successfully";
            }

            return RedirectToAction("ManageColumns", new { databaseName, tableName });
        }
    }
}
