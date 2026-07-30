using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace BloxPoter.Models
{
    public enum ActionKind
    {
        Key,
        MouseLeft,
        MouseRight
    }

    public class ActionItem : INotifyPropertyChanged
    {
        public string Name { get; set; } = "";
        public ActionKind Kind { get; set; }
        public char KeyChar { get; set; }
        public bool IsQuickKey { get; set; }

        private bool _enabled;
        public bool Enabled
        {
            get => _enabled;
            set { _enabled = value; OnChanged(); }
        }

        private double _interval = 2.0;
        public double Interval
        {
            get => _interval;
            set { _interval = value; OnChanged(); }
        }

        private double _jitter = 0.15;
        public double Jitter
        {
            get => _jitter;
            set { _jitter = value; OnChanged(); }
        }

        private int _count = 10;
        public int Count
        {
            get => _count;
            set { _count = value; OnChanged(); }
        }

        private int _pressed;
        public int Pressed
        {
            get => _pressed;
            set { _pressed = value; OnChanged(); }
        }

        private string _status = "idle";
        public string Status
        {
            get => _status;
            set { _status = value; OnChanged(); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
