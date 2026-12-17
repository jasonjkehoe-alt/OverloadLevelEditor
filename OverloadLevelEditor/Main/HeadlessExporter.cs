using System;
using System.IO;
using System.Diagnostics;
using Microsoft.Win32;

namespace OverloadLevelEditor
{
    public static class HeadlessExporter
    {
        public static string FindDefaultEditorRoot()
        {
            try
            {
                using (var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (var key = hklm.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 448850"))
                {
                    if (key != null)
                    {
                        string installLoc = (string)key.GetValue("InstallLocation");
                        if (!string.IsNullOrEmpty(installLoc))
                        {
                            string editorDir = Path.Combine(installLoc, "OverloadLevelEditor");
                            if (Directory.Exists(editorDir))
                                return editorDir;
                        }
                    }
                }
            }
            catch {}

            string defaultPath = @"C:\Program Files (x86)\Steam\steamapps\common\Overload\OverloadLevelEditor";
            if (Directory.Exists(defaultPath))
                return defaultPath;

            return AppDomain.CurrentDomain.BaseDirectory;
        }

        public static bool Export(string inputLevelPath, string outputPath, string editorRoot, string customTexDir, bool createMission, bool allVis = false, int sparseVisThreshold = 0)
        {
            if (!File.Exists(inputLevelPath))
            {
                Console.WriteLine($"[ERROR] Input level file not found: {inputLevelPath}");
                return false;
            }

            if (string.IsNullOrEmpty(outputPath))
            {
                outputPath = Path.ChangeExtension(inputLevelPath, ".sp");
            }

            string outDir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
            {
                Directory.CreateDirectory(outDir);
            }

            if (string.IsNullOrEmpty(editorRoot) || !Directory.Exists(editorRoot))
            {
                editorRoot = FindDefaultEditorRoot();
            }

            if (string.IsNullOrEmpty(customTexDir))
            {
                string candidate = Path.Combine(Path.GetDirectoryName(inputLevelPath), "LevelTextures");
                if (Directory.Exists(candidate))
                {
                    customTexDir = candidate;
                }
            }

            Console.WriteLine($"=== Overload Headless Level Exporter ===");
            Console.WriteLine($"Input level:  {inputLevelPath}");
            Console.WriteLine($"Output SP:    {outputPath}");
            Console.WriteLine($"Editor Root:  {editorRoot}");
            Console.WriteLine($"Textures Dir: {(string.IsNullOrEmpty(customTexDir) ? "(None)" : customTexDir)}");
            Console.WriteLine($"All-Vis: {(allVis ? "ON (all segments mutually visible)" : "OFF (raycast visibility)")}");
            Console.WriteLine($"Sparse-Vis-Threshold: {(sparseVisThreshold > 0 ? sparseVisThreshold.ToString() : "OFF (dense visibility table)")}");

            OverloadLevelExport.SceneBroker.CustomTexturesDir = customTexDir;

            // Visibility mode for this export: --all-vis treats every segment
            // pair as mutually visible (the old D3 behaviour); the default is
            // the real raycast visibility test.
            Segment2SegmentVis.AllSegmentsMutuallyVisible = allVis;
            Segment2SegmentVis.SparseVisibilityThreshold = sparseVisThreshold;

            var sw = Stopwatch.StartNew();
            OverloadLevelExport.LevelType exportType = OverloadLevelExport.LevelType.SinglePlayer;
            if (outputPath.EndsWith(".mp", StringComparison.OrdinalIgnoreCase))
            {
                exportType = OverloadLevelExport.LevelType.MultiPlayer;
            }
            else if (outputPath.EndsWith(".cm", StringComparison.OrdinalIgnoreCase))
            {
                exportType = OverloadLevelExport.LevelType.ChallengeMode;
            }

            try
            {
                UnityEngine.Debug.LogCallback = (int level, string msg) =>
                {
                    string tag = level == 2 ? "ERROR" : level == 1 ? "WARN" : "INFO";
                    Console.WriteLine($"[{tag}] {msg}");
                };

                using (var serializer = new OverloadLevelConvertSerializer(outputPath, true))
                {
                    OverloadLevelConverter.WriteSerializationLevelHeader(serializer, (uint)exportType);

                    using (var sceneBroker = new OverloadLevelExport.SceneBroker(serializer, exportType))
                    {
                        serializer.Context = sceneBroker;
                        OverloadLevelExport.SceneBroker.ActiveSceneBrokerInstance = sceneBroker;

                        try
                        {
                            string levelName = Path.GetFileNameWithoutExtension(outputPath);
                            OverloadLevelConverter.ConvertLevel(inputLevelPath, levelName, editorRoot, sceneBroker);

                            var doneCmd = new OverloadLevelExport.CmdDone();
                            doneCmd.Serialize(serializer);
                        }
                        finally
                        {
                            serializer.Context = null;
                            OverloadLevelExport.SceneBroker.ActiveSceneBrokerInstance = null;
                        }
                    }
                }

                sw.Stop();
                Console.WriteLine($"[SUCCESS] Exported {(exportType == OverloadLevelExport.LevelType.MultiPlayer ? ".mp" : ".sp")} in {sw.ElapsedMilliseconds} ms ({new FileInfo(outputPath).Length} bytes)");

                if (createMission)
                {
                    string missionPath = Path.ChangeExtension(outputPath, ".mission");
                    WriteMissionFile(missionPath, Path.GetFileNameWithoutExtension(outputPath));
                    Console.WriteLine($"[SUCCESS] Created companion mission: {missionPath}");
                }

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FATAL] Export failed: {ex.Message}\n{ex.StackTrace}");
                return false;
            }
            finally
            {
                UnityEngine.Debug.LogCallback = null;
                GC.Collect();
            }
        }

        public static void WriteMissionFile(string missionPath, string levelName)
        {
            string visibleName = levelName.Replace('_', ' ').Replace('-', ' ').ToUpper();
            using (var w = new StreamWriter(missionPath, false, System.Text.Encoding.UTF8))
            {
                w.WriteLine($"# Mission file generated by Overload Headless Exporter");
                w.WriteLine($"display_name:");
                w.WriteLine($" EN: \"{visibleName}\"");
                w.WriteLine($" ES: \"{visibleName}\"");
                w.WriteLine($" FR: \"{visibleName}\"");
                w.WriteLine($" DE: \"{visibleName}\"");
                w.WriteLine($" RU: \"{visibleName}\"");
                w.WriteLine($"levels:");
                w.WriteLine($" - name:");
                w.WriteLine($"    EN: \"{visibleName}\"");
                w.WriteLine($"    ES: \"{visibleName}\"");
                w.WriteLine($"    FR: \"{visibleName}\"");
                w.WriteLine($"    DE: \"{visibleName}\"");
                w.WriteLine($"    RU: \"{visibleName}\"");
                w.WriteLine($"   scene: {levelName}");
                w.WriteLine($"   music: outer_01");
                w.WriteLine($"   upgrade_points: 0");
                w.WriteLine($"   super_upgrade_points: 0");
                w.WriteLine($"   ammo: 0");
                w.WriteLine($"   loadout:");
                w.WriteLine($"    impulse: 0");
                w.WriteLine($"    falcon: [0, 10]");
            }
        }
    }
}
