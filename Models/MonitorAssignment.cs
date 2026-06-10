using System.Drawing;

namespace ArcadeCabinetUI.Models
{
    public sealed class MonitorAssignment
    {
        public int ScreenIndex { get; set; }
        public ArtworkType ArtworkType { get; set; }
        public bool Enabled { get; set; }
        public bool FullScreen { get; set; }
        public Color BackgroundColor { get; set; }

        public MonitorAssignment()
        {
            Enabled = true;
            FullScreen = true;
            BackgroundColor = Color.Black;
            ArtworkType = ArtworkType.Marquee;
        }

        public string ScreenLabel
        {
            get { return "Monitor " + (ScreenIndex + 1); }
        }
    }
}
