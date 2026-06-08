using System;
using System.Drawing;
using System.Windows.Forms;

namespace FileManager
{
    public partial class Form1 : Form
    {
        private int childCounter;
        private ToolStripStatusLabel statusLabel;

        public Form1()
        {
            InitializeComponent();
            BuildInterface();
            CreateExplorerWindow(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        }

        private void BuildInterface()
        {
            var menuStrip = new MenuStrip();
            var fileMenu = new ToolStripMenuItem("Файл");
            fileMenu.DropDownItems.AddRange(new ToolStripItem[]
            {
                new ToolStripMenuItem("Новое окно", null, (s, e) => CreateExplorerWindow()),
                new ToolStripMenuItem("Открыть папку...", null, (s, e) => OpenFolderWindow()),
                new ToolStripMenuItem("Закрыть активное", null, (s, e) => ActiveMdiChild?.Close()),
                new ToolStripSeparator(),
                new ToolStripMenuItem("Выход", null, (s, e) => Close())
            });

            var windowMenu = new ToolStripMenuItem("Окна");
            var windowListItem = new ToolStripMenuItem("Список окон");
            windowMenu.DropDownItems.AddRange(new ToolStripItem[]
            {
                new ToolStripMenuItem("Каскадом", null, (s, e) => LayoutMdi(MdiLayout.Cascade)),
                new ToolStripMenuItem("Мозаика вертикально", null, (s, e) => LayoutMdi(MdiLayout.TileVertical)),
                new ToolStripMenuItem("Мозаика горизонтально", null, (s, e) => LayoutMdi(MdiLayout.TileHorizontal)),
                new ToolStripMenuItem("Упорядочить значки", null, (s, e) => LayoutMdi(MdiLayout.ArrangeIcons)),
                new ToolStripSeparator(),
                new ToolStripMenuItem("Закрыть все", null, (s, e) => CloseAllChildren()),
                new ToolStripSeparator(),
                windowListItem
            });

            var helpMenu = new ToolStripMenuItem("Справка");
            helpMenu.DropDownItems.Add(new ToolStripMenuItem("О программе", null, ShowAbout));

            menuStrip.Items.AddRange(new ToolStripItem[] { fileMenu, windowMenu, helpMenu });
            menuStrip.MdiWindowListItem = windowListItem;
            MainMenuStrip = menuStrip;
            Controls.Add(menuStrip);

            var toolStrip = new ToolStrip { Location = new Point(0, menuStrip.Height) };
            toolStrip.Items.Add(new ToolStripButton("Новое окно", null, (s, e) => CreateExplorerWindow()));
            toolStrip.Items.Add(new ToolStripButton("Открыть папку", null, (s, e) => OpenFolderWindow()));
            toolStrip.Items.Add(new ToolStripButton("Каскад", null, (s, e) => LayoutMdi(MdiLayout.Cascade)));
            toolStrip.Items.Add(new ToolStripButton("Плитка", null, (s, e) => LayoutMdi(MdiLayout.TileVertical)));
            toolStrip.Items.Add(new ToolStripButton("Закрыть", null, (s, e) => ActiveMdiChild?.Close()));
            Controls.Add(toolStrip);

            var statusStrip = new StatusStrip();
            statusLabel = new ToolStripStatusLabel("Готово");
            statusStrip.Items.Add(statusLabel);
            Controls.Add(statusStrip);
        }

        private void CreateExplorerWindow(string initialPath = null)
        {
            childCounter++;

            var child = new ExplorerChildForm(initialPath)
            {
                MdiParent = this,
                Text = "Проводник " + childCounter
            };

            child.DirectoryChanged += (s, e) => statusLabel.Text = e;
            child.FormClosed += (s, e) =>
            {
                statusLabel.Text = MdiChildren.Length == 0
                    ? "Нет открытых дочерних окон"
                    : "Открыто окон: " + MdiChildren.Length;
            };

            child.Show();
            statusLabel.Text = "Открыто окон: " + MdiChildren.Length;
        }

        private void OpenFolderWindow()
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Выберите папку для нового дочернего окна";

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    CreateExplorerWindow(dialog.SelectedPath);
                }
            }
        }

        private void CloseAllChildren()
        {
            foreach (Form child in MdiChildren)
            {
                child.Close();
            }
        }

        private void ShowAbout(object sender, EventArgs e)
        {
            MessageBox.Show(
                "MDI FileManager\n\nГлавная форма является MDI-контейнером, а каждое окно проводника - дочерней формой.",
                "О программе",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }
}
