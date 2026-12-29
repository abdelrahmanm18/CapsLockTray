using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Media;

internal sealed class CapsLockTrayContext : ApplicationContext
{
    private readonly NotifyIcon tray;
    private readonly ToolStripMenuItem stateItem;
    private readonly System.Windows.Forms.Timer poller;
    private readonly SoundPlayer onSound;
    private readonly SoundPlayer offSound;
    private readonly Stream onSoundStream;
    private readonly Stream offSoundStream;
    private bool lastState;
    private int animationFrame;

    internal CapsLockTrayContext()
    {
        onSoundStream = ReadEmbeddedSound("CapsLockTray.CapsLockOn.wav");
        offSoundStream = ReadEmbeddedSound("CapsLockTray.CapsLockOff.wav");
        onSound = new SoundPlayer(onSoundStream);
        offSound = new SoundPlayer(offSoundStream);
        onSound.Load();
        offSound.Load();

        lastState = Control.IsKeyLocked(Keys.CapsLock);
        tray = new NotifyIcon();
        tray.Text = lastState ? "Caps Lock is ON" : "Caps Lock is OFF";
        tray.Icon = CreateIcon(lastState, animationFrame);

        ContextMenuStrip menu = new ContextMenuStrip();
        stateItem = new ToolStripMenuItem(tray.Text);
        stateItem.Enabled = false;
        menu.Items.Add(stateItem);
        menu.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem exitItem = new ToolStripMenuItem("Exit");
        menu.Items.Add(exitItem);
        tray.ContextMenuStrip = menu;
        tray.Visible = true;

        exitItem.Click += delegate { Shutdown(menu); };

        poller = new System.Windows.Forms.Timer();
        poller.Interval = 200;
        poller.Tick += UpdateState;
        poller.Start();
    }

    private static Stream ReadEmbeddedSound(string resourceName)
    {
        Stream source = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
        if (source == null)
            throw new InvalidOperationException("Embedded sound not found: " + resourceName);

        MemoryStream copy = new MemoryStream();
        source.CopyTo(copy);
        source.Dispose();
        copy.Position = 0;
        return copy;
    }

    private void UpdateState(object sender, EventArgs e)
    {
        bool current = Control.IsKeyLocked(Keys.CapsLock);
        bool changed = current != lastState;
        animationFrame = (animationFrame + 1) % 8;

        if (changed)
        {
            lastState = current;
            if (current)
                onSound.Play();
            else
                offSound.Play();

            string label = current ? "Caps Lock is ON" : "Caps Lock is OFF";
            tray.Text = label;
            stateItem.Text = label;
        }

        if (current || changed)
        {
            Icon oldIcon = tray.Icon;
            tray.Icon = CreateIcon(current, animationFrame);
            if (oldIcon != null)
                oldIcon.Dispose();
        }
    }

    private void Shutdown(ContextMenuStrip menu)
    {
        poller.Stop();
        tray.Visible = false;
        tray.Dispose();
        poller.Dispose();
        menu.Dispose();
        onSound.Dispose();
        offSound.Dispose();
        onSoundStream.Dispose();
        offSoundStream.Dispose();
        ExitThread();
    }

    private static Icon CreateIcon(bool isOn, int frame)
    {
        using (Bitmap bitmap = new Bitmap(32, 32))
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.Transparent);

            Color background = isOn ? Color.FromArgb(25, 142, 86) : Color.FromArgb(78, 85, 96);
            using (SolidBrush backgroundBrush = new SolidBrush(background))
                graphics.FillEllipse(backgroundBrush, 1.0f, 1.0f, 30.0f, 30.0f);

            if (isOn)
            {
                float[] widths = { 0.65f, 1.15f, 1.75f, 2.35f, 2.35f, 1.75f, 1.15f, 0.65f };
                float pulse = widths[frame % widths.Length];
                int alpha = Math.Max(55, 210 - (int)((pulse - 0.65f) * 55));
                using (Pen ring = new Pen(Color.FromArgb(alpha, Color.White), pulse))
                    graphics.DrawEllipse(ring, 3.0f, 3.0f, 26.0f, 26.0f);
            }

            using (Font font = new Font("Segoe UI", 17.0f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush textBrush = new SolidBrush(Color.White))
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                graphics.DrawString("C", font, textBrush, new RectangleF(0.0f, 0.0f, 32.0f, 32.0f), format);
            }

            IntPtr handle = bitmap.GetHicon();
            try
            {
                return (Icon)Icon.FromHandle(handle).Clone();
            }
            finally
            {
                DestroyIcon(handle);
            }
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr handle);
}

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        bool createdNew;
        using (Mutex instance = new Mutex(true, "Local\\CapsLockTray-9A51E6F2", out createdNew))
        {
            if (!createdNew)
                return;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new CapsLockTrayContext());
            instance.ReleaseMutex();
        }
    }
}
