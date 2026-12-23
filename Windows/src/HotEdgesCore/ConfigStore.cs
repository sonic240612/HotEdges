using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace HotEdgesCore
{
    public sealed class ConfigStore : IConfigStore
    {
        public string ConfigPath { get; }

        public ConfigStore(string configPath = null)
        {
            if (!string.IsNullOrWhiteSpace(configPath))
            {
                ConfigPath = configPath;
            }
            else
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                if (string.IsNullOrWhiteSpace(appData))
                {
                    appData = Path.GetTempPath();
                }
                ConfigPath = Path.Combine(appData, AppDefaults.ConfigFolderName, AppDefaults.ConfigFileName);
            }
        }

        public AppSettings Load()
        {
            if (!File.Exists(ConfigPath))
            {
                return new AppSettings();
            }

            try
            {
                byte[] bytes = File.ReadAllBytes(ConfigPath);
                if (bytes.Length == 0)
                {
                    return new AppSettings();
                }

                using var ms = new MemoryStream(bytes);
                var serializer = new DataContractJsonSerializer(typeof(AppSettings));
                return (serializer.ReadObject(ms) as AppSettings) ?? new AppSettings();
            }
            catch
            {
                return new AppSettings();
            }
        }

        public void Save(AppSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));

            string dir = Path.GetDirectoryName(ConfigPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            byte[] jsonBytes;
            using (var ms = new MemoryStream())
            {
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(
                    ms, Encoding.UTF8, ownsStream: false, indent: true, indentChars: AppDefaults.ConfigIndentChars))
                {
                    var serializer = new DataContractJsonSerializer(typeof(AppSettings));
                    serializer.WriteObject(writer, settings);
                    writer.Flush();
                }
                jsonBytes = ms.ToArray();
            }

            WriteAtomically(ConfigPath, jsonBytes);
        }

        private static void WriteAtomically(string path, byte[] bytes)
        {
            string tempPath = path + ".tmp." + Guid.NewGuid().ToString("N");
            File.WriteAllBytes(tempPath, bytes);
            if (File.Exists(path))
            {
                try
                {
                    File.Replace(tempPath, path, null);
                }
                catch
                {
                    File.Copy(tempPath, path, overwrite: true);
                    try { File.Delete(tempPath); } catch { }
                }
            }
            else
            {
                File.Move(tempPath, path);
            }
        }

        public static List<ZoneRule> RecommendedPresetRules() => new List<ZoneRule>
        {
            new ZoneRule(ScreenZone.TopEdge, ModifierSet.Ctrl, ZoneAction.System(SystemAction.TaskView)),
            new ZoneRule(ScreenZone.BottomEdge, ModifierSet.Ctrl, ZoneAction.System(SystemAction.ShowDesktop)),
            new ZoneRule(ScreenZone.LeftEdge, ModifierSet.Ctrl, ZoneAction.System(SystemAction.MoveLeftDesktop)),
            new ZoneRule(ScreenZone.RightEdge, ModifierSet.Ctrl, ZoneAction.System(SystemAction.MoveRightDesktop)),
            new ZoneRule(ScreenZone.TopRight, ModifierSet.Ctrl | ModifierSet.Alt, ZoneAction.System(SystemAction.LockScreen))
        };
    }
}
