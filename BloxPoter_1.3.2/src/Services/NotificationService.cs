using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace BloxPoter.Services
{
    public static class NotificationService
    {
        private static NotifyIcon? _icon;

        public static void Initialize(string iconPath)
        {
            try
            {
                _icon = new NotifyIcon
                {
                    Icon = File.Exists(iconPath) ? new Icon(iconPath) : SystemIcons.Application,
                    Visible = true,
                    Text = "BloxPoter"
                };
            }
            catch
            {
                _icon = new NotifyIcon { Icon = SystemIcons.Application, Visible = true, Text = "BloxPoter" };
            }
        }

        public static void Show(string title, string message)
        {
            if (_icon == null) return;
            try
            {
                _icon.BalloonTipTitle = title;
                _icon.BalloonTipText = message;
                _icon.ShowBalloonTip(4000);
            }
            catch { }
        }

        public static void Shutdown()
        {
            if (_icon == null) return;
            _icon.Visible = false;
            _icon.Dispose();
            _icon = null;
        }
    }
}
