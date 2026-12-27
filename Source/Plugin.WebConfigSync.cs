using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    public sealed partial class Plugin
    {
        private const float ExternalConfigReloadProbeInterval = 0.75f;
        private float _nextExternalConfigReloadProbe;
        private DateTime _lastObservedConfigWriteUtc = DateTime.MinValue;
        private long _lastObservedConfigLength = -1L;
        private MethodInfo _configReloadMethod;
        private bool _configReloadUnavailableLogged;

        private ConfigEditSession _editSession;

        internal void OpenConfigEditor()
        {
            _editSession ??= new ConfigEditSession(Config, _lastObservedConfigWriteUtc);
        }

        internal void CloseConfigEditor()
        {
            var editing = _editSession;
            if (editing == null) return;
            try { editing.Dispose(); }
            catch (Exception ex) { Log?.LogWarning("Settings save failed: " + ex.Message); }
            finally { _editSession = null; }
        }

        private void WriteSettings()
        {
            if (_editSession == null) Config.Save();
            else if (!_editSession.Flush()) return;
            CaptureCurrentConfigFileStamp();
        }

        private void InitializeExternalConfigSync()
        {
            try
            {
                _configReloadMethod = Config?.GetType().GetMethod(
                    "Reload",
                    BindingFlags.Instance | BindingFlags.Public,
                    null,
                    Type.EmptyTypes,
                    null);

                CaptureCurrentConfigFileStamp();
            }
            catch (Exception ex)
            {
                Debug("External config sync init failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private void UpdateExternalConfigSync()
        {
            if (Time.unscaledTime < _nextExternalConfigReloadProbe)
                return;

            _nextExternalConfigReloadProbe = Time.unscaledTime + ExternalConfigReloadProbeInterval;

            if (IsConfigWriteBatchActive) return;
            if (_editSession != null)
            {
                try { WriteSettings(); }
                catch (Exception ex) { Log?.LogWarning("Settings save deferred: " + ex.Message); }
                return;
            }

            string path;
            try
            {
                path = Config?.ConfigFilePath;
            }
            catch
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return;

            DateTime writeUtc;
            long length;
            try
            {
                var info = new FileInfo(path);
                writeUtc = info.LastWriteTimeUtc;
                length = info.Length;
            }
            catch
            {
                return;
            }

            if (writeUtc == _lastObservedConfigWriteUtc && length == _lastObservedConfigLength)
                return;

            if (_configReloadMethod == null)
            {
                if (!_configReloadUnavailableLogged)
                {
                    _configReloadUnavailableLogged = true;
                    Debug("External config sync: BepInEx ConfigFile.Reload() is unavailable; Web Config changes will apply on the next game launch.");
                }

                _lastObservedConfigWriteUtc = writeUtc;
                _lastObservedConfigLength = length;
                return;
            }

            try
            {
                BeginConfigWriteBatch();
                try
                {
                    _configReloadMethod.Invoke(Config, null);
                }
                finally
                {
                    EndConfigWriteBatch(false);
                }
                CaptureCurrentConfigFileStamp();
                Debug("External config change detected; ImpactCue settings reloaded.");
            }
            catch (TargetInvocationException ex)
            {
                var inner = ex.InnerException ?? ex;
                Debug("External config reload failed: " + inner.GetType().Name + ": " + inner.Message);
            }
            catch (Exception ex)
            {
                Debug("External config reload failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private void CaptureCurrentConfigFileStamp()
        {
            try
            {
                var path = Config?.ConfigFilePath;
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                    return;

                var info = new FileInfo(path);
                _lastObservedConfigWriteUtc = info.LastWriteTimeUtc;
                _lastObservedConfigLength = info.Length;
            }
            catch
            {
            }
        }
    }
}
