using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Servers.Http;

namespace Dizzlow.ImpactCue.WebConfig;

[Injectable(TypePriority = -100)]
public sealed class ImpactCueWebConfigListener : IHttpListener
{
    private const string RootPath = "/impactcue";
    private const string ConfigFileName = "com.dizzlow.impactcue.cfg";
    private const int MaxUpdateCount = 1024;
    private const int MaxValueLength = 4096;
    private static readonly SemaphoreSlim ConfigSaveGate = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    private readonly ISptLogger<ImpactCueWebConfigListener> _logger;
    private readonly string _indexHtml;

    public ImpactCueWebConfigListener(ISptLogger<ImpactCueWebConfigListener> logger)
    {
        _logger = logger;
        _indexHtml = LoadEmbeddedIndex();
    }

    public bool CanHandle(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;
        if (!path.StartsWith(RootPath, StringComparison.OrdinalIgnoreCase))
            return false;

        return HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsPost(context.Request.Method);
    }

    public async Task HandleAsync(MongoId sessionId, HttpContext context, CancellationToken cancellationToken = default)
    {
        var path = NormalizePath(context.Request.Path.Value);

        try
        {
            if (HttpMethods.IsGet(context.Request.Method))
            {
                if (path is "/impactcue" or "/impactcue/" or "/impactcue/settings" or "/impactcue/settings/")
                {
                    await WriteTextAsync(context, 200, "text/html; charset=utf-8", _indexHtml, cancellationToken);
                    return;
                }

                if (path == "/impactcue/api/config")
                {
                    await HandleGetConfigAsync(context, cancellationToken);
                    return;
                }

                if (path == "/impactcue/api/status")
                {
                    var configPath = ResolveConfigPath();
                    await WriteJsonAsync(context, 200, new
                    {
                        ok = true,
                        configExists = File.Exists(configPath),
                        configPath,
                        route = RootPath,
                        liveReload = true
                    }, cancellationToken);
                    return;
                }
            }
            else if (HttpMethods.IsPost(context.Request.Method) && path == "/impactcue/api/config")
            {
                if (!IsSameOriginRequest(context))
                {
                    await WriteJsonAsync(context, 403, new { ok = false, error = "Cross-origin Web Config writes are not allowed." }, cancellationToken);
                    return;
                }

                await HandleSaveConfigAsync(context, cancellationToken);
                return;
            }

            await WriteJsonAsync(context, 404, new { ok = false, error = "ImpactCue Web Config route not found." }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.Error($"ImpactCue Web Config request failed: {ex.GetType().Name}: {ex.Message}");
            if (!context.Response.HasStarted)
            {
                await WriteJsonAsync(context, 500, new { ok = false, error = "ImpactCue Web Config internal error." }, cancellationToken);
            }
        }
    }

    private async Task HandleGetConfigAsync(HttpContext context, CancellationToken cancellationToken)
    {
        var configPath = ResolveConfigPath();
        if (!File.Exists(configPath))
        {
            await WriteJsonAsync(context, 404, new
            {
                ok = false,
                error = "ImpactCue config was not found. Launch EFT with ImpactCue once so BepInEx can create the config file.",
                configPath
            }, cancellationToken);
            return;
        }

        var document = ImpactCueConfigParser.Read(configPath);
        await WriteJsonAsync(context, 200, new
        {
            ok = true,
            configPath,
            lastWriteUtc = File.GetLastWriteTimeUtc(configPath),
            sections = document.Sections
        }, cancellationToken);
    }

    private async Task HandleSaveConfigAsync(HttpContext context, CancellationToken cancellationToken)
    {
        var configPath = ResolveConfigPath();
        if (!File.Exists(configPath))
        {
            await WriteJsonAsync(context, 404, new { ok = false, error = "ImpactCue config file does not exist yet." }, cancellationToken);
            return;
        }

        if (context.Request.ContentLength is > 262144)
        {
            await WriteJsonAsync(context, 413, new { ok = false, error = "Request is too large." }, cancellationToken);
            return;
        }

        using var reader = new StreamReader(context.Request.Body, Encoding.UTF8, false, 4096, leaveOpen: true);
        var body = await reader.ReadToEndAsync(cancellationToken);
        if (body.Length > 262144)
        {
            await WriteJsonAsync(context, 413, new { ok = false, error = "Request is too large." }, cancellationToken);
            return;
        }

        SaveRequest? request;
        try
        {
            request = JsonSerializer.Deserialize<SaveRequest>(body, JsonOptions);
        }
        catch (JsonException)
        {
            await WriteJsonAsync(context, 400, new { ok = false, error = "The setting update request contains invalid JSON." }, cancellationToken);
            return;
        }
        if (request?.Updates is null || request.Updates.Count == 0)
        {
            await WriteJsonAsync(context, 400, new { ok = false, error = "No setting updates were provided." }, cancellationToken);
            return;
        }

        if (request.Updates.Count > MaxUpdateCount)
        {
            await WriteJsonAsync(context, 400, new { ok = false, error = "Too many settings in one request." }, cancellationToken);
            return;
        }

        await ConfigSaveGate.WaitAsync(cancellationToken);
        try
        {
            await SaveConfigUpdatesAsync(context, configPath, request.Updates, cancellationToken);
        }
        finally
        {
            ConfigSaveGate.Release();
        }
    }

    private async Task SaveConfigUpdatesAsync(HttpContext context, string configPath,
        IReadOnlyList<SettingUpdate> updates, CancellationToken cancellationToken)
    {
        var snapshot = ImpactCueConfigParser.Read(configPath);
        var entries = snapshot.Sections
            .SelectMany(section => section.Entries)
            .ToDictionary(entry => EntryKey(entry.Section, entry.Key), StringComparer.Ordinal);
        var seenUpdates = new HashSet<string>(StringComparer.Ordinal);

        foreach (var update in updates)
        {
            if (update is null || string.IsNullOrWhiteSpace(update.Section) ||
                string.IsNullOrWhiteSpace(update.Key) || update.Value is null)
            {
                await WriteJsonAsync(context, 400, new { ok = false, error = "Every update requires section, key, and value." }, cancellationToken);
                return;
            }

            if (update.Value.Length > MaxValueLength || update.Value.IndexOfAny(['\r', '\n']) >= 0)
            {
                await WriteJsonAsync(context, 400, new { ok = false, error = $"Invalid value for {update.Section} / {update.Key}." }, cancellationToken);
                return;
            }

            var updateKey = EntryKey(update.Section, update.Key);
            if (!seenUpdates.Add(updateKey))
            {
                await WriteJsonAsync(context, 400, new { ok = false, error = $"Duplicate ImpactCue setting: {update.Section} / {update.Key}." }, cancellationToken);
                return;
            }

            if (!entries.TryGetValue(updateKey, out var existing))
            {
                await WriteJsonAsync(context, 400, new { ok = false, error = $"Unknown ImpactCue setting: {update.Section} / {update.Key}." }, cancellationToken);
                return;
            }

            if (!ValidateValue(existing, update.Value, out var validationError))
            {
                await WriteJsonAsync(context, 400, new { ok = false, error = validationError }, cancellationToken);
                return;
            }
        }

        var backupPath = configPath + ".impactcue-web.bak";
        File.Copy(configPath, backupPath, true);
        ImpactCueConfigParser.ApplyUpdates(configPath, updates);

        _logger.Info($"ImpactCue Web Config: saved {updates.Count} setting(s).");
        await HandleGetConfigAsync(context, cancellationToken);
    }

    private static bool ValidateValue(WebConfigEntry entry, string value, out string error)
    {
        error = string.Empty;
        var type = entry.Type ?? string.Empty;

        if (type.Equals("Boolean", StringComparison.OrdinalIgnoreCase))
        {
            if (!bool.TryParse(value, out _))
            {
                error = $"{entry.Key} expects true or false.";
                return false;
            }
        }
        else if (IsIntegerType(type))
        {
            if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            {
                error = $"{entry.Key} expects an integer.";
                return false;
            }

            if ((entry.Min.HasValue && parsed < entry.Min.Value) || (entry.Max.HasValue && parsed > entry.Max.Value))
            {
                error = $"{entry.Key} must be between {entry.Min} and {entry.Max}.";
                return false;
            }
        }
        else if (IsFloatingType(type))
        {
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) || double.IsNaN(parsed) || double.IsInfinity(parsed))
            {
                error = $"{entry.Key} expects a number.";
                return false;
            }

            if ((entry.Min.HasValue && parsed < entry.Min.Value) || (entry.Max.HasValue && parsed > entry.Max.Value))
            {
                error = $"{entry.Key} must be between {entry.Min} and {entry.Max}.";
                return false;
            }
        }
        else if (type.Equals("Color", StringComparison.OrdinalIgnoreCase) && !Regex.IsMatch(value, "^[0-9A-Fa-f]{8}$", RegexOptions.CultureInvariant))
        {
            error = $"{entry.Key} expects an RRGGBBAA color value.";
            return false;
        }

        if (entry.AcceptableValues.Count > 0 &&
            !entry.AcceptableValues.Any(x => string.Equals(x, value, StringComparison.OrdinalIgnoreCase)))
        {
            error = $"{entry.Key} has an unsupported value.";
            return false;
        }

        return true;
    }

    private static bool IsIntegerType(string type) =>
        type is "Byte" or "SByte" or "Int16" or "UInt16" or "Int32" or "UInt32" or "Int64" or "UInt64";

    private static bool IsFloatingType(string type) =>
        type is "Single" or "Double" or "Decimal";

    private static string EntryKey(string section, string key) => section + "\u001f" + key;

    private static string ResolveConfigPath()
    {
        foreach (var root in EnumerateCandidateRoots())
        {
            var candidate = Path.Combine(root, "BepInEx", "config", ConfigFileName);
            if (File.Exists(candidate))
                return Path.GetFullPath(candidate);
        }

        var fallbackRoot = EnumerateCandidateRoots().FirstOrDefault() ?? Directory.GetCurrentDirectory();
        return Path.GetFullPath(Path.Combine(fallbackRoot, "BepInEx", "config", ConfigFileName));
    }

    private static IEnumerable<string> EnumerateCandidateRoots()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seeds = new[]
        {
            Directory.GetCurrentDirectory(),
            AppContext.BaseDirectory,
            Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? string.Empty
        };

        foreach (var seed in seeds)
        {
            if (string.IsNullOrWhiteSpace(seed))
                continue;

            DirectoryInfo? directory;
            try { directory = new DirectoryInfo(Path.GetFullPath(seed)); }
            catch { continue; }

            for (var depth = 0; depth < 8 && directory is not null; depth++, directory = directory.Parent)
            {
                if (seen.Add(directory.FullName))
                    yield return directory.FullName;
            }
        }
    }

    private static bool IsSameOriginRequest(HttpContext context)
    {
        if (!context.Request.Headers.TryGetValue("Origin", out var originValues) || originValues.Count == 0)
            return true;

        var origin = originValues[0];
        if (string.IsNullOrWhiteSpace(origin) || !Uri.TryCreate(origin, UriKind.Absolute, out var uri))
            return false;

        if (!string.Equals(uri.Scheme, context.Request.Scheme, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(uri.Host, context.Request.Host.Host, StringComparison.OrdinalIgnoreCase))
            return false;

        var requestPort = context.Request.Host.Port ?? (context.Request.IsHttps ? 443 : 80);
        return uri.Port == requestPort;
    }

    private static string NormalizePath(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return "/";
        return value.Length > 1 && value.EndsWith('/') ? value.TrimEnd('/') : value;
    }

    private static string LoadEmbeddedIndex()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ImpactCue.WebConfig.index.html")
            ?? throw new InvalidOperationException("Embedded ImpactCue Web Config UI is missing.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private static async Task WriteJsonAsync(HttpContext context, int statusCode, object payload, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        await WriteTextAsync(context, statusCode, "application/json; charset=utf-8", json, cancellationToken);
    }

    private static async Task WriteTextAsync(HttpContext context, int statusCode, string contentType, string text, CancellationToken cancellationToken)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = contentType;
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["Content-Security-Policy"] = "default-src 'self'; style-src 'self' 'unsafe-inline'; script-src 'self' 'unsafe-inline'; img-src 'self' data:; connect-src 'self'; frame-ancestors 'none'";
        await context.Response.WriteAsync(text, Encoding.UTF8, cancellationToken);
    }

    private sealed record SaveRequest(List<SettingUpdate> Updates);
}

internal sealed record SettingUpdate(string Section, string Key, string Value);

internal sealed record WebConfigDocument(List<WebConfigSection> Sections);
internal sealed record WebConfigSection(string Name, bool Internal, List<WebConfigEntry> Entries);
internal sealed record WebConfigEntry(
    string Section,
    string Key,
    string Value,
    string Type,
    string Description,
    string DefaultValue,
    double? Min,
    double? Max,
    List<string> AcceptableValues,
    bool Internal
);

internal static partial class ImpactCueConfigParser
{
    private static readonly Regex RangeRegex = new(
        @"^# Acceptable value range:\s*From\s+(.+?)\s+to\s+(.+?)\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    internal static WebConfigDocument Read(string path)
    {
        var sections = new List<WebConfigSection>();
        WebConfigSectionBuilder? current = null;
        var commentLines = new List<string>();

        foreach (var rawLine in File.ReadLines(path))
        {
            var line = rawLine.Trim();
            if (line.StartsWith('[') && line.EndsWith(']') && line.Length > 2)
            {
                if (current is not null)
                    sections.Add(current.Build());

                var name = line[1..^1].Trim();
                current = new WebConfigSectionBuilder(name, IsInternalSection(name));
                commentLines.Clear();
                continue;
            }

            if (line.StartsWith('#'))
            {
                commentLines.Add(line);
                continue;
            }

            if (line.Length == 0)
            {
                continue;
            }

            var equals = rawLine.IndexOf('=');
            if (equals <= 0 || current is null)
            {
                commentLines.Clear();
                continue;
            }

            var key = rawLine[..equals].Trim();
            var value = rawLine[(equals + 1)..].Trim();
            var metadata = ParseMetadata(commentLines);
            current.Entries.Add(new WebConfigEntry(
                current.Name,
                key,
                value,
                metadata.Type,
                metadata.Description,
                metadata.DefaultValue,
                metadata.Min,
                metadata.Max,
                metadata.AcceptableValues,
                current.Internal));
            commentLines.Clear();
        }

        if (current is not null)
            sections.Add(current.Build());

        ApplyCustomFactionIconOptions(path, sections);
        return new WebConfigDocument(sections);
    }

    private const string CustomFactionIconSection = "08.6 Custom Faction Icons";
    private static readonly HashSet<string> CustomFactionIconFileKeys = new(StringComparer.Ordinal)
    {
        "PMC Icon File", "USEC Icon File", "BEAR Icon File",
        "Scav Icon File", "Guard Icon File", "Boss Icon File"
    };

    private static void ApplyCustomFactionIconOptions(string configPath, List<WebConfigSection> sections)
    {
        var section = sections.FirstOrDefault(x => string.Equals(x.Name, CustomFactionIconSection, StringComparison.Ordinal));
        if (section is null)
            return;

        var discovered = DiscoverCustomFactionIconFileOptions(configPath);
        var factionDirectory = ResolveCustomFactionIconDirectory(configPath);
        for (var i = 0; i < section.Entries.Count; i++)
        {
            var entry = section.Entries[i];
            if (!CustomFactionIconFileKeys.Contains(entry.Key))
                continue;

            if (IsLegacyBuiltInFactionName(entry.Key, entry.Value, factionDirectory))
            {
                entry = entry with { Value = string.Empty };
                section.Entries[i] = entry;
            }

            entry.AcceptableValues.Clear();
            entry.AcceptableValues.Add(string.Empty);
            foreach (var fileName in discovered)
                AddCustomFactionIconFileOption(entry.AcceptableValues, fileName);

        }
    }

    private static bool IsLegacyBuiltInFactionName(string key, string? selection, string directory)
    {
        var filename = key switch
        {
            "PMC Icon File" => "pmc.png",
            "USEC Icon File" => "usec.png",
            "BEAR Icon File" => "bear.png",
            "Scav Icon File" => "scav.png",
            "Guard Icon File" => "guard.png",
            "Boss Icon File" => "boss.png",
            _ => string.Empty
        };
        if (string.IsNullOrWhiteSpace(filename) ||
            !string.Equals(selection?.Trim(), filename, StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(directory))
            return false;
        try
        {
            return !File.Exists(Path.Combine(directory, filename));
        }
        catch
        {
            return false;
        }
    }

    private static List<string> DiscoverCustomFactionIconFileOptions(string configPath)
    {
        var options = new List<string>();
        var directory = ResolveCustomFactionIconDirectory(configPath);
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            return options;

        try
        {
            var files = Directory.GetFiles(directory, "*", SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            foreach (var file in files)
                AddCustomFactionIconFileOption(options, Path.GetFileName(file));
        }
        catch
        {
        }
        return options;
    }

    private static string ResolveCustomFactionIconDirectory(string configPath)
    {
        try
        {
            var configDirectory = Path.GetDirectoryName(Path.GetFullPath(configPath));
            var bepinExDirectory = configDirectory is null ? null : Directory.GetParent(configDirectory)?.FullName;
            if (string.IsNullOrWhiteSpace(bepinExDirectory))
                return string.Empty;

            var pluginsDirectory = Path.Combine(bepinExDirectory, "plugins");
            var standardPlugin = Path.Combine(pluginsDirectory, "ImpactCue-UI-MOD");
            var standard = Path.Combine(standardPlugin, "FactionIcons");
            if (File.Exists(Path.Combine(standardPlugin, "ImpactCue-UI-MOD.dll")))
                return standard;

            var directDll = Path.Combine(pluginsDirectory, "ImpactCue-UI-MOD.dll");
            var directIcons = Path.Combine(pluginsDirectory, "FactionIcons");
            if (File.Exists(directDll))
                return directIcons;

            if (Directory.Exists(pluginsDirectory))
            {
                foreach (var pluginDirectory in Directory.GetDirectories(pluginsDirectory, "*", SearchOption.TopDirectoryOnly))
                {
                    if (File.Exists(Path.Combine(pluginDirectory, "ImpactCue-UI-MOD.dll")))
                        return Path.Combine(pluginDirectory, "FactionIcons");
                }
            }

            return string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static void AddCustomFactionIconFileOption(List<string> options, string? candidate)
    {
        var fileName = (candidate ?? string.Empty).Trim();
        if (!IsSafeCustomFactionIconFileName(fileName))
            return;
        if (options.Any(x => string.Equals(x, fileName, StringComparison.OrdinalIgnoreCase)))
            return;
        options.Add(fileName);
    }

    private static bool IsSafeCustomFactionIconFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) ||
            !fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
            fileName.IndexOfAny(['/', '\\', ':', '*', '?', '"', '<', '>', '|']) >= 0)
            return false;
        return !fileName.Any(char.IsControl);
    }

    internal static void ApplyUpdates(string path, IReadOnlyList<SettingUpdate> updates)
    {
        var map = updates.ToDictionary(x => x.Section + "\u001f" + x.Key, StringComparer.Ordinal);
        var lines = File.ReadAllLines(path);
        var currentSection = string.Empty;
        var applied = new HashSet<string>(StringComparer.Ordinal);

        for (var i = 0; i < lines.Length; i++)
        {
            var trimmed = lines[i].Trim();
            if (trimmed.StartsWith('[') && trimmed.EndsWith(']') && trimmed.Length > 2)
            {
                currentSection = trimmed[1..^1].Trim();
                continue;
            }

            if (trimmed.Length == 0 || trimmed.StartsWith('#'))
                continue;

            var equals = lines[i].IndexOf('=');
            if (equals <= 0)
                continue;

            var key = lines[i][..equals].Trim();
            var compound = currentSection + "\u001f" + key;
            if (!map.TryGetValue(compound, out var update))
                continue;

            lines[i] = key + " = " + update.Value;
            applied.Add(compound);
        }

        if (applied.Count != map.Count)
            throw new InvalidOperationException("One or more ImpactCue settings changed while the Web Config save was in progress. Reload the page and try again.");

        var tempPath = path + ".impactcue-web." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllLines(tempPath, lines, new UTF8Encoding(false));
            File.Move(tempPath, path, true);
        }
        finally
        {
            File.Delete(tempPath);
        }
    }

    private static bool IsInternalSection(string section)
    {
        var trimmed = section.TrimStart();
        return trimmed.StartsWith("00.", StringComparison.Ordinal) ||
               trimmed.StartsWith("99.", StringComparison.Ordinal) ||
               trimmed.Contains("Internal", StringComparison.OrdinalIgnoreCase);
    }

    private static EntryMetadata ParseMetadata(IReadOnlyList<string> comments)
    {
        var descriptions = new List<string>();
        var type = string.Empty;
        var defaultValue = string.Empty;
        double? min = null;
        double? max = null;
        var acceptable = new List<string>();

        foreach (var comment in comments)
        {
            if (comment.StartsWith("##", StringComparison.Ordinal))
            {
                var text = comment.Length > 2 ? comment[2..].Trim() : string.Empty;
                if (text.Length > 0)
                    descriptions.Add(text);
                continue;
            }

            const string typePrefix = "# Setting type:";
            const string defaultPrefix = "# Default value:";
            const string valuesPrefix = "# Acceptable values:";

            if (comment.StartsWith(typePrefix, StringComparison.OrdinalIgnoreCase))
            {
                type = comment[typePrefix.Length..].Trim();
                continue;
            }
            if (comment.StartsWith(defaultPrefix, StringComparison.OrdinalIgnoreCase))
            {
                defaultValue = comment[defaultPrefix.Length..].Trim();
                continue;
            }
            if (comment.StartsWith(valuesPrefix, StringComparison.OrdinalIgnoreCase))
            {
                acceptable.AddRange(comment[valuesPrefix.Length..]
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
                continue;
            }

            var range = RangeRegex.Match(comment);
            if (range.Success)
            {
                min = TryParseNumber(range.Groups[1].Value);
                max = TryParseNumber(range.Groups[2].Value);
            }
        }

        return new EntryMetadata(string.Join("\n", descriptions), type, defaultValue, min, max, acceptable);
    }

    private static double? TryParseNumber(string text)
    {
        var normalized = text.Trim().Replace(',', '.');
        return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;
    }

    private sealed record EntryMetadata(
        string Description,
        string Type,
        string DefaultValue,
        double? Min,
        double? Max,
        List<string> AcceptableValues);

    private sealed class WebConfigSectionBuilder(string name, bool internalSection)
    {
        internal string Name { get; } = name;
        internal bool Internal { get; } = internalSection;
        internal List<WebConfigEntry> Entries { get; } = [];
        internal WebConfigSection Build() => new(Name, Internal, Entries);
    }
}
