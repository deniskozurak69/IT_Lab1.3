using System.Text.Json;
using System.Text.Json.Serialization;

namespace TableDbManagement.Models
{
    public class Field
    {
        public string Name { get; set; }
        public FieldType Type { get; set; }

        public FieldValue CreateValue()
        {
            return Type switch
            {
                FieldType.Integer => new IntegerValue(),
                FieldType.Real => new RealValue(),
                FieldType.Char => new CharValue(),
                FieldType.String => new StringValue(),
                FieldType.Time => new TimeValue(),
                FieldType.TimeInvl => new TimeInvlValue(),
                _ => throw new ArgumentException($"Unsupported field type: {Type}")
            };
        }
    }

    public class TableRow
    {
        public int Id { get; set; }
        public Dictionary<string, FieldValue> Values { get; set; } = new();
    }

    public class Table
    {
        public string Name { get; set; }
        public List<Field> Fields { get; set; } = new();
        public List<TableRow> Rows { get; set; } = new();
        [JsonPropertyName("nextId")]
        private int _nextId = 1;

        public int GetNextId() => _nextId++;

        public bool ValidateRow(Dictionary<string, string> values, out List<string> errors)
        {
            errors = new List<string>();

            foreach (var field in Fields)
            {
                if (values.TryGetValue(field.Name, out string value))
                {
                    var fieldValue = field.CreateValue();
                    if (!fieldValue.IsValid(value))
                    {
                        errors.Add($"Invalid value for field '{field.Name}' of type {field.Type}");
                    }
                }
                else
                {
                    errors.Add($"Missing value for field '{field.Name}'");
                }
            }

            return errors.Count == 0;
        }

        public void AddRow(Dictionary<string, string> values)
        {
            var row = new TableRow { Id = GetNextId() };

            foreach (var field in Fields)
            {
                var fieldValue = field.CreateValue();
                if (values.TryGetValue(field.Name, out string value))
                {
                    fieldValue.SetFromString(value);
                }
                row.Values[field.Name] = fieldValue;
            }
            int maxRowId = Rows.Max(c => (int?)c.Id) ?? 0;
            row.Id = maxRowId + 1;
            Rows.Add(row);
        }

        public void UpdateRow(int rowId, Dictionary<string, string> values)
        {
            var row = Rows.FirstOrDefault(r => r.Id == rowId);
            if (row != null)
            {
                foreach (var field in Fields)
                {
                    if (values.TryGetValue(field.Name, out string value) &&
                        row.Values.TryGetValue(field.Name, out FieldValue fieldValue))
                    {
                        fieldValue.SetFromString(value);
                    }
                }
            }
        }

        public void RenameColumn(string oldName, string newName)
        {
            var field = Fields.FirstOrDefault(f => f.Name == oldName);
            if (field != null)
            {
                field.Name = newName;

                foreach (var row in Rows)
                {
                    if (row.Values.TryGetValue(oldName, out FieldValue value))
                    {
                        row.Values.Remove(oldName);
                        row.Values[newName] = value;
                    }
                }
            }
        }

        public void ReorderColumns(List<string> newOrder)
        {
            var reorderedFields = new List<Field>();
            foreach (string fieldName in newOrder)
            {
                var field = Fields.FirstOrDefault(f => f.Name == fieldName);
                if (field != null)
                {
                    reorderedFields.Add(field);
                }
            }
            Fields = reorderedFields;
        }
    }

    public class Database
    {
        public string Name { get; set; }
        public List<Table> Tables { get; set; } = new();

        public void AddTable(Table table)
        {
            Tables.Add(table);
        }

        public void RemoveTable(string tableName)
        {
            Tables.RemoveAll(t => t.Name == tableName);
        }

        public Table GetTable(string tableName)
        {
            return Tables.FirstOrDefault(t => t.Name == tableName);
        }
    }
}