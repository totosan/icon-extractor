using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Web;

// Parse arguments
var arguments = args;
var verbose = false;
var outputDir = Directory.GetCurrentDirectory();
var inputPatterns = new List<string>();

for (int i = 0; i < arguments.Length; i++)
{
    switch (arguments[i])
    {
        case "-v":
        case "--verbose":
            verbose = true;
            break;
        case "-o":
        case "--output":
            if (i + 1 < arguments.Length)
            {
                outputDir = arguments[++i];
            }
            break;
        case "-h":
        case "--help":
            PrintHelp();
            return 0;
        default:
            if (!arguments[i].StartsWith("-"))
            {
                inputPatterns.Add(arguments[i]);
            }
            break;
    }
}

if (inputPatterns.Count == 0)
{
    PrintHelp();
    return 1;
}

ProcessFiles(inputPatterns, outputDir, verbose);
return 0;

static void PrintHelp()
{
    Console.WriteLine("icon-extractor - Extract SVG images from draw.io mxlibrary XML files");
    Console.WriteLine();
    Console.WriteLine("Usage: icon-extractor [OPTIONS] INPUT...");
    Console.WriteLine();
    Console.WriteLine("Arguments:");
    Console.WriteLine("  INPUT...              Input XML file(s) or glob pattern(s)");
    Console.WriteLine();
    Console.WriteLine("Options:");
    Console.WriteLine("  -o, --output DIR      Output directory (default: current directory)");
    Console.WriteLine("  -v, --verbose         Enable verbose output");
    Console.WriteLine("  -h, --help            Show this help message");
}

static void ProcessFiles(List<string> inputPatterns, string outputDir, bool verbose)
{
    var files = new List<string>();

    foreach (var pattern in inputPatterns)
    {
        var directory = Path.GetDirectoryName(pattern);
        var filePattern = Path.GetFileName(pattern);

        if (string.IsNullOrEmpty(directory))
        {
            directory = ".";
        }

        if (filePattern.Contains('*') || filePattern.Contains('?'))
        {
            if (Directory.Exists(directory))
            {
                files.AddRange(Directory.GetFiles(directory, filePattern));
            }
        }
        else if (File.Exists(pattern))
        {
            files.Add(pattern);
        }
        else
        {
            Console.WriteLine($"Warning: No files matched '{pattern}'");
        }
    }

    if (files.Count == 0)
    {
        Console.WriteLine("No input files found.");
        return;
    }

    foreach (var filePath in files)
    {
        ProcessFile(filePath, outputDir, verbose);
    }
}

static void ProcessFile(string filePath, string outputDir, bool verbose)
{
    var fileName = Path.GetFileName(filePath);
    if (verbose)
    {
        Console.WriteLine($"Processing: {fileName}");
    }

    try
    {
        var content = File.ReadAllText(filePath, Encoding.UTF8);

        var match = Regex.Match(content, @"<mxlibrary>\s*(\[.*?\])\s*</mxlibrary>", RegexOptions.Singleline);
        if (!match.Success)
        {
            Console.WriteLine($"✗ {fileName}: No valid mxlibrary content found");
            return;
        }

        var jsonContent = match.Groups[1].Value;
        var icons = JsonSerializer.Deserialize<JsonElement[]>(jsonContent);

        if (icons == null)
        {
            Console.WriteLine($"✗ {fileName}: Failed to parse JSON");
            return;
        }

        var fileOutputDir = Path.Combine(outputDir, SanitizeFilename(Path.GetFileNameWithoutExtension(filePath)));
        Directory.CreateDirectory(fileOutputDir);

        var extractedCount = 0;
        var skippedCount = 0;

        foreach (var icon in icons)
        {
            var title = icon.TryGetProperty("title", out var titleProp) ? titleProp.GetString() ?? "untitled" : "untitled";
            var xml = icon.TryGetProperty("xml", out var xmlProp) ? xmlProp.GetString() ?? "" : "";

            var svg = ExtractSvg(xml);
            if (svg == null) continue;

            var safeTitle = SanitizeFilename(title);
            var outputPath = Path.Combine(fileOutputDir, $"{safeTitle}.svg");

            if (File.Exists(outputPath))
            {
                skippedCount++;
                if (verbose)
                {
                    Console.WriteLine($"  Skipped (exists): {safeTitle}.svg");
                }
                continue;
            }

            File.WriteAllText(outputPath, svg, Encoding.UTF8);
            extractedCount++;

            if (verbose)
            {
                Console.WriteLine($"  Extracted: {safeTitle}.svg");
            }
        }

        var status = $"✓ {fileName}: {extractedCount} icons → {fileOutputDir}";
        if (skippedCount > 0)
        {
            status += $" ({skippedCount} skipped)";
        }
        Console.WriteLine(status);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"✗ {fileName}: {ex.Message}");
    }
}

static string? ExtractSvg(string xmlContent)
{
    var decodedXml = HttpUtility.HtmlDecode(xmlContent);

    var match = Regex.Match(decodedXml, @"image=data:image/svg\+xml,([A-Za-z0-9+/=%]+)");
    if (!match.Success) return null;

    var base64Data = match.Groups[1].Value;
    base64Data = Uri.UnescapeDataString(base64Data);

    var paddingNeeded = base64Data.Length % 4;
    if (paddingNeeded > 0)
    {
        base64Data += new string('=', 4 - paddingNeeded);
    }

    try
    {
        var svgBytes = Convert.FromBase64String(base64Data);
        return Encoding.UTF8.GetString(svgBytes);
    }
    catch
    {
        return null;
    }
}

static string SanitizeFilename(string name)
{
    var invalidChars = new[] { '/', '\\', ':', '*', '?', '"', '<', '>', '|' };
    foreach (var c in invalidChars)
    {
        name = name.Replace(c, c == '/' || c == '\\' || c == ':' ? '-' : ' ');
    }

    name = name.Trim().Trim('.');

    if (name.Length > 200)
    {
        name = name[..200];
    }

    return name;
}
