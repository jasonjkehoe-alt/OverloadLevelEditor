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

namespace OverloadLevelEditor
{
    static class Program
    {
        public static string m_datadir = System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetEntryAssembly().Location);

        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            OptionSet options = new OptionSet()
                .Add("datadir=", "Specifies the working folder for file operations", option => m_datadir = option);

            try
            {
                options.Parse(args);
            }
            catch (OptionException)
            {
                throw new Exception("Invalid command line argument");
            }

            
            // Fix UI scaling issues
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Redirect console
            try {
                FileStream fs = new FileStream("dmesh_debug_log.txt", FileMode.Create);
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
                Application.Run(new Editor());
            } catch (Exception ex) {
                 LogException(ex, "Main Loop Exception");
                 MessageBox.Show("Fatal DMesh Error: " + ex.ToString());
            }
        }

        static void LogException(Exception ex, string source) {
            if (ex == null) return;
            string msg = $"[{DateTime.Now}] {source}: {ex.ToString()}\n";
            try {
                Console.WriteLine(msg);
                File.AppendAllText("dmesh_crash_log.txt", msg);
            } catch {}
        }
    }
}
