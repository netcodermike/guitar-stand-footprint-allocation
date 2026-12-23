using System.Text.Json;

try
{
    if (args.Length != 1)
        throw new ArgumentException("Pass one path to a JSON input file, such as sample.json.");
    string path = Path.GetFullPath(args[0]);
    using var data = JsonDocument.Parse(File.ReadAllText(path));
    CheckFields(data.RootElement);
    Console.WriteLine(JsonSerializer.Serialize(
        Analyze(data.RootElement),
        new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    return 0;
}
catch (Exception error) when (error is IOException or JsonException or FormatException
                               or ArgumentException or InvalidOperationException
                               or KeyNotFoundException or ArithmeticException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}

static string RequiredText(JsonElement item, string property)
{
    string? value = item.GetProperty(property).GetString();
    if (string.IsNullOrWhiteSpace(value))
        throw new ArgumentException($"{property} needs a value.");
    return value;
}

static void CheckFields(JsonElement node)
{
    if (node.ValueKind == JsonValueKind.Array)
    {
        foreach (var item in node.EnumerateArray()) CheckFields(item);
    }
    else if (node.ValueKind == JsonValueKind.Object)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in node.EnumerateObject())
        {
            if (!keys.Add(field.Name)) throw new ArgumentException($"Duplicate field: {field.Name}");
            CheckFields(field.Value);
        }
    }
}

static object Analyze(JsonElement input)
{
    var guitars = ReadItems(input, "guitars", "widthMm");
    var stands = ReadItems(input, "stands", "maxWidthMm");
    int[][] compatible = guitars.Select(g => Enumerable.Range(0, stands.Length)
        .Where(s => g.Profile == stands[s].Profile && g.Width <= stands[s].Width)
        .OrderBy(s => stands[s].Width - g.Width).ThenBy(s => stands[s].Id, StringComparer.Ordinal)
        .ToArray()).ToArray();
    int[] forStand = Enumerable.Repeat(-1, stands.Length).ToArray();
    int[] priority = Enumerable.Range(0, guitars.Length).OrderBy(g => compatible[g].Length)
        .ThenBy(g => guitars[g].Id, StringComparer.Ordinal).ToArray();
    foreach (int guitar in priority)
        Assign(guitar, new bool[stands.Length]);
    int[] forGuitar = Enumerable.Repeat(-1, guitars.Length).ToArray();
    for (int stand = 0; stand < stands.Length; stand++)
        if (forStand[stand] >= 0)
            forGuitar[forStand[stand]] = stand;

    return new
    {
        SingleOptionGuitars = guitars.Where((g, i) => compatible[i].Length == 1).Select(g => g.Id),
        Matched = forGuitar.Count(s => s >= 0), GuitarCount = guitars.Length,
        Assignments = priority.Select(g =>
        {
            int s = forGuitar[g];
            return new
            {
                Guitar = guitars[g].Id, Stand = s < 0 ? null : stands[s].Id,
                ClearanceMm = s < 0 ? (decimal?)null : stands[s].Width - guitars[g].Width,
                Status = s >= 0 ? "matched" : compatible[g].Length == 0 ? "no-fit" : "contended",
                Compatible = compatible[g].Select(candidate => stands[candidate].Id).ToArray()
            };
        }),
        UnusedStands = Enumerable.Range(0, stands.Length).Where(s => forStand[s] < 0).Select(s => stands[s].Id)
    };

    bool Assign(int guitar, bool[] visited)
    {
        foreach (int stand in compatible[guitar])
        {
            if (visited[stand])
                continue;
            visited[stand] = true;
            if (forStand[stand] < 0 || Assign(forStand[stand], visited))
            {
                forStand[stand] = guitar;
                return true;
            }
        }
        return false;
    }
}

static Item[] ReadItems(JsonElement input, string property, string widthName)
{
    var names = new HashSet<string>(StringComparer.Ordinal);
    var values = input.GetProperty(property).EnumerateArray().Select(item =>
    {
        string id = RequiredText(item, "id"), profile = RequiredText(item, "profile");
        decimal width = item.GetProperty(widthName).GetDecimal();
        if (!names.Add(id) || width is <= 0 or > 2000)
            throw new ArgumentException($"Use unique IDs and positive widths up to 2000 mm for {property}.");
        return new Item(id, profile, width);
    }).ToArray();
    if (values.Length > 200)
        throw new ArgumentException($"Use up to 200 records for {property}.");
    return values;
}

sealed record Item(string Id, string Profile, decimal Width);
