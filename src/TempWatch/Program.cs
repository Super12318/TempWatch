using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace TempWatch
{
    internal static class Program
    {
        private static Mutex instanceMutex;
        internal static bool AutoInstallDriver;

        [STAThread]
        private static void Main(string[] args)
        {
            bool createdNew;
            AutoInstallDriver = Array.IndexOf(args, "--install-driver") >= 0;
            instanceMutex = new Mutex(true, @"Local\TempWatch.SingleInstance.v1", out createdNew);
            if (!createdNew)
            {
                bool restarting = Array.IndexOf(args, "--restart") >= 0;
                bool acquired = restarting && instanceMutex.WaitOne(10000);
                if (!acquired)
                {
                    MessageBox.Show("温巡已经在运行。\r\n请在任务栏中切换到已打开的窗口。",
                        "温巡 · TempWatch", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }

            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    WriteLog(e.Exception);
                    MessageBox.Show("程序遇到错误，详细信息已写入 startup-error.log。\r\n\r\n" +
                        e.Exception.Message, "温巡 · 运行错误",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                };
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                WriteLog(ex);
                MessageBox.Show(ex.ToString(), "TempWatch 启动失败",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (instanceMutex != null)
                {
                    try { instanceMutex.ReleaseMutex(); }
                    catch { }
                    instanceMutex.Dispose();
                    instanceMutex = null;
                }
            }
        }

        private static void WriteLog(Exception ex)
        {
            try
            {
                File.WriteAllText(Path.Combine(Application.StartupPath, "startup-error.log"), ex.ToString());
            }
            catch { }
        }
    }
}
