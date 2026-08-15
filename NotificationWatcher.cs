using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace NotifBlackout;

/// <summary>
/// Windows の通知(トースト / アクションセンター)ウィンドウが表示されたことを
/// SetWinEventHook でイベント駆動に検知し、
/// SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE) を適用する。
///
/// この属性が付いたウィンドウは:
///   - 自分のモニター上では通常どおり表示される
///   - 画面共有 / リモートデスクトップ / 画面キャプチャ(Windows.Graphics.Capture,
///     多くの録画・配信ソフト、Zoom/Teams/Discord等の画面共有、RDP)には映らない
///     (DWMが描画時点で除外するため、キャプチャ側には「何も無い」状態になる。
///      いわゆる「黒塗り」に見える実装もキャプチャ手法によって異なる)
///
/// ポーリングではなくイベントフックのみで待ち受けるため、
/// 通知が出ていない間はほぼCPU/メモリを消費しない。
/// </summary>
public sealed class NotificationWatcher : IDisposable
{
    private const uint EVENT_OBJECT_CREATE = 0x8000;
    private const uint EVENT_OBJECT_SHOW = 0x8002;
    private const uint WINEVENT_OUTOFCONTEXT = 0x0000;
    private const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011;

    private delegate void WinEventDelegate(IntPtr hWinEventHook, uint eventType, IntPtr hwnd,
        int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

    [DllImport("user32.dll")]
    private static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr hmodWinEventProc,
        WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern bool UnhookWinEvent(IntPtr hWinEventHook);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    private static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);

    // 通知トースト / アクションセンターをホストするプロセス名
    // (Windows 11 22H2以降では ShellExperienceHost, 一部環境では ShellHost)
    private static readonly string[] NotificationHostProcesses =
    {
        "ShellExperienceHost",
        "ShellHost",
    };

    private IntPtr _hook;
    private readonly WinEventDelegate _callback;
    private bool _running;

    public NotificationWatcher()
    {
        // デリゲートをフィールドに保持しておかないとGCに回収されコールバックが呼ばれなくなる
        _callback = OnWinEvent;
    }

    public void Start()
    {
        if (_running) return;
        _hook = SetWinEventHook(EVENT_OBJECT_CREATE, EVENT_OBJECT_SHOW, IntPtr.Zero,
            _callback, 0, 0, WINEVENT_OUTOFCONTEXT);
        _running = _hook != IntPtr.Zero;
    }

    public void Stop()
    {
        if (!_running) return;
        UnhookWinEvent(_hook);
        _hook = IntPtr.Zero;
        _running = false;
    }

    private void OnWinEvent(IntPtr hWinEventHook, uint eventType, IntPtr hwnd,
        int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
    {
        // idObject != OBJID_WINDOW や idChild != CHILDID_SELF は子要素イベントなので無視
        if (hwnd == IntPtr.Zero || idObject != 0 || idChild != 0) return;

        try
        {
            var sb = new StringBuilder(256);
            GetClassName(hwnd, sb, sb.Capacity);
            var className = sb.ToString();

            // Windows 10/11 の通知トースト・アクションセンターは
            // "Windows.UI.Core.CoreWindow" クラスで描画される
            if (!className.Equals("Windows.UI.Core.CoreWindow", StringComparison.Ordinal))
                return;

            GetWindowThreadProcessId(hwnd, out var pid);
            if (pid == 0) return;

            string procName;
            try { procName = Process.GetProcessById((int)pid).ProcessName; }
            catch { return; }

            var isNotificationHost = false;
            foreach (var name in NotificationHostProcesses)
            {
                if (procName.Equals(name, StringComparison.OrdinalIgnoreCase))
                {
                    isNotificationHost = true;
                    break;
                }
            }
            if (!isNotificationHost) return;

            SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE);
        }
        catch
        {
            // フックコールバック内の例外はアプリ全体をクラッシュさせないよう握りつぶす
        }
    }

    public void Dispose() => Stop();
}
