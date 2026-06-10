using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ArcadeCabinetUI.Models;

namespace ArcadeCabinetUI.Controls
{
    public sealed class ArcadeGameListControl : Control
    {
        private readonly List<GameInfo> games;
        private int selectedIndex;
        private int scrollOffset;
        private int rowHeight;
        private string headerText;

        public ArcadeGameListControl()
        {
            games = new List<GameInfo>();
            selectedIndex = -1;
            scrollOffset = 0;
            rowHeight = 52;
            headerText = "GAMES";

            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            BackColor = Color.FromArgb(12, 12, 20);
            Font = new Font("Tahoma", 11f, FontStyle.Regular);
            TabStop = true;
        }

        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return selectedIndex; }
            set { SetSelectedIndex(value, true); }
        }

        public GameInfo SelectedGame
        {
            get
            {
                if (selectedIndex < 0 || selectedIndex >= games.Count)
                {
                    return null;
                }
                return games[selectedIndex];
            }
        }

        public int GameCount
        {
            get { return games.Count; }
        }

        public void SetHeaderText(string text)
        {
            headerText = string.IsNullOrEmpty(text) ? "GAMES" : text;
            Invalidate();
        }

        public void SetGames(IList<GameInfo> items)
        {
            games.Clear();
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    games.Add(items[i]);
                }
            }

            if (games.Count == 0)
            {
                selectedIndex = -1;
                scrollOffset = 0;
            }
            else if (selectedIndex >= games.Count)
            {
                selectedIndex = games.Count - 1;
            }

            EnsureSelectedVisible();
            Invalidate();
            OnSelectedIndexChanged();
        }

        public void MoveSelection(int delta)
        {
            if (games.Count == 0)
            {
                return;
            }

            if (selectedIndex < 0)
            {
                SetSelectedIndex(0, true);
                return;
            }

            int next = selectedIndex + delta;
            if (next < 0)
            {
                next = 0;
            }
            if (next >= games.Count)
            {
                next = games.Count - 1;
            }

            SetSelectedIndex(next, true);
        }

        public void MovePage(int pageDelta)
        {
            if (games.Count == 0)
            {
                return;
            }

            int visibleRows = GetVisibleRowCount();
            MoveSelection(pageDelta * visibleRows);
        }

        public void MoveByLetter(int direction)
        {
            if (games.Count == 0 || selectedIndex < 0)
            {
                return;
            }

            char currentLetter = GetSortLetter(games[selectedIndex]);
            if (direction > 0)
            {
                for (int i = selectedIndex + 1; i < games.Count; i++)
                {
                    if (GetSortLetter(games[i]) > currentLetter)
                    {
                        SetSelectedIndex(i, true);
                        return;
                    }
                }

                SetSelectedIndex(games.Count - 1, true);
                return;
            }

            for (int i = selectedIndex - 1; i >= 0; i--)
            {
                if (GetSortLetter(games[i]) < currentLetter)
                {
                    SetSelectedIndex(i, true);
                    return;
                }
            }

            SetSelectedIndex(0, true);
        }

        public void MoveToFirst()
        {
            if (games.Count == 0)
            {
                return;
            }

            SetSelectedIndex(0, true);
        }

        public void MoveToLast()
        {
            if (games.Count == 0)
            {
                return;
            }

            SetSelectedIndex(games.Count - 1, true);
        }

        public char GetSelectedSortLetter()
        {
            GameInfo game = SelectedGame;
            if (game == null)
            {
                return '#';
            }

            return GetSortLetter(game);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle bounds = ClientRectangle;

            using (LinearGradientBrush background = CreateBackgroundBrush(bounds))
            {
                g.FillRectangle(background, bounds);
            }

            DrawHeader(g, bounds);

            if (games.Count == 0)
            {
                DrawEmptyMessage(g, bounds);
                return;
            }

            int listTop = 56;
            int listHeight = bounds.Height - listTop - 8;
            int visibleRows = GetVisibleRowCount(listHeight);

            ClampScroll(visibleRows);

            for (int i = 0; i < visibleRows; i++)
            {
                int gameIndex = scrollOffset + i;
                if (gameIndex >= games.Count)
                {
                    break;
                }

                Rectangle rowBounds = new Rectangle(
                    12,
                    listTop + (i * rowHeight),
                    bounds.Width - 24,
                    rowHeight - 6);

                DrawRow(g, games[gameIndex], rowBounds, gameIndex == selectedIndex);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (games.Count == 0)
            {
                return;
            }

            int delta = e.Delta > 0 ? -1 : 1;
            MoveSelection(delta);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            Focus();

            int index = HitTestRow(e.Y);
            if (index >= 0)
            {
                SetSelectedIndex(index, true);
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            OnLaunchRequested();
        }

        public event EventHandler LaunchRequested;

        private void OnLaunchRequested()
        {
            EventHandler handler = LaunchRequested;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void DrawHeader(Graphics g, Rectangle bounds)
        {
            using (Font headerFont = new Font("Tahoma", 13f, FontStyle.Bold))
            using (Brush headerBrush = new SolidBrush(Color.FromArgb(255, 210, 80)))
            {
                g.DrawString(headerText, headerFont, headerBrush, 16f, 14f);
            }

            using (Pen line = new Pen(Color.FromArgb(80, 255, 190, 60), 2f))
            {
                g.DrawLine(line, 16, 42, bounds.Width - 16, 42);
            }
        }

        private void DrawEmptyMessage(Graphics g, Rectangle bounds)
        {
            string message = "No games to show.";
            using (Font font = new Font("Tahoma", 12f, FontStyle.Italic))
            using (Brush brush = new SolidBrush(Color.FromArgb(160, 200, 200, 210)))
            {
                SizeF size = g.MeasureString(message, font);
                float x = (bounds.Width - size.Width) / 2f;
                float y = (bounds.Height - size.Height) / 2f;
                g.DrawString(message, font, brush, x, y);
            }
        }

        private void DrawRow(Graphics g, GameInfo game, Rectangle rowBounds, bool selected)
        {
            if (selected)
            {
                using (LinearGradientBrush selection = new LinearGradientBrush(
                    rowBounds,
                    Color.FromArgb(90, 255, 170, 40),
                    Color.FromArgb(30, 255, 170, 40),
                    LinearGradientMode.Horizontal))
                {
                    g.FillRectangle(selection, rowBounds);
                }

                using (Pen border = new Pen(Color.FromArgb(240, 255, 200, 80), 2f))
                {
                    g.DrawRectangle(border, rowBounds.X, rowBounds.Y, rowBounds.Width - 1, rowBounds.Height - 1);
                }

                using (Pen accent = new Pen(Color.FromArgb(255, 255, 210, 90), 4f))
                {
                    g.DrawLine(accent, rowBounds.Left, rowBounds.Top + 4, rowBounds.Left, rowBounds.Bottom - 4);
                }
            }
            else
            {
                using (SolidBrush rowBrush = new SolidBrush(Color.FromArgb(35, 255, 255, 255)))
                {
                    g.FillRectangle(rowBrush, rowBounds);
                }
            }

            Color titleColor = selected ? Color.White : Color.FromArgb(230, 230, 235);
            Color subtitleColor = selected ? Color.FromArgb(220, 255, 230, 160) : Color.FromArgb(150, 170, 180);

            using (Font titleFont = new Font("Tahoma", 12f, FontStyle.Bold))
            using (Font romFont = new Font("Tahoma", 9f, FontStyle.Regular))
            using (Brush titleBrush = new SolidBrush(titleColor))
            using (Brush romBrush = new SolidBrush(subtitleColor))
            {
                g.DrawString(
                    TruncateText(g, game.Description, titleFont, rowBounds.Width - 20),
                    titleFont,
                    titleBrush,
                    rowBounds.Left + 12,
                    rowBounds.Top + 8);

                g.DrawString(
                    game.Name,
                    romFont,
                    romBrush,
                    rowBounds.Left + 12,
                    rowBounds.Top + 28);
            }
        }

        private static string TruncateText(Graphics g, string text, Font font, int maxWidth)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            if (g.MeasureString(text, font).Width <= maxWidth)
            {
                return text;
            }

            string suffix = "...";
            for (int length = text.Length - 1; length > 0; length--)
            {
                string candidate = text.Substring(0, length) + suffix;
                if (g.MeasureString(candidate, font).Width <= maxWidth)
                {
                    return candidate;
                }
            }

            return suffix;
        }

        private static LinearGradientBrush CreateBackgroundBrush(Rectangle bounds)
        {
            return new LinearGradientBrush(
                bounds,
                Color.FromArgb(255, 10, 10, 18),
                Color.FromArgb(255, 20, 16, 32),
                LinearGradientMode.Vertical);
        }

        private int HitTestRow(int y)
        {
            int listTop = 56;
            if (y < listTop)
            {
                return -1;
            }

            int row = scrollOffset + ((y - listTop) / rowHeight);
            if (row < 0 || row >= games.Count)
            {
                return -1;
            }

            return row;
        }

        private void SetSelectedIndex(int index, bool ensureVisible)
        {
            if (games.Count == 0)
            {
                selectedIndex = -1;
                Invalidate();
                OnSelectedIndexChanged();
                return;
            }

            if (index < 0)
            {
                index = 0;
            }
            if (index >= games.Count)
            {
                index = games.Count - 1;
            }

            if (selectedIndex == index)
            {
                if (ensureVisible)
                {
                    EnsureSelectedVisible();
                }
                return;
            }

            selectedIndex = index;
            if (ensureVisible)
            {
                EnsureSelectedVisible();
            }

            Invalidate();
            OnSelectedIndexChanged();
        }

        private void EnsureSelectedVisible()
        {
            if (selectedIndex < 0 || games.Count == 0)
            {
                return;
            }

            int listTop = 56;
            int listHeight = ClientSize.Height - listTop - 8;
            int visibleRows = GetVisibleRowCount(listHeight);

            if (selectedIndex < scrollOffset)
            {
                scrollOffset = selectedIndex;
            }
            else if (selectedIndex >= scrollOffset + visibleRows)
            {
                scrollOffset = selectedIndex - visibleRows + 1;
            }

            ClampScroll(visibleRows);
        }

        private int GetVisibleRowCount()
        {
            int listTop = 56;
            int listHeight = ClientSize.Height - listTop - 8;
            return Math.Max(1, listHeight / rowHeight);
        }

        private int GetVisibleRowCount(int listHeight)
        {
            return Math.Max(1, listHeight / rowHeight);
        }

        private static char GetSortLetter(GameInfo game)
        {
            string text = game.Description;
            if (string.IsNullOrEmpty(text))
            {
                text = game.Name;
            }

            if (text.Length == 0)
            {
                return '#';
            }

            return char.ToUpperInvariant(text[0]);
        }

        private void ClampScroll(int visibleRows)
        {
            int maxScroll = Math.Max(0, games.Count - visibleRows);
            if (scrollOffset < 0)
            {
                scrollOffset = 0;
            }
            if (scrollOffset > maxScroll)
            {
                scrollOffset = maxScroll;
            }
        }

        private void OnSelectedIndexChanged()
        {
            EventHandler handler = SelectedIndexChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }
}
