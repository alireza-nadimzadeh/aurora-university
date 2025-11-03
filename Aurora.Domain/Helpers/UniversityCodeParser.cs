using System.Text.RegularExpressions;

namespace Aurora.Domain.Helpers;

public static class UniversityCodeParser
{
    public class UniversityId
    {
        public string Raw { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public int Year { get; set; }
        public int Term { get; set; }
        public string Code { get; set; } = string.Empty;
        public int Serial { get; set; }
        public int Checksum { get; set; }
    }

    public static (bool IsValid, UniversityId? Parsed, string ErrorMessage)
        ParseAndValidate(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return (false, null, "Input is empty.");

        var raw = input.Trim().ToUpperInvariant();

        var parts = raw.Split('-');
        if (parts.Length != 6)
            return (false, null, "Invalid format: expected 6 parts separated by hyphens.");

        if (parts[0] != "AU")
            return (false, null, "Invalid prefix: must start with 'AU'.");

        var type = parts[1];
        var validTypes = new[] { "STU", "MOD", "STF" };
        if (!validTypes.Contains(type))
            return (false, null, $"Invalid type '{type}'. Must be one of STU, MOD, STF.");

        var yearTerm = parts[2];
        if (!Regex.IsMatch(yearTerm, @"^\d{5}$"))
            return (false, null, "Invalid year/term: must be 5 digits (YYYYT).");

        var year = int.Parse(yearTerm.Substring(0, 4));
        var term = int.Parse(yearTerm.Substring(4, 1));

        if (term < 1 || term > 3)
            return (false, null, "Invalid term: must be 1–3.");

        var code = parts[3];
        if (!Regex.IsMatch(code, @"^[A-Z]{3,6}$"))
            return (false, null, "Invalid code: must be 3–6 uppercase letters (A–Z).");

        var serialPart = parts[4];
        if (!Regex.IsMatch(serialPart, @"^\d{4}$"))
            return (false, null, "Invalid serial: must be 4 digits.");

        var serial = int.Parse(serialPart);

        var checksumPart = parts[5];
        if (!Regex.IsMatch(checksumPart, @"^\d{2}$"))
            return (false, null, "Invalid checksum: must be two digits.");

        var checksum = int.Parse(checksumPart);

        var computed = ComputeChecksum(raw);
        if (computed != checksum)
            return (false, null, $"Checksum mismatch: expected {computed:D2}.");

        var parsed = new UniversityId
        {
            Raw = raw,
            Type = type,
            Year = year,
            Term = term,
            Code = code,
            Serial = serial,
            Checksum = checksum
        };

        return (true, parsed, "Valid university ID.");
    }

    public static int ComputeChecksum(string raw)
    {
        var clean = raw.Replace("-", "").ToUpperInvariant();

        if (Regex.IsMatch(clean, @"\d{2}$"))
            clean = clean.Substring(0, clean.Length - 2);

        int sum = 0;
        foreach (var ch in clean)
        {
            if (char.IsDigit(ch))
            {
                sum += ch - '0';
            }
            else if (ch >= 'A' && ch <= 'Z')
            {
                int val = ch - 'A' + 10;
                foreach (var d in val.ToString())
                    sum += d - '0';
            }
        }

        return sum % 97;
    }
}