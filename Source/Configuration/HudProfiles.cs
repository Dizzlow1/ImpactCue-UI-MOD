using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx.Configuration;

namespace Dizzlow.ImpactCue;

internal sealed class HudProfiles
{
    private readonly ConfigFile _config;
    private readonly string _directory;
    private readonly List<FileInfo> _files = new();
    private readonly List<string> _matches = new();
    internal IReadOnlyList<string> Matches => _matches;
    internal string LastApplied { get; private set; }
    internal string UndoCode { get; private set; }

    internal HudProfiles(ConfigFile config)
    {
        _config = config;
        _directory = Path.Combine(Path.GetDirectoryName(config.ConfigFilePath), "ImpactCue-Profiles");
    }

    internal void Refresh(string filter, bool byName)
    {
        _files.Clear();
        _matches.Clear();
        if (!Directory.Exists(_directory)) return;
        foreach (var file in new DirectoryInfo(_directory).EnumerateFiles("HUD-*.txt"))
            if (file.Name.Length > 8 && (file.Attributes & FileAttributes.ReparsePoint) == 0)
                _files.Add(file);
        Filter(filter, byName);
    }

    internal void Filter(string filter, bool byName)
    {
        _files.Sort((a, b) =>
        {
            int time = byName ? 0 : b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc);
            return time != 0 ? time : StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name);
        });
        _matches.Clear();
        foreach (var file in _files)
        {
            var name = file.Name[4..^4];
            if (name.Contains(filter, StringComparison.OrdinalIgnoreCase)) _matches.Add(name);
        }
    }

    private string FileName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 32 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException(nameof(name));
        return Path.Combine(_directory, "HUD-" + name + ".txt");
    }

    internal void Save(string name)
    {
        var file = FileName(name);
        var code = ImpactCueShareCode.Export(_config, out _);
        Directory.CreateDirectory(_directory);
        using var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(Encoding.UTF8.GetBytes(code));
        LastApplied = name;
    }

    internal void Load(string name)
    {
        string code;
        if (name == null) code = UndoCode ?? throw new InvalidOperationException();
        else
        {
            var file = new FileInfo(FileName(name));
            if (file.Length > ImpactCueShareCode.MaxCodeLength + 4 || (file.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException();
            code = File.ReadAllText(file.FullName).Trim();
        }
        var changes = ImpactCueShareCode.Preview(_config, code, out var unknown);
        if (unknown != 0) throw new InvalidDataException();
        if (changes.Count != 0)
        {
            string backup = ImpactCueShareCode.Export(_config, out _);
            var backups = Path.Combine(Path.GetDirectoryName(_config.ConfigFilePath), "ImpactCue-ShareBackups");
            Directory.CreateDirectory(backups);
            File.WriteAllText(Path.Combine(backups, "before-profile-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff") + ".txt"), backup);
            ImpactCueShareCode.Apply(changes);
            UndoCode = name == null ? null : backup;
        }
        LastApplied = name;
    }
}
