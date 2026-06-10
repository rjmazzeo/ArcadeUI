using System;

using System.Drawing;

using System.Windows.Forms;

using ArcadeCabinetUI.Models;



namespace ArcadeCabinetUI

{

    public sealed class ArtworkDisplayForm : Form

    {

        private readonly PictureBox pictureBox;

        private Image currentImage;



        public ArtworkDisplayForm(Screen screen, MonitorAssignment assignment)

        {

            Assignment = assignment;



            FormBorderStyle = FormBorderStyle.None;

            StartPosition = FormStartPosition.Manual;

            ShowInTaskbar = false;

            TopMost = true;

            BackColor = assignment.BackgroundColor;



            pictureBox = new PictureBox();

            pictureBox.Dock = DockStyle.Fill;

            pictureBox.SizeMode = PictureBoxSizeMode.StretchImage;

            pictureBox.BackColor = assignment.BackgroundColor;



            Controls.Add(pictureBox);



            ApplyScreenBounds(screen, assignment.FullScreen);

        }



        public MonitorAssignment Assignment { get; private set; }



        public void SetArtwork(Image image)

        {

            ReplaceImage(image);

        }



        public void ClearArtwork()

        {

            ReplaceImage(null);

        }



        protected override void Dispose(bool disposing)

        {

            if (disposing)

            {

                ReplaceImage(null);

            }

            base.Dispose(disposing);

        }



        private void ApplyScreenBounds(Screen screen, bool fullScreen)

        {

            Rectangle bounds = fullScreen ? screen.Bounds : screen.WorkingArea;

            Bounds = bounds;

            Location = bounds.Location;

            Size = bounds.Size;

        }



        private void ReplaceImage(Image image)

        {

            if (currentImage != null)

            {

                currentImage.Dispose();

                currentImage = null;

            }



            currentImage = image;

            pictureBox.Image = currentImage;

        }

    }

}


