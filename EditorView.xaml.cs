using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace ProjectStudio;

public partial class EditorView : UserControl
{
    private string projectPath = "";

    public event EventHandler? BackRequested;

    public EditorView()
    {
        InitializeComponent();
    }

    public void LoadProject(ProjectInfo project)
    {
        projectPath = project.Path;

        ProjectTitle.Text = project.Name + " - Project Studio";

        ProjectFiles.Items.Clear();

        var root = new TreeViewItem
        {
            Header = project.Name,
            IsExpanded = true,
            Tag = projectPath
        };

        AddDirectoryContents(root, projectPath);

        ProjectFiles.Items.Add(root);

        ConsoleOutput.Text =
            "Project berhasil dibuka: " + project.Name +
            Environment.NewLine +
            "Lokasi: " + projectPath;
    }

    private void AddDirectoryContents(
        TreeViewItem parent, string path)
    {
        try
        {
            foreach (string directory in
                     Directory.GetDirectories(path))
            {
                var item = new TreeViewItem
                {
                    Header = "📁 " + Path.GetFileName(directory),
                    Tag = directory
                };

                parent.Items.Add(item);

                AddDirectoryContents(item, directory);
            }

            foreach (string file in Directory.GetFiles(path))
            {
                parent.Items.Add(new TreeViewItem
                {
                    Header = "📄 " + Path.GetFileName(file),
                    Tag = file
                });
            }
        }
        catch (Exception ex)
        {
            ConsoleOutput.Text +=
                Environment.NewLine + "Error: " + ex.Message;
        }
    }

    private void BackButton_Click(
        object sender, RoutedEventArgs e)
    {
        BackRequested?.Invoke(this, EventArgs.Empty);
    }
}
