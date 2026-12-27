using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using BepInEx.Configuration;

namespace Dizzlow.ImpactCue
{
    internal static class ImpactCueShareCode
    {
        internal const string Prefix = "IC203-2:";
        private const string LegacyPrefix = "IC203-1:";
        internal const int MaxCodeLength = 200000;
        private const int MaxPayloadLength = 524288;
        private const int MaxSettings = 1024;
        private const int MaxSettingLength = 4096;
        private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);

        [DataContract]
        internal sealed class Row
        {
            [DataMember(Name = "section", Order = 0)] public string section { get; set; }
            [DataMember(Name = "key", Order = 1)] public string key { get; set; }
            [DataMember(Name = "value", Order = 2)] public string value { get; set; }
        }

        [DataContract]
        internal sealed class Envelope
        {
            [DataMember(Name = "version", Order = 0)] public int version = 1;
            [DataMember(Name = "settings", Order = 1)] public Row[] settings { get; set; }
        }

        internal static bool IsShareable(string section, string key)
        {
            if (string.IsNullOrEmpty(section) || string.IsNullOrEmpty(key) ||
                section == "99. Internal" && key.EndsWith(" Applied", StringComparison.Ordinal) ||
                section.StartsWith("00. Internal", StringComparison.OrdinalIgnoreCase) ||
                section.StartsWith("10. Advanced", StringComparison.OrdinalIgnoreCase) &&
                (key == "Developer Tools" || key == "Debug Logging"))
                return false;

            if (section == "01. General" &&
                (key == "Language" || key == "HUD Toggle Key" || key == "Standalone Settings Hotkey" ||
                 key == "HUD Position Edit Mode" || key == "HUD Click To Settings"))
                return false;

            if (key.IndexOf("Directory", StringComparison.OrdinalIgnoreCase) >= 0 ||
                key.IndexOf("Folder", StringComparison.OrdinalIgnoreCase) >= 0 ||
                key.IndexOf("Path", StringComparison.OrdinalIgnoreCase) >= 0 ||
                key == "Patch Notes")
                return false;
            return true;
        }

        private static bool IsSafeValue(string value)
        {
            return value != null && value.Length <= MaxSettingLength &&
                   value.IndexOf('\0') < 0 && value.IndexOf('\r') < 0 && value.IndexOf('\n') < 0 &&
                   value.IndexOf('\\') < 0 && value.IndexOf('/') < 0;
        }

        private static uint SettingId(string section, string key)
        {
            var bytes = StrictUtf8.GetBytes(section + "\u001f" + key);
            uint hash = 2166136261u;
            unchecked
            {
                for (int i = 0; i < bytes.Length; i++)
                    hash = (hash ^ bytes[i]) * 16777619u;
            }
            return hash;
        }

        private static void WriteVarUInt(Stream stream, uint value)
        {
            while (value >= 128) { stream.WriteByte((byte)((value & 127u) | 128u)); value >>= 7; }
            stream.WriteByte((byte)value);
        }

        private static uint ReadVarUInt(Stream stream)
        {
            uint result = 0;
            for (int shift = 0; shift <= 28; shift += 7)
            {
                int current = stream.ReadByte();
                if (current < 0) throw new FormatException("Truncated share code.");
                if (shift == 28 && current > 15) throw new FormatException("Invalid share code length.");
                result |= ((uint)current & 127u) << shift;
                if ((current & 128) == 0) return result;
            }
            throw new FormatException("Invalid share code length.");
        }

        private static void WriteUInt32(Stream output, uint n)
        {
            for (int i = 0; i < 4; i++) { output.WriteByte((byte)n); n >>= 8; }
        }

        private static uint ReadUInt32(Stream input)
        {
            uint number = 0;
            for (int i = 0; i < 4; i++)
            {
                int b = input.ReadByte();
                if (b < 0) throw new FormatException("Truncated share code.");
                number |= (uint)b << (i * 8);
            }
            return number;
        }

        internal static string Export(ConfigFile config, out int count)
        {
            if (config == null) throw new InvalidOperationException("Config is not loaded.");
            var rows = new List<KeyValuePair<uint, byte[]>>();
            var hashes = new HashSet<uint>();
            foreach (var pair in config)
            {
                var section = pair.Key.Section;
                var key = pair.Key.Key;
                if (!IsShareable(section, key) || pair.Value == null) continue;
                var value = pair.Value.GetSerializedValue();
                if (!IsSafeValue(value)) continue;
                uint id = SettingId(section, key);
                if (!hashes.Add(id)) throw new InvalidOperationException("Settings ID collision.");
                rows.Add(new KeyValuePair<uint, byte[]>(id, StrictUtf8.GetBytes(value)));
            }
            if (rows.Count > MaxSettings) throw new InvalidOperationException("Too many settings to share.");
            rows.Sort((a,b) => a.Key.CompareTo(b.Key));
            count = rows.Count;
            using (var uncompressed = new MemoryStream())
            {
                uncompressed.WriteByte((byte)'I'); uncompressed.WriteByte((byte)'C'); uncompressed.WriteByte(2);
                WriteVarUInt(uncompressed, (uint)rows.Count);
                foreach (var row in rows)
                {
                    WriteUInt32(uncompressed, row.Key);
                    WriteVarUInt(uncompressed, (uint)row.Value.Length);
                    uncompressed.Write(row.Value, 0, row.Value.Length);
                }
                if (uncompressed.Length > MaxPayloadLength)
                    throw new InvalidOperationException("Settings code is too large.");
                using (var output = new MemoryStream())
                {
                    using (var zip = new GZipStream(output, CompressionMode.Compress, true))
                    {
                        var bytes = uncompressed.ToArray();
                        zip.Write(bytes, 0, bytes.Length);
                    }
                    var code = Prefix + Convert.ToBase64String(output.ToArray())
                        .TrimEnd('=').Replace('+', '-').Replace('/', '_');
                    if (code.Length > MaxCodeLength)
                        throw new InvalidOperationException("Settings code is too long.");
                    return code;
                }
            }
        }

        private static byte[] DecodePayload(string input, out bool isLegacy)
        {
            if (string.IsNullOrWhiteSpace(input)) throw new FormatException("The share code is empty.");
            var code = input.Trim();
            if (code.Length > MaxCodeLength) throw new FormatException("Share code is too long.");
            isLegacy = code.StartsWith(LegacyPrefix, StringComparison.Ordinal);
            if (!isLegacy && !code.StartsWith(Prefix, StringComparison.Ordinal))
                throw new FormatException("Unsupported share code version.");
            string encoded = code.Substring(isLegacy ? LegacyPrefix.Length : Prefix.Length);
            if (!isLegacy)
            {
                if (encoded.IndexOf('+') >= 0 || encoded.IndexOf('/') >= 0 || encoded.IndexOf('=') >= 0)
                    throw new FormatException("Invalid share code characters.");
                encoded = encoded.Replace('-', '+').Replace('_', '/');
                if (encoded.Length % 4 == 1) throw new FormatException("Invalid share code characters.");
                encoded = encoded.PadRight((encoded.Length + 3) / 4 * 4, '=');
            }
            byte[] compressed;
            try { compressed = Convert.FromBase64String(encoded); }
            catch (FormatException) { throw new FormatException("Invalid share code characters."); }
            try
            {
                using (var data = new MemoryStream(compressed))
                using (var zip = new GZipStream(data, CompressionMode.Decompress))
                using (var output = new MemoryStream())
                {
                    var buffer = new byte[8192];
                    int size;
                    while ((size = zip.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        if (output.Length + size > MaxPayloadLength)
                            throw new FormatException("Share code payload exceeds the size limit.");
                        output.Write(buffer, 0, size);
                    }
                    return output.ToArray();
                }
            }
            catch (InvalidDataException ex) { throw new FormatException("Invalid compressed share code.", ex); }
        }

        internal static List<KeyValuePair<ConfigEntryBase, string>> Preview(
            ConfigFile config, string input, out int unavailable)
        {
            if (config == null) throw new InvalidOperationException("Config is not loaded.");
            bool legacy;
            byte[] bytes = DecodePayload(input, out legacy);
            var installed = new Dictionary<string, ConfigEntryBase>(StringComparer.Ordinal);
            var byId = new Dictionary<uint, ConfigEntryBase>();
            foreach (var pair in config)
            {
                if (pair.Value == null || !IsShareable(pair.Key.Section, pair.Key.Key)) continue;
                installed[pair.Key.Section + "\u001f" + pair.Key.Key] = pair.Value;
                uint id = SettingId(pair.Key.Section, pair.Key.Key);
                if (byId.ContainsKey(id)) throw new FormatException("Settings ID collision.");
                byId[id] = pair.Value;
            }
            unavailable = 0;
            var seenNames = new HashSet<string>(StringComparer.Ordinal);
            var seenIds = new HashSet<uint>();
            var valid = new List<KeyValuePair<ConfigEntryBase, string>>();
            if (legacy)
            {
                Envelope envelope;
                try
                {
                    using (var stream = new MemoryStream(bytes))
                        envelope = (Envelope)new DataContractJsonSerializer(typeof(Envelope)).ReadObject(stream);
                }
                catch (Exception ex) { throw new FormatException("Invalid legacy share code JSON.", ex); }
                if (envelope == null || envelope.version != 1 || envelope.settings == null || envelope.settings.Length > MaxSettings)
                    throw new FormatException("Invalid legacy share code.");
                foreach (var row in envelope.settings)
                {
                    if (row == null || !IsSafeValue(row.value)) throw new FormatException("Invalid setting.");
                    if (row.section == "99. Internal" && row.key != null && row.key.EndsWith(" Applied", StringComparison.Ordinal)) continue;
                    if (!IsShareable(row.section, row.key))
                        throw new FormatException("Share code contains an unsafe setting.");
                    var name = row.section + "\u001f" + row.key;
                    if (!seenNames.Add(name)) throw new FormatException("Duplicate setting in share code.");
                    ConfigEntryBase entry;
                    if (!installed.TryGetValue(name, out entry)) { unavailable++; continue; }
                    ValidateEntry(entry, row.value, valid);
                }
            }
            else
            {
                using (var stream = new MemoryStream(bytes))
                {
                    if (stream.ReadByte() != 'I' || stream.ReadByte() != 'C' || stream.ReadByte() != 2)
                        throw new FormatException("Invalid share code header.");
                    uint rowCount = ReadVarUInt(stream);
                    if (rowCount > MaxSettings) throw new FormatException("Too many settings in share code.");
                    for (uint i = 0; i < rowCount; i++)
                    {
                        uint id = ReadUInt32(stream);
                        uint size = ReadVarUInt(stream);
                        if (size > MaxSettingLength * 4 || size > stream.Length - stream.Position)
                            throw new FormatException("Invalid share code value size.");
                        var raw = new byte[(int)size];
                        if (stream.Read(raw, 0, raw.Length) != raw.Length)
                            throw new FormatException("Truncated share code.");
                        string value;
                        try { value = StrictUtf8.GetString(raw); }
                        catch (DecoderFallbackException ex) { throw new FormatException("Invalid share code text.", ex); }
                        if (!IsSafeValue(value)) throw new FormatException("Share code contains an unsafe value.");
                        if (!seenIds.Add(id)) throw new FormatException("Duplicate setting in share code.");
                        ConfigEntryBase entry;
                        if (!byId.TryGetValue(id, out entry)) { unavailable++; continue; }
                        ValidateEntry(entry, value, valid);
                    }
                    if (stream.Position != stream.Length) throw new FormatException("Unexpected trailing share code data.");
                }
            }
            return valid;
        }

        private static void ValidateEntry(ConfigEntryBase entry, string value,
            List<KeyValuePair<ConfigEntryBase, string>> valid)
        {
            object converted;
            try { converted = TomlTypeConverter.ConvertToValue(value, entry.SettingType); }
            catch (Exception) { throw new FormatException("Invalid value: " + entry.Definition.Key); }
            if (entry.Description != null && entry.Description.AcceptableValues != null &&
                !entry.Description.AcceptableValues.IsValid(converted))
                throw new FormatException("Value outside allowed range: " + entry.Definition.Key);
            if (!string.Equals(entry.GetSerializedValue(), value, StringComparison.Ordinal))
                valid.Add(new KeyValuePair<ConfigEntryBase, string>(entry, value));
        }

        internal static void Apply(List<KeyValuePair<ConfigEntryBase, string>> changes)
        {
            if (changes == null) throw new ArgumentNullException("changes");
            Plugin.BeginConfigWriteBatch();
            try { foreach (var change in changes) change.Key.SetSerializedValue(change.Value); }
            finally { Plugin.EndConfigWriteBatch(true); }
        }
    }
}
