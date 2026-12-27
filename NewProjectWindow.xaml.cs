
using System;
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace ProjectStudio;

public partial class NewProjectWindow : Window
{
    public string? CreatedProjectPath { get; private set; }

    public NewProjectWindow()
    {
        InitializeComponent();

        LocationBox.Text = Environment.GetFolderPath(
            Environment.SpecialFolder.MyDocuments
        );
    }

    private void BrowseButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Pilih Lokasi Penyimpanan Proyek",
            Multiselect = false
        };

        if (dialog.ShowDialog() == true)
        {
            LocationBox.Text = dialog.FolderName;
        }
    }

    private void CreateButton_Click(object sender, RoutedEventArgs e)
    {
        string name = ProjectNameBox.Text.Trim();
        string location = LocationBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Masukkan nama proyek terlebih dahulu.");
            return;
        }

        if (string.IsNullOrWhiteSpace(location) ||
            !Directory.Exists(location))
        {
            MessageBox.Show("Lokasi penyimpanan tidak valid.");
            return;
        }

        foreach (char c in Path.GetInvalidFileNameChars())
        {
            if (name.Contains(c))
            {
                MessageBox.Show("Nama proyek mengandung karakter tidak valid.");
                return;
            }
        }

        string projectPath = Path.Combine(location, name);

        if (Directory.Exists(projectPath))
        {
            MessageBox.Show("Folder proyek tersebut sudah ada.");
            return;
        }

        try
        {
            Directory.CreateDirectory(projectPath);

            File.WriteAllText(
                Path.Combine(projectPath, "project.json"),
                "{\n" +
                "  \"name\": \"" + name.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\",\n" +
                "  \"version\": \"1.0\",\n" +
                "  \"created\": \"" + DateTime.Now.ToString("O") + "\"\n" +
                "}"
            );

            CreatedProjectPath = projectPath;

            MessageBox.Show(
                "Proyek berhasil dibuat!\n\n" + projectPath,
                "Project Studio"
            );

            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Gagal membuat proyek:\n" + ex.Message);
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
