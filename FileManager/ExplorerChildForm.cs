using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace FileManager
{
    public class ExplorerChildForm : Form
    {
        private readonly TextBox pathTextBox;
        private readonly ListView fileListView;
        private readonly ToolStripStatusLabel itemCountLabel;
        private string currentPath;

        public event EventHandler<string> DirectoryChanged;

        public ExplorerChildForm(string initialPath = null)
        {
            currentPath = Directory.Exists(initialPath)
                ? initialPath
                : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

            Width = 760;
            Height = 460;

            var topPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 38,
                Padding = new Padding(8, 7, 8, 6)
            };

            var upButton = new Button
            {
                Text = "Вверх",
                Dock = DockStyle.Left,
                Width = 72
            };
            upButton.Click += (s, e) => GoUp();

            var browseButton = new Button
            {
                Text = "Обзор",
                Dock = DockStyle.Right,
                Width = 76
            };
            browseButton.Click += (s, e) => BrowseFolder();

            var refreshButton = new Button
            {
                Text = "Обновить",
                Dock = DockStyle.Right,
                Width = 92
            };
            refreshButton.Click += (s, e) => LoadDirectory(currentPath);

            pathTextBox = new TextBox
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(8, 0, 8, 0)
            };
            pathTextBox.KeyDown += PathTextBox_KeyDown;

            topPanel.Controls.Add(pathTextBox);
            topPanel.Controls.Add(refreshButton);
            topPanel.Controls.Add(browseButton);
            topPanel.Controls.Add(upButton);

            fileListView = new ListView
            {
                Dock = DockStyle.Fill,
                FullRowSelect = true,
                GridLines = true,
                HideSelection = false,
                MultiSelect = false,
                View = View.Details
            };
            fileListView.Columns.Add("Имя", 260);
            fileListView.Columns.Add("Тип", 110);
            fileListView.Columns.Add("Размер", 95, HorizontalAlignment.Right);
            fileListView.Columns.Add("Изменен", 145);
            fileListView.DoubleClick += FileListView_DoubleClick;

            var contextMenu = new ContextMenuStrip();
            contextMenu.Items.Add("Открыть", null, (s, e) => OpenSelectedItem());
            contextMenu.Items.Add("Копировать путь", null, (s, e) => CopySelectedPath());
            contextMenu.Items.Add(new ToolStripSeparator());
            contextMenu.Items.Add("Удалить", null, (s, e) => DeleteSelectedItem());
            fileListView.ContextMenuStrip = contextMenu;

            var statusStrip = new StatusStrip();
            itemCountLabel = new ToolStripStatusLabel();
            statusStrip.Items.Add(itemCountLabel);

            Controls.Add(fileListView);
            Controls.Add(topPanel);
            Controls.Add(statusStrip);

            LoadDirectory(currentPath);
        }

        private void LoadDirectory(string path)
        {
            if (!Directory.Exists(path))
            {
                MessageBox.Show("Папка не найдена.", "FileManager", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                currentPath = path;
                pathTextBox.Text = currentPath;
                fileListView.Items.Clear();

                foreach (var directory in Directory.GetDirectories(currentPath))
                {
                    var info = new DirectoryInfo(directory);
                    var item = new ListViewItem(info.Name);
                    item.SubItems.Add("Папка");
                    item.SubItems.Add("");
                    item.SubItems.Add(info.LastWriteTime.ToString("dd.MM.yyyy HH:mm"));
                    item.Tag = info.FullName;
                    item.Font = new Font(fileListView.Font, FontStyle.Bold);
                    fileListView.Items.Add(item);
                }

                foreach (var file in Directory.GetFiles(currentPath))
                {
                    var info = new FileInfo(file);
                    var item = new ListViewItem(info.Name);
                    item.SubItems.Add(string.IsNullOrWhiteSpace(info.Extension) ? "Файл" : info.Extension);
                    item.SubItems.Add(FormatSize(info.Length));
                    item.SubItems.Add(info.LastWriteTime.ToString("dd.MM.yyyy HH:mm"));
                    item.Tag = info.FullName;
                    fileListView.Items.Add(item);
                }

                itemCountLabel.Text = "Элементов: " + fileListView.Items.Count;
                DirectoryChanged?.Invoke(this, currentPath);
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("Нет доступа к выбранной папке.", "FileManager", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (IOException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка чтения папки", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PathTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter)
            {
                return;
            }

            e.SuppressKeyPress = true;
            LoadDirectory(pathTextBox.Text.Trim());
        }

        private void FileListView_DoubleClick(object sender, EventArgs e)
        {
            OpenSelectedItem();
        }

        private void OpenSelectedItem()
        {
            var path = GetSelectedPath();
            if (path == null)
            {
                return;
            }

            if (Directory.Exists(path))
            {
                LoadDirectory(path);
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Не удалось открыть файл", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CopySelectedPath()
        {
            var path = GetSelectedPath();
            if (path != null)
            {
                Clipboard.SetText(path);
            }
        }

        private void DeleteSelectedItem()
        {
            var path = GetSelectedPath();
            if (path == null)
            {
                return;
            }

            var name = Path.GetFileName(path);
            var result = MessageBox.Show(
                "Удалить \"" + name + "\"?",
                "Подтверждение",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes)
            {
                return;
            }

            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, true);
                }
                else if (File.Exists(path))
                {
                    File.Delete(path);
                }

                LoadDirectory(currentPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка удаления", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void GoUp()
        {
            var parent = Directory.GetParent(currentPath);
            if (parent != null)
            {
                LoadDirectory(parent.FullName);
            }
        }

        private void BrowseFolder()
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Выберите папку для дочернего окна";
                dialog.SelectedPath = currentPath;

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    LoadDirectory(dialog.SelectedPath);
                }
            }
        }

        private string GetSelectedPath()
        {
            if (fileListView.SelectedItems.Count == 0)
            {
                return null;
            }

            return fileListView.SelectedItems[0].Tag as string;
        }

        private static string FormatSize(long bytes)
        {
            string[] units = { "Б", "КБ", "МБ", "ГБ" };
            double value = bytes;
            var unitIndex = 0;

            while (value >= 1024 && unitIndex < units.Length - 1)
            {
                value /= 1024;
                unitIndex++;
            }

            return value.ToString(unitIndex == 0 ? "0" : "0.0") + " " + units[unitIndex];
        }
    }
}
