using BepInEx;
using BepInEx.Configuration;
using System;
using System.IO;
using System.Linq;

namespace SimHubTelemetry
{
    // The settings file, BepInEx/config/simhubhaptics.cfg. BepInEx itself would name it
    // after the plugin ID, as it was up to 1.3.1; such a file is taken over once.
    internal static class Settings
    {
        internal const string FileName = "simhubhaptics.cfg";
        internal static ConfigFile File { get; private set; }

        internal static ConfigEntryBase[] Entries =>
            File == null ? new ConfigEntryBase[0] : File.Select(entry => entry.Value).ToArray();

        internal static ConfigFile Open(string folder, BepInPlugin plugin)
        {
            string file = Path.Combine(folder, FileName);
            string old = Path.Combine(folder, plugin.GUID + ".cfg");
            try
            {
                if (!System.IO.File.Exists(file) && System.IO.File.Exists(old))
                {
                    System.IO.File.Move(old, file);
                    Plugin.Log?.LogInfo("Settings moved from " + plugin.GUID + ".cfg to " + FileName + ".");
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("The old settings could not be taken over: " + ex.Message);
            }
            return File = new ConfigFile(file, true, plugin);
        }
    }
}
