using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static class LocalizationManager
    {
        private static readonly Dictionary<string, string> English =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> Active =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> EnglishUi =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> ActiveUi =
            new Dictionary<string, string>(StringComparer.Ordinal);

        internal static string ActiveLanguageCode { get; private set; } = "en";
        internal static string LocaleDirectory { get; private set; } = string.Empty;

        internal static string[] DiscoverLocaleOptions()
        {
            var options = new List<string>();
            options.Add("Auto");
            options.Add("en");

            try
            {
                var directory = ResolveLocaleDirectory();
                if (!Directory.Exists(directory))
                    return options.ToArray();

                var files = Directory.GetFiles(directory, "*.json", SearchOption.TopDirectoryOnly);
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);

                for (var i = 0; i < files.Length; i++)
                {
                    var code = Path.GetFileNameWithoutExtension(files[i]);
                    if (string.IsNullOrWhiteSpace(code) ||
                        string.Equals(code, "Auto", StringComparison.OrdinalIgnoreCase))
                        continue;

                    var duplicate = false;
                    for (var j = 1; j < options.Count; j++)
                    {
                        if (string.Equals(options[j], code, StringComparison.OrdinalIgnoreCase))
                        {
                            duplicate = true;
                            break;
                        }
                    }

                    if (!duplicate)
                        options.Add(code);
                }
            }
            catch (Exception ex)
            {
                if (Plugin.IsDebugLoggingEnabled)
                    Plugin.Debug("Locale discovery failed: " + ex.GetType().Name + ": " + ex.Message);
            }

            return options.ToArray();
        }

        internal static void Reload(string requestedLanguage)
        {
            try
            {
                LocaleDirectory = ResolveLocaleDirectory();

                English.Clear();
                Active.Clear();

                LoadInto(Path.Combine(LocaleDirectory, "en.json"), English);

                var code = ResolveLanguageCode(requestedLanguage);
                if (string.Equals(code, "en", StringComparison.OrdinalIgnoreCase))
                {
                    CopyInto(English, Active);
                    ActiveLanguageCode = "en";
                    RebuildUiCaches();
                    return;
                }

                var requested = new Dictionary<string, string>(StringComparer.Ordinal);
                LoadInto(Path.Combine(LocaleDirectory, code + ".json"), requested);
                if (requested.Count == 0)
                {
                    CopyInto(English, Active);
                    ActiveLanguageCode = "en";
                    RebuildUiCaches();
                    Plugin.Log?.LogWarning("ImpactCue locale '" + code + "' was not found or was invalid. Falling back to en.json.");
                    return;
                }

                CopyInto(English, Active);
                CopyInto(requested, Active);
                ActiveLanguageCode = code;
                RebuildUiCaches();
            }
            catch (Exception ex)
            {
                Active.Clear();
                CopyInto(English, Active);
                ActiveLanguageCode = "en";
                RebuildUiCaches();
                Plugin.Log?.LogWarning("ImpactCue localization failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        internal static string GetCategoryName(string section)
        {
            return Get("_category." + section, section ?? string.Empty);
        }

        internal static string GetSettingName(string section, string key)
        {
            return Get(section + "|" + key + "|name", key);
        }

        internal static string GetSettingDescription(string section, string key, string fallback)
        {
            return Get(section + "|" + key + "|description", fallback ?? string.Empty);
        }

        internal static string GetUiText(string key, string fallback)
        {
            if (!string.IsNullOrEmpty(key) && ActiveUi.TryGetValue(key, out var value) &&
                !string.IsNullOrWhiteSpace(value))
                return value;

            if (!string.IsNullOrEmpty(key) && EnglishUi.TryGetValue(key, out value) &&
                !string.IsNullOrWhiteSpace(value))
                return value;

            return fallback ?? string.Empty;
        }

        private static void RebuildUiCaches()
        {
            EnglishUi.Clear();
            ActiveUi.Clear();
            CopyUiEntries(English, EnglishUi);
            CopyUiEntries(Active, ActiveUi);
        }

        private static void CopyUiEntries(Dictionary<string, string> source, Dictionary<string, string> destination)
        {
            const string prefix = "_ui.";
            foreach (var pair in source)
            {
                if (pair.Key == null || !pair.Key.StartsWith(prefix, StringComparison.Ordinal))
                    continue;

                destination[pair.Key.Substring(prefix.Length)] = pair.Value;
            }
        }

        private static string Get(string key, string fallback)
        {
            if (!string.IsNullOrEmpty(key) && Active.TryGetValue(key, out var value) &&
                !string.IsNullOrWhiteSpace(value))
                return value;

            if (!string.IsNullOrEmpty(key) && English.TryGetValue(key, out value) &&
                !string.IsNullOrWhiteSpace(value))
                return value;

            return fallback ?? string.Empty;
        }

        private static string ResolveLocaleDirectory()
        {
            if (!string.IsNullOrEmpty(LocaleDirectory))
                return LocaleDirectory;

            var assemblyPath = Assembly.GetExecutingAssembly().Location;
            var pluginDirectory = Path.GetDirectoryName(assemblyPath) ?? string.Empty;
            LocaleDirectory = Path.Combine(pluginDirectory, "locales");
            return LocaleDirectory;
        }

        internal static void Shutdown()
        {
            English.Clear();
            Active.Clear();
            EnglishUi.Clear();
            ActiveUi.Clear();
            ActiveLanguageCode = "en";
            LocaleDirectory = string.Empty;
        }

        private static string ResolveLanguageCode(string requestedLanguage)
        {
            var value = (requestedLanguage ?? "Auto").Trim();
            if (value.Length == 0 || string.Equals(value, "Auto", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var culture = CultureInfo.CurrentUICulture;
                    if (culture != null)
                    {
                        if (LocaleFileExists(culture.Name))
                            return culture.Name;
                        if (LocaleFileExists(culture.TwoLetterISOLanguageName))
                            return culture.TwoLetterISOLanguageName;
                    }
                }
                catch { }

                try
                {
                    if (Application.systemLanguage == SystemLanguage.Japanese && LocaleFileExists("ja"))
                        return "ja";
                }
                catch { }

                return LocaleFileExists("en") ? "en" : "en";
            }

            if (value.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                value = value.Substring(0, value.Length - 5);

            value = value.Trim();
            if (value.Length == 0 || value.Length > 64)
                return "en";

            if (!string.Equals(Path.GetFileName(value), value, StringComparison.Ordinal) ||
                value.IndexOf(Path.DirectorySeparatorChar) >= 0 ||
                value.IndexOf(Path.AltDirectorySeparatorChar) >= 0)
                return "en";

            if (LocaleFileExists(value))
                return value;

            if (string.Equals(value, "Japanese", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "日本語", StringComparison.Ordinal))
                return "ja";

            if (string.Equals(value, "English", StringComparison.OrdinalIgnoreCase))
                return "en";

            return value;
        }

        private static bool LocaleFileExists(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return false;

            try
            {
                var directory = ResolveLocaleDirectory();
                return File.Exists(Path.Combine(directory, code + ".json"));
            }
            catch
            {
                return false;
            }
        }

        private static void CopyInto(Dictionary<string, string> source, Dictionary<string, string> destination)
        {
            foreach (var pair in source)
                destination[pair.Key] = pair.Value;
        }

        private static void LoadInto(string path, Dictionary<string, string> destination)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return;

            string json;
            try
            {
                json = File.ReadAllText(path, Encoding.UTF8);
            }
            catch
            {
                return;
            }

            var parsed = ParseFlatStringObject(json);
            foreach (var pair in parsed)
                destination[pair.Key] = pair.Value;
        }

        private static Dictionary<string, string> ParseFlatStringObject(string json)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            if (string.IsNullOrWhiteSpace(json))
                return result;

            var index = 0;
            SkipWhitespace(json, ref index);
            if (index >= json.Length || json[index] != '{')
                return result;
            index++;

            while (index < json.Length)
            {
                SkipWhitespace(json, ref index);
                if (index < json.Length && json[index] == '}')
                    break;

                var key = ReadJsonString(json, ref index);
                if (key == null)
                    break;

                SkipWhitespace(json, ref index);
                if (index >= json.Length || json[index] != ':')
                    break;
                index++;

                SkipWhitespace(json, ref index);
                var value = ReadJsonString(json, ref index);
                if (value == null)
                    break;

                result[key] = value;

                SkipWhitespace(json, ref index);
                if (index < json.Length && json[index] == ',')
                {
                    index++;
                    continue;
                }
                if (index < json.Length && json[index] == '}')
                    break;
            }

            return result;
        }

        private static string ReadJsonString(string json, ref int index)
        {
            SkipWhitespace(json, ref index);
            if (index >= json.Length || json[index] != '"')
                return null;
            index++;

            var builder = new StringBuilder();
            while (index < json.Length)
            {
                var c = json[index++];
                if (c == '"')
                    return builder.ToString();

                if (c != '\\')
                {
                    builder.Append(c);
                    continue;
                }

                if (index >= json.Length)
                    return null;

                var escape = json[index++];
                switch (escape)
                {
                    case '"': builder.Append('"'); break;
                    case '\\': builder.Append('\\'); break;
                    case '/': builder.Append('/'); break;
                    case 'b': builder.Append('\b'); break;
                    case 'f': builder.Append('\f'); break;
                    case 'n': builder.Append('\n'); break;
                    case 'r': builder.Append('\r'); break;
                    case 't': builder.Append('\t'); break;
                    case 'u':
                        if (index + 4 > json.Length)
                            return null;
                        var hex = json.Substring(index, 4);
                        if (!ushort.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var code))
                            return null;
                        builder.Append((char)code);
                        index += 4;
                        break;
                    default:
                        return null;
                }
            }

            return null;
        }

        private static void SkipWhitespace(string text, ref int index)
        {
            while (index < text.Length && char.IsWhiteSpace(text[index]))
                index++;
        }
    }
}
