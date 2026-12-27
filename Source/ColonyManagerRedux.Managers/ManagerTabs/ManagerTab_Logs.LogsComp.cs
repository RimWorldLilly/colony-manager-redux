// ManagerTab_Logs.LogsComp.cs
// Copyright (c) 2024–2025 Alexander Krivács Schrøder

using ilyvion.Laboratory.Collections;

namespace ColonyManagerRedux.Managers;

internal partial class ManagerTab_Logs
{
    [HotSwappable]
    public sealed class LogsComp : ManagerComp, IJobLogger
    {
        // This is set by Initialize immediately after the comp is instantiated
        private CircularBuffer<ManagerLog> _logs = null!;
        private bool _enabled;

        private static ManagerSettings_Logs CurrentSettings =>
            ColonyManagerReduxMod.Settings.ManagerSettingsFor<ManagerSettings_Logs>(
                ManagerDefOf.CM_LogsManager
            )!;

        public IEnumerable<ManagerLog> Logs
        {
            get
            {
                ApplyCurrentSettings();
                return _logs;
            }
        }

        public bool Enabled => _enabled && !CurrentSettings.DisableLogRecording;

        public override void Initialize()
        {
            var settings = CurrentSettings;
            var (capacity, enabled) = ComputeCapacity(
                settings.KeepLogCount,
                settings.DisableLogRecording
            );
            _logs = new(capacity);
            _enabled = enabled;
        }

        internal static (int Capacity, bool Enabled) ComputeCapacity(int keepLogCount) =>
            ComputeCapacity(keepLogCount, disableLogRecording: false);

        internal static (int Capacity, bool Enabled) ComputeCapacity(
            int keepLogCount,
            bool disableLogRecording
        ) => (
            keepLogCount > 0 ? keepLogCount : 1,
            keepLogCount > 0 && !disableLogRecording
        );

        private void ApplyCurrentSettings()
        {
            var settings = CurrentSettings;
            var (capacity, enabled) = ComputeCapacity(
                settings.KeepLogCount,
                settings.DisableLogRecording
            );

            if (_logs == null)
            {
                _logs = new(capacity);
                _enabled = enabled;
                return;
            }

            if (!enabled)
            {
                _logs.Clear();
                _enabled = false;
                return;
            }

            if (!_enabled)
            {
                _logs = new(capacity);
                _enabled = true;
                return;
            }

            if (_logs.Capacity != capacity)
            {
                var oldLogs = _logs;
                _logs = new(capacity);
                foreach (var log in ResizeKeepingNewest([.. oldLogs], capacity))
                {
                    _logs.PushBack(log);
                }
            }
        }

        internal static List<T> ResizeKeepingNewest<T>(
            IReadOnlyList<T> oldestToNewest,
            int newCapacity
        ) => [.. oldestToNewest.Skip(Math.Max(0, oldestToNewest.Count - newCapacity))];

        public void AddLog(ManagerLog log)
        {
            ApplyCurrentSettings();
            if (_enabled)
            {
                _logs.PushBack(log);
            }
        }

        public override void Notify_JobDeleted(ManagerJob job)
        {
            ApplyCurrentSettings();
            if (!_enabled)
            {
                return;
            }

            foreach (var log in _logs)
            {
                log.ForgetJob(job);
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();

            if (Scribe.mode == LoadSaveMode.Saving)
            {
                ApplyCurrentSettings();
            }
            Scribe_CircularBuffer.Look(ref _logs!, "logs");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                var loadedLogs = _logs;
                _logs = null!;
                _enabled = false;
                ApplyCurrentSettings();
                if (_enabled && loadedLogs != null)
                {
                    foreach (var log in ResizeKeepingNewest([.. loadedLogs], _logs.Capacity))
                    {
                        _logs.PushBack(log);
                    }
                }
            }
        }
    }
}

internal static class LogsComp_ManagerLogsExtensions
{
    public static void AddLog(this Manager manager, ManagerLog log) =>
        manager.CompOfType<ManagerTab_Logs.LogsComp>()!.AddLog(log);

    public static IEnumerable<ManagerLog> Logs(this Manager manager) =>
        manager.CompOfType<ManagerTab_Logs.LogsComp>()!.Logs;
}
