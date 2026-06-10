namespace ArcadeCabinetUI.Models
{
    public sealed class GameInfo
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public bool HasRom { get; set; }
        public string CloneOf { get; set; }
        public string RomOf { get; set; }
        public bool IsBios { get; set; }
        public bool IsDevice { get; set; }
        public string DriverOverallStatus { get; set; }
        public string ControlStatus { get; set; }
        public string SoundStatus { get; set; }
        public string ColorStatus { get; set; }
        public string GraphicStatus { get; set; }

        public bool IsClone
        {
            get { return !string.IsNullOrEmpty(CloneOf); }
        }

        public bool IsParentSet
        {
            get
            {
                return !IsClone &&
                       string.IsNullOrEmpty(RomOf) &&
                       !IsBios &&
                       !IsDevice;
            }
        }

        public bool HasWorkingControls
        {
            get { return IsWorkingComponent(ControlStatus); }
        }

        public bool HasWorkingSound
        {
            get { return IsWorkingComponent(SoundStatus); }
        }

        public bool HasWorkingVideo
        {
            get
            {
                if (!IsWorkingComponent(ColorStatus))
                {
                    return false;
                }

                return IsWorkingComponent(GraphicStatus);
            }
        }

        public bool IsPlayableParentSet
        {
            get
            {
                return IsParentSet &&
                       IsWorkingComponent(DriverOverallStatus) &&
                       HasWorkingControls &&
                       HasWorkingSound &&
                       HasWorkingVideo;
            }
        }

        public string DisplayText
        {
            get { return Description + " (" + Name + ")"; }
        }

        public static bool IsWorkingStatus(string status)
        {
            if (string.IsNullOrEmpty(status))
            {
                return true;
            }

            string normalized = status.Trim().ToLowerInvariant();
            if (normalized == "good" || normalized == "imperfect")
            {
                return true;
            }

            if (normalized == "preliminary" || normalized == "unemulated")
            {
                return false;
            }

            return true;
        }

        private static bool IsWorkingComponent(string status)
        {
            return IsWorkingStatus(status);
        }
    }
}
