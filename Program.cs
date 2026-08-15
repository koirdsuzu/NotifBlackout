using System;
using System.Threading;
using System.Windows.Forms;

namespace NotifBlackout;

internal static class Program
{
    // 二重起動防止用Mutex
    private static Mutex? _mutex;

    [STAThread]
    private static void Main()
    {
        _mutex = new Mutex(true, "NotifBlackout_SingleInstance_Mutex", out var isNew);
        if (!isNew)
        {
            MessageBox.Show("NotifBlackout は既に起動しています(タスクトレイを確認してください)。",
                "NotifBlackout", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        using var context = new TrayContext();
        Application.Run(context);

        GC.KeepAlive(_mutex);
    }
}
