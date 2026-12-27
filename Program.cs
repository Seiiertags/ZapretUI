using System;
using System.Threading;
using System.Windows.Forms;
using ZapretUI.Core;
using ZapretUI.UI;

namespace ZapretUI
{
    internal static class Program
    {
        private const string MutexName = @"Local\ZapretUI_SingleInstance_Mutex";
        private const string ShowEventName = @"Local\ZapretUI_ShowWindow_Event";

        [STAThread]
        private static void Main(string[] args)
        {
            WindowsInterop.EnableDpiAwareness();

            bool startMinimized = false;
            bool autoConnect = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--minimized", StringComparison.OrdinalIgnoreCase)) startMinimized = true;
                    if (string.Equals(args[i], "--auto-connect", StringComparison.OrdinalIgnoreCase)) autoConnect = true;
                }
            }

            bool createdNew;
            using (var mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    // Signal existing instance to bring its window to front.
                    try
                    {
                        using (EventWaitHandle ev = EventWaitHandle.OpenExisting(ShowEventName))
                        {
                            ev.Set();
                        }
                    }
                    catch { }
                    return;
                }

                using (var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName))
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
                    {
                        MessageBox.Show("Непредвиденная ошибка:\n" + e.Exception.Message,
                            "Zapret UI", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    };

                    var form = new MainForm(startMinimized, autoConnect);

                    // Lightweight background waiter for second-instance activation
                    var waiter = new Thread(delegate()
                    {
                        while (!form.IsDisposed)
                        {
                            if (showEvent.WaitOne(1000))
                            {
                                try
                                {
                                    if (!form.IsDisposed && form.IsHandleCreated)
                                    {
                                        form.BeginInvoke(new Action(form.RestoreFromTray));
                                    }
                                }
                                catch { }
                            }
                        }
                    });
                    waiter.IsBackground = true;
                    waiter.Start();

                    Application.Run(form);
                }
            }
        }
    }
}
