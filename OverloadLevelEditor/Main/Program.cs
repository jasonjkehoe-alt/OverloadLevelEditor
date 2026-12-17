/*
THE COMPUTER CODE CONTAINED HEREIN IS THE SOLE PROPERTY OF REVIVAL
PRODUCTIONS, LLC ("REVIVAL").  REVIVAL, IN DISTRIBUTING THE CODE TO
END-USERS, AND SUBJECT TO ALL OF THE TERMS AND CONDITIONS HEREIN, GRANTS A
ROYALTY-FREE, PERPETUAL LICENSE TO SUCH END-USERS FOR USE BY SUCH END-USERS
IN USING, DISPLAYING,  AND CREATING DERIVATIVE WORKS THEREOF, SO LONG AS
SUCH USE, DISPLAY OR CREATION IS FOR NON-COMMERCIAL, ROYALTY OR REVENUE
FREE PURPOSES.  IN NO EVENT SHALL THE END-USER USE THE COMPUTER CODE
CONTAINED HEREIN FOR REVENUE-BEARING PURPOSES.  THE END-USER UNDERSTANDS
AND AGREES TO THE TERMS HEREIN AND ACCEPTS THE SAME BY USE OF THIS FILE.  
COPYRIGHT 2015-2020 REVIVAL PRODUCTIONS, LLC.  ALL RIGHTS RESERVED.
*/

using Mono.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace OverloadLevelEditor
{
    static class Program
    {
        [DllImport("kernel32.dll")]
        static extern bool AttachConsole(int dwProcessId);
        private const int ATTACH_PARENT_PROCESS = -1;

        public static string m_datadir = System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetEntryAssembly().Location);
        public static string m_gamedir = null;

        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            string exportInput = null;
            string exportOutput = null;
            string exportRoot = null;
            string exportTexDir = null;
            bool exportMission = false;
            string dumpDoorBounds = null;
            bool allVis = false;
            int sparseVisThreshold = 0;

            OptionSet options = new OptionSet()
                .Add("datadir=", "Specifies the working folder for file operations", option => m_datadir = option)
                .Add("gamedir=", "Specifies the Overload folder (with Overload.exe) for rendering game models", option => m_gamedir = option)
                .Add("export-sp=", "Path to .overload file to export headlessly", option => exportInput = option)
                .Add("out-sp=", "Output path for the .sp file", option => exportOutput = option)
                .Add("export-mp=", "Path to .overload file to export headlessly as MP", option => exportInput = option)
                .Add("out-mp=", "Output path for the .mp file", option => exportOutput = option)
                .Add("export-cm=", "Path to .overload file to export headlessly as CM", option => exportInput = option)
                .Add("out-cm=", "Output path for the .cm file", option => exportOutput = option)
                .Add("editor-root=", "Editor assets root directory", option => exportRoot = option)
                .Add("textures-dir=", "Directory containing custom PNG textures", option => exportTexDir = option)
                .Add("mission", "Also export companion .mission file", option => exportMission = option != null)
                .Add("all-vis", "Treat all segments as mutually visible (skip raycast visibility; for large D3 levels)", option => allVis = option != null)
                .Add("sparse-vis-threshold=", "Above N segments write an empty visibility table (OLMod runtime rebuilds it sparsely from segment centres)", option => sparseVisThreshold = int.Parse(option))
                .Add("dump-door-bounds=", "Diagnostic: write door prefab bounds to file (requires --gamedir)", option => dumpDoorBounds = option);

            try
            {
                options.Parse(args);
            }
            catch (OptionException)
            {
                throw new Exception("Invalid command line argument");
            }

            if (!string.IsNullOrEmpty(dumpDoorBounds))
            {
                AttachConsole(ATTACH_PARENT_PROCESS);
                DoorBoundsDumper.Dump(m_gamedir, dumpDoorBounds);
                Environment.Exit(0);
                return;
            }

            if (!string.IsNullOrEmpty(exportInput))
            {
                AttachConsole(ATTACH_PARENT_PROCESS);
                bool ok = HeadlessExporter.Export(exportInput, exportOutput, exportRoot, exportTexDir, exportMission, allVis, sparseVisThreshold);
                Environment.Exit(ok ? 0 : 1);
                return;
            }

            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Redirect console output to log file
            try {
                FileStream fs = new FileStream("editor_debug_log.txt", FileMode.Create);
                StreamWriter sw = new StreamWriter(fs);
                sw.AutoFlush = true;
                Console.SetOut(sw);
                Console.SetError(sw);
            } catch {}

            AppDomain.CurrentDomain.UnhandledException += (s, e) => {
                LogException(e.ExceptionObject as Exception, "AppDomain.UnhandledException");
            };

            Application.ThreadException += (s, e) => {
                LogException(e.Exception, "Application.ThreadException");
            };

            try {
                Console.WriteLine("Starting EditorShell...");
                Application.Run(new EditorShell());
            } catch (Exception ex) {
                LogException(ex, "Main Loop Exception");
                MessageBox.Show("Fatal Error: " + ex.ToString());
            }
        }

        static void LogException(Exception ex, string source) {
            if (ex == null) return;
            string msg = $"[{DateTime.Now}] {source}: {ex.ToString()}\n";
            try {
                Console.WriteLine(msg);
                File.AppendAllText("editor_crash_log.txt", msg);
            } catch {}
        }
    }
}
