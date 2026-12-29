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
    private readonly Image projectArtwork;
    private bool lastState;
    private int animationFrame;

    internal CapsLockTrayContext()
    {
        onSoundStream = ReadEmbeddedSound("CapsLockTray.CapsLockOn.wav");
        offSoundStream = ReadEmbeddedSound("CapsLockTray.CapsLockOff.wav");
        projectArtwork = ReadEmbeddedImage("CapsLockTray.ProjectIcon.png");
        onSound = new SoundPlayer(onSoundStream);
        offSound = new SoundPlayer(offSoundStream);
        onSound.Load();
        offSound.Load();

        lastState = Control.IsKeyLocked(Keys.CapsLock);
        tray = new NotifyIcon();
        tray.Text = lastState ? "Caps Lock is ON" : "Caps Lock is OFF";
        tray.Icon = CreateIcon(lastState, animationFrame, projectArtwork);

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

    private static Image ReadEmbeddedImage(string resourceName)
    {
        using (Stream source = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
        {
            if (source == null)
                throw new InvalidOperationException("Embedded image not found: " + resourceName);

            using (Image image = Image.FromStream(source))
                return new Bitmap(image);
        }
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
            tray.Icon = CreateIcon(current, animationFrame, projectArtwork);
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
        projectArtwork.Dispose();
        ExitThread();
    }

    private static Icon CreateIcon(bool isOn, int frame, Image artwork)
    {
        using (Bitmap bitmap = new Bitmap(32, 32))
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.DrawImage(artwork, new Rectangle(0, 0, 32, 32));

            if (isOn)
            {
                float[] widths = { 0.65f, 1.15f, 1.75f, 2.35f, 2.35f, 1.75f, 1.15f, 0.65f };
                float pulse = widths[frame % widths.Length];
                int alpha = Math.Max(55, 210 - (int)((pulse - 0.65f) * 55));
                using (Pen ring = new Pen(Color.FromArgb(alpha, Color.White), pulse))
                    graphics.DrawEllipse(ring, 18.0f, 10.4f, 6.8f, 4.6f);
            }

            Color indicator = isOn ? Color.FromArgb(43, 132, 43) : Color.FromArgb(116, 116, 116);
            using (SolidBrush indicatorBrush = new SolidBrush(indicator))
                graphics.FillEllipse(indicatorBrush, 19.2f, 11.4f, 4.3f, 2.8f);
            using (Pen indicatorOutline = new Pen(Color.FromArgb(190, 35, 35, 35), 0.65f))
                graphics.DrawEllipse(indicatorOutline, 19.2f, 11.4f, 4.3f, 2.8f);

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
