using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;

namespace Dizzlow.ImpactCue;

internal sealed class ConfigEditSession : IDisposable
{
    private readonly ConfigFile _config;
    private readonly bool _autoSave;
    private readonly Dictionary<ConfigEntryBase, object> _baseline = new();
    private readonly HashSet<ConfigEntryBase> _edited = new();
    private DateTime _stamp;
    private bool _writing;

    internal ConfigEditSession(ConfigFile config, DateTime observed)
    {
        _config = config;
        _stamp = observed;
        _autoSave = config.SaveOnConfigSet;
        foreach (var pair in config) _baseline[pair.Value] = pair.Value.BoxedValue;
        config.SaveOnConfigSet = false;
        config.SettingChanged += Changed;
    }

    private void Changed(object sender, SettingChangedEventArgs args)
    {
        if (_writing) return;
        var entry = args.ChangedSetting;
        if (_baseline.TryGetValue(entry, out var initial) && Equals(initial, entry.BoxedValue))
            _edited.Remove(entry);
        else
            _edited.Add(entry);
    }

    internal bool Flush()
    {
        if (_writing || _edited.Count == 0) return false;
        _writing = true;
        try
        {
            string path = _config.ConfigFilePath;
            var written = File.GetLastWriteTimeUtc(path);
            bool external = _stamp != written && File.Exists(path);
            if (external)
            {
                var local = new Dictionary<ConfigEntryBase, object>();
                foreach (var entry in _edited) local[entry] = entry.BoxedValue;
                bool conflict = false;
                try
                {
                    _config.Reload();
                    foreach (var pair in local)
                    {
                        var disk = pair.Key.BoxedValue;
                        if (!Equals(disk, pair.Value) && _baseline.TryGetValue(pair.Key, out var previous) && !Equals(disk, previous))
                            conflict = true;
                    }
                }
                finally
                {
                    foreach (var pair in local) pair.Key.BoxedValue = pair.Value;
                }
                if (conflict)
                {
                    var folder = Path.Combine(Path.GetDirectoryName(path), "ImpactCue-ShareBackups");
                    Directory.CreateDirectory(folder);
                    var copy = Path.Combine(folder, "before-merge-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff") + ".cfg.bak");
                    File.Copy(path, copy);
                    Plugin.Log?.LogWarning("A setting changed on disk during editing. Kept the in-game value and backed up the file to " + copy);
                }
                if (File.GetLastWriteTimeUtc(path) != written)
                    throw new IOException("Settings changed again while merging. Save deferred.");
            }
            _config.Save();
            _stamp = File.GetLastWriteTimeUtc(path);
            if (external)
                foreach (var pair in _config) _baseline[pair.Value] = pair.Value.BoxedValue;
            else
                foreach (var entry in _edited) _baseline[entry] = entry.BoxedValue;
            _edited.Clear();
            return true;
        }
        finally { _writing = false; }
    }

    public void Dispose()
    {
        try { Flush(); }
        finally
        {
            _config.SettingChanged -= Changed;
            _config.SaveOnConfigSet = _autoSave;
        }
    }
}
