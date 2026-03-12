using System.Text;

var basePath = AppDomain.CurrentDomain.BaseDirectory.Split("bin")[0];
Console.WriteLine(basePath);
var inputCsvPath = Path.Combine(basePath, @"Data\all-india-pincode-directory.csv");
var outputKeralaRowsPath = Path.Combine(basePath, @"Data\kerala-pincodes-detailed.csv");
var outputUniqueKeralaRowsPath = Path.Combine(basePath, @"Data\unique-kerala-pincodes.csv");

if (!File.Exists(inputCsvPath))
{
    Console.WriteLine($"Input file not found: {inputCsvPath}");
    Console.WriteLine("Download the official CSV from data.gov.in and pass the file path as the first argument.");
    return;
}

var lines = File.ReadAllLines(inputCsvPath);
if (lines.Length < 2)
{
    Console.WriteLine("CSV looks empty.");
    return;
}

var headers = ParseCsvLine(lines[0]);
var headerMap = headers
    .Select((name, index) => new { Name = Normalize(name), Index = index })
    .GroupBy(x => x.Name)
    .ToDictionary(g => g.Key, g => g.First().Index);

int GetIndex(params string[] possibleNames)
{
    foreach (var name in possibleNames)
    {
        if (headerMap.TryGetValue(Normalize(name), out var index))
            return index;
    }

    return -1;
}

var stateIndex = GetIndex("statename", "state name", "state");
var pinIndex = GetIndex("pincode", "pin code", "pin");
var officeIndex = GetIndex("officename", "office name");
var districtIndex = GetIndex("district", "districtname", "district name");
var divisionIndex = GetIndex("divisionname", "division name");
var regionIndex = GetIndex("regionname", "region name");
var deliveryIndex = GetIndex("delivery");
var officeTypeIndex = GetIndex("officetype", "office type");

if (stateIndex < 0 || pinIndex < 0)
{
    Console.WriteLine("Could not find required columns. Check the CSV headers.");
    Console.WriteLine("Detected headers:");
    foreach (var h in headers) Console.WriteLine($"- {h}");
    return;
}

var keralaRows = new List<PincodeDetailRow>();

for (int i = 1; i < lines.Length; i++)
{
    if (string.IsNullOrWhiteSpace(lines[i]))
        continue;

    var cols = ParseCsvLine(lines[i]);

    string GetValue(int index) =>
        index >= 0 && index < cols.Count ? cols[index].Trim() : string.Empty;

    var state = GetValue(stateIndex);

    if (!state.Equals("Kerala", StringComparison.OrdinalIgnoreCase))
        continue;

    var pin = GetValue(pinIndex);

    if (string.IsNullOrWhiteSpace(pin))
        continue;

    keralaRows.Add(new PincodeDetailRow
    {
        Pincode = pin,
        OfficeName = GetValue(officeIndex),
        District = GetValue(districtIndex),
        Division = GetValue(divisionIndex),
        Region = GetValue(regionIndex),
        Delivery = GetValue(deliveryIndex),
        OfficeType = GetValue(officeTypeIndex)
    });
}

var keralaRowLines = new List<string>
{
    "Pincode,OfficeName,District,Division,Region,Delivery,OfficeType"
};

keralaRowLines.AddRange(
    keralaRows
        .OrderBy(x => x.Pincode)
        .ThenBy(x => x.District)
        .ThenBy(x => x.OfficeName)
        .Select(x => string.Join(",",
            EscapeCsv(x.Pincode),
            EscapeCsv(x.OfficeName),
            EscapeCsv(x.District),
            EscapeCsv(x.Division),
            EscapeCsv(x.Region),
            EscapeCsv(x.Delivery),
            EscapeCsv(x.OfficeType)))
);



var uniqueKeralaRows = keralaRows
    .DistinctBy(x => x.Pincode)
    .Select(x => new PincodeRow
    {
        Pincode = x.Pincode,
        District = x.District,
        Division = x.Division,
        Region = x.Region,
    }).ToList();

var uniqueKeralaRowLines = new List<string>
{
    "Pincode,District,Division,Region"
};

uniqueKeralaRowLines.AddRange(
    uniqueKeralaRows
        .OrderBy(x => x.District)
        .ThenBy(x => x.Pincode)
        .Select(x => string.Join(",",
            EscapeCsv(x.Pincode),
            EscapeCsv(x.District),
            EscapeCsv(x.Division),
            EscapeCsv(x.Region)))
);


File.WriteAllLines(outputKeralaRowsPath, keralaRowLines, Encoding.UTF8);
File.WriteAllLines(outputUniqueKeralaRowsPath, uniqueKeralaRowLines, Encoding.UTF8);

Console.WriteLine($"Kerala rows found: {keralaRows.Count}");
Console.WriteLine($"Unique Kerala rows found: {uniqueKeralaRows.Count}");
Console.WriteLine($"Detailed CSV written to: {Path.GetFullPath(outputKeralaRowsPath)}");
Console.WriteLine($"Unique Kerala CSV written to: {Path.GetFullPath(outputUniqueKeralaRowsPath)}");

static string Normalize(string value) =>
    value.Replace(" ", "", StringComparison.Ordinal)
         .Replace("_", "", StringComparison.Ordinal)
         .Trim()
         .ToLowerInvariant();

static string EscapeCsv(string value)
{
    value ??= string.Empty;

    if (value.Contains('"'))
        value = value.Replace("\"", "\"\"");

    if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        return $"\"{value}\"";

    return value;
}

static List<string> ParseCsvLine(string line)
{
    var result = new List<string>();
    var sb = new StringBuilder();
    bool inQuotes = false;

    for (int i = 0; i < line.Length; i++)
    {
        char c = line[i];

        if (c == '"')
        {
            if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
            {
                sb.Append('"');
                i++;
            }
            else
            {
                inQuotes = !inQuotes;
            }
        }
        else if (c == ',' && !inQuotes)
        {
            result.Add(sb.ToString());
            sb.Clear();
        }
        else
        {
            sb.Append(c);
        }
    }

    result.Add(sb.ToString());
    return result;
}

sealed class PincodeDetailRow
{
    public string Pincode { get; set; } = "";
    public string OfficeName { get; set; } = "";
    public string District { get; set; } = "";
    public string Division { get; set; } = "";
    public string Region { get; set; } = "";
    public string Delivery { get; set; } = "";
    public string OfficeType { get; set; } = "";
}

sealed class PincodeRow
{
    public string Pincode { get; set; } = "";
    public string District { get; set; } = "";
    public string Division { get; set; } = "";
    public string Region { get; set; } = "";
}