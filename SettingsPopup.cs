using System;
using System.Drawing;
using System.Windows.Forms;

namespace NotifBlackout;

public sealed class SettingsPopup : Form
{
    public event Action<bool>? EnabledToggled;
    public event Action<bool>? StartupToggled;

    public SettingsPopup(bool enabled, bool startup)
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        BackColor = Color.White;
        Size = new Size(280, 100);

        var titleLabel = new Label
        {
            Text = "NotifBlackout",
            AutoSize = true,
            Location = new Point(16, 10),
            Font = new Font("Yu Gothic UI", 9, FontStyle.Bold),
            ForeColor = Color.FromArgb(90, 90, 90)
        };

        var enabledLabel = new Label
        {
            Text = "有効化",
            AutoSize = true,
            Location = new Point(16, 38),
            Font = new Font("Yu Gothic UI", 10)
        };
        var enabledToggle = new ToggleSwitch { Location = new Point(220, 36), Checked = enabled };
        enabledToggle.CheckedChanged += (_, _) => EnabledToggled?.Invoke(enabledToggle.Checked);

        var startupLabel = new Label
        {
            Text = "スタートアップ(自動起動)",
            AutoSize = true,
            Location = new Point(16, 68),
            Font = new Font("Yu Gothic UI", 10)
        };
        var startupToggle = new ToggleSwitch { Location = new Point(220, 66), Checked = startup };
        startupToggle.CheckedChanged += (_, _) => StartupToggled?.Invoke(startupToggle.Checked);

        Controls.Add(titleLabel);
        Controls.Add(enabledLabel);
        Controls.Add(enabledToggle);
        Controls.Add(startupLabel);
        Controls.Add(startupToggle);

        // フォーカスが外れたら閉じる(トレイの吹き出し風の挙動)
        Deactivate += (_, _) => Close();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(Color.FromArgb(220, 220, 220));
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
            return cp;
        }
    }
}
