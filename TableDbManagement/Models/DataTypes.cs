using System.Text.Json.Serialization;

namespace TableDbManagement.Models
{
    public enum FieldType
    {
        Integer,
        Real,
        Char,
        String,
        Time,
        TimeInvl
    }

    [JsonDerivedType(typeof(IntegerValue), nameof(IntegerValue))]
    [JsonDerivedType(typeof(RealValue), nameof(RealValue))]
    [JsonDerivedType(typeof(CharValue), nameof(CharValue))]
    [JsonDerivedType(typeof(StringValue), nameof(StringValue))]
    [JsonDerivedType(typeof(TimeValue), nameof(TimeValue))]
    [JsonDerivedType(typeof(TimeInvlValue), nameof(TimeInvlValue))]
    public abstract class FieldValue
    {
        public abstract object Value { get; set; }
        public abstract string ToString();
        public abstract bool IsValid(string input);
        public abstract void SetFromString(string input);
    }

    public class IntegerValue : FieldValue
    {
        [JsonPropertyName("value")]
        public override object Value { get; set; } = 0;

        public override string ToString() => Value.ToString();

        public override bool IsValid(string input) => int.TryParse(input, out _);

        public override void SetFromString(string input)
        {
            if (int.TryParse(input, out int result))
                Value = result;
        }
    }

    public class RealValue : FieldValue
    {
        [JsonPropertyName("value")]
        public override object Value { get; set; } = 0.0;

        public override string ToString() => Value.ToString();

        public override bool IsValid(string input) => double.TryParse(input, out _);

        public override void SetFromString(string input)
        {
            if (double.TryParse(input, out double result))
                Value = result;
        }
    }

    public class CharValue : FieldValue
    {
        [JsonPropertyName("value")]
        public override object Value { get; set; } = '\0';

        public override string ToString() => Value.ToString();

        public override bool IsValid(string input) => !string.IsNullOrEmpty(input) && input.Length == 1;

        public override void SetFromString(string input)
        {
            if (!string.IsNullOrEmpty(input))
                Value = input[0];
        }
    }

    public class StringValue : FieldValue
    {
        [JsonPropertyName("value")]
        public override object Value { get; set; } = "";

        public override string ToString() => Value?.ToString() ?? "";

        public override bool IsValid(string input) => true;

        public override void SetFromString(string input)
        {
            Value = input ?? "";
        }
    }

    public class TimeValue : FieldValue
    {
        [JsonPropertyName("time")]
        public TimeSpan Time { get; set; }

        [JsonIgnore]
        public override object Value
        {
            get => this;
            set
            {
                if (value is TimeValue other)
                {
                    Time = other.Time;
                }
            }
        }

        public override string ToString() => $"{Time:hh\\:mm\\:ss}";

        public override bool IsValid(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return false;
            return TimeSpan.TryParse(input.Trim(), out _);
        }

        public override void SetFromString(string input)
        {
            if (!IsValid(input))
                throw new FormatException($"Invalid time format: '{input}'");

            Time = TimeSpan.Parse(input.Trim());
        }
    }

    public class TimeInvlValue : FieldValue
    {
        [JsonPropertyName("start")]
        public TimeSpan Start { get; set; }
        [JsonPropertyName("end")]
        public TimeSpan End { get; set; }

        [JsonIgnore]
        public override object Value
        {
            get => new { Start, End };
            set
            {
                if (value is TimeInvlValue other)
                {
                    Start = other.Start;
                    End = other.End;
                }
            }
        }

        public override string ToString() => $"{Start:hh\\:mm\\:ss} - {End:hh\\:mm\\:ss}";

        public override bool IsValid(string input)
        {
            if (string.IsNullOrEmpty(input)) return false;
            var parts = input.Split('-');
            if (parts.Length != 2) return false;

            return TimeSpan.TryParse(parts[0].Trim(), out var start) &&
                   TimeSpan.TryParse(parts[1].Trim(), out var end) &&
                    start < end;
        }

        public override void SetFromString(string input)
        {
            if (string.IsNullOrEmpty(input)) return;
            var parts = input.Split('-');
            if (parts.Length == 2)
            {
                if (TimeSpan.TryParse(parts[0].Trim(), out TimeSpan start) &&
                    TimeSpan.TryParse(parts[1].Trim(), out TimeSpan end) && start < end) 
                {
                    Start = start;
                    End = end;
                }
            }
        }
    }
}