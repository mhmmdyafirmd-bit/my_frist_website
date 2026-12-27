
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace ProjectStudio;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        RefreshRecentProjects();
        RefreshAllProjects();

        EditorWorkspace.BackRequested += (_, _) => ShowDashboard();
    }

    private void ShowDashboard()
    {
        EditorWorkspace.Visibility = Visibility.Collapsed;
        MainSidebar.Visibility = Visibility.Visible;
        MainContentScroll.Visibility = Visibility.Visible;

        DashboardPanel.Visibility = Visibility.Visible;
        AllProjectsView.Visibility = Visibility.Collapsed;

        RefreshRecentProjects();
    }

    private void ShowEditor(ProjectInfo project)
    {
        EditorWorkspace.LoadProject(project);

        DashboardPanel.Visibility = Visibility.Collapsed;
        AllProjectsView.Visibility = Visibility.Collapsed;

        MainSidebar.Visibility = Visibility.Collapsed;
        MainContentScroll.Visibility = Visibility.Collapsed;

        EditorWorkspace.Visibility = Visibility.Visible;
    }

    // BERANDA
    private void HomeButton_Click(
        object sender, RoutedEventArgs e)
    {
        ShowDashboard();
    }

    // PROYEK BARU
    private void NewProjectButton_Click(
        object sender, RoutedEventArgs e)
    {
        var window = new NewProjectWindow
        {
            Owner = this
        };

        if (window.ShowDialog() == true &&
            !string.IsNullOrWhiteSpace(window.CreatedProjectPath))
        {
            var project =
                ProjectManager.LoadProject(window.CreatedProjectPath);

            if (project != null)
            {
                ProjectManager.AddRecentProject(project);

                RefreshRecentProjects();
                RefreshAllProjects();

                ShowEditor(project);
            }
        }
    }

    // BUKA PROYEK
    private void OpenProjectButton_Click(
        object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Pilih Folder Proyek",
            Multiselect = false
        };

        if (dialog.ShowDialog() == true)
        {
            OpenProject(dialog.FolderName);
        }
    }

    // HALAMAN SEMUA PROYEK
    private void AllProjectsButton_Click(
        object sender, RoutedEventArgs e)
    {
        DashboardPanel.Visibility = Visibility.Collapsed;
        AllProjectsView.Visibility = Visibility.Visible;

        RefreshAllProjects();
    }

    // PENCARIAN
    private void SearchBox_TextChanged(
        object sender, TextChangedEventArgs e)
    {
        if (!IsInitialized)
            return;

        RefreshAllProjects();
    }

    // PENGURUTAN
    private void SortComboBox_SelectionChanged(
        object sender, SelectionChangedEventArgs e)
    {
        if (!IsInitialized)
            return;

        RefreshAllProjects();
    }

    // MUAT ULANG
    private void RefreshAllProjectsButton_Click(
        object sender, RoutedEventArgs e)
    {
        RefreshAllProjects();
    }

    // MEMBUKA PROYEK
    private void OpenProject(string folder)
    {
        var project = ProjectManager.LoadProject(folder);

        if (project == null)
        {
            MessageBox.Show(
                "Folder ini bukan proyek Project Studio yang valid.",
                "Gagal Membuka Proyek",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

        ProjectManager.AddRecentProject(project);

        RefreshRecentProjects();
        RefreshAllProjects();

        ShowEditor(project);
    }

    // MEMBUAT DAFTAR PROYEK
    private void PopulateProjectList(
        StackPanel panel,
        TextBlock emptyText,
        List<ProjectInfo> projects,
        bool allowRemove)
    {
        panel.Children.Clear();
        panel.Children.Add(emptyText);

        emptyText.Visibility =
            projects.Count == 0
                ? Visibility.Visible
                : Visibility.Collapsed;

        foreach (var project in projects)
        {
            var row = new Grid
            {
                Margin = new Thickness(0, 10, 0, 10)
            };

            row.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width = new GridLength(1, GridUnitType.Star)
                });

            row.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width = GridLength.Auto
                });

            // INFORMASI PROYEK
            var info = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center
            };

            info.Children.Add(new TextBlock
            {
                Text = project.Name,
                Foreground = Brushes.White,
                FontSize = 15,
                FontWeight = FontWeights.Bold
            });

            info.Children.Add(new TextBlock
            {
                Text = "Versi: " + project.Version +
                       "  |  Terakhir dibuka: " +
                       project.LastOpened.ToString("dd/MM/yyyy HH:mm"),
                Foreground = new SolidColorBrush(
                    Color.FromRgb(165, 170, 181)),
                FontSize = 11,
                Margin = new Thickness(0, 4, 0, 2)
            });

            info.Children.Add(new TextBlock
            {
                Text = project.Path,
                Foreground = new SolidColorBrush(
                    Color.FromRgb(130, 140, 155)),
                FontSize = 11,
                TextTrimming = TextTrimming.CharacterEllipsis
            });

            Grid.SetColumn(info, 0);
            row.Children.Add(info);

            // TOMBOL
            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            var openButton = new Button
            {
                Content = "Buka",
                Width = 75,
                Height = 32,
                Margin = new Thickness(5, 0, 0, 0),
                Background = new SolidColorBrush(
                    Color.FromRgb(57, 120, 213)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                Tag = project.Path
            };

            openButton.Click += (sender, args) =>
            {
                if (sender is Button button &&
                    button.Tag is string path)
                {
                    OpenProject(path);
                }
            };

            buttons.Children.Add(openButton);

            if (allowRemove)
            {
                var removeButton = new Button
                {
                    Content = "Hapus",
                    Width = 75,
                    Height = 32,
                    Margin = new Thickness(8, 0, 0, 0),
                    Background = new SolidColorBrush(
                        Color.FromRgb(155, 57, 65)),
                    Foreground = Brushes.White,
                    BorderThickness = new Thickness(0),
                    Tag = project.Path
                };

                removeButton.Click += RemoveProjectButton_Click;

                buttons.Children.Add(removeButton);
            }

            Grid.SetColumn(buttons, 1);
            row.Children.Add(buttons);

            panel.Children.Add(row);

            panel.Children.Add(new Border
            {
                Height = 1,
                Background = new SolidColorBrush(
                    Color.FromRgb(55, 60, 70))
            });
        }
    }

    // HAPUS PROYEK DARI DAFTAR
    private void RemoveProjectButton_Click(
        object sender, RoutedEventArgs e)
    {
        if (sender is not Button button ||
            button.Tag is not string path)
        {
            return;
        }

        var result = MessageBox.Show(
            "Hapus proyek ini dari daftar Project Studio?\n\n" +
            "Folder dan seluruh file proyek tidak akan dihapus.",
            "Konfirmasi",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
            return;

        ProjectManager.RemoveProjectFromLists(path);

        RefreshRecentProjects();
        RefreshAllProjects();

        MessageBox.Show(
            "Proyek berhasil dihapus dari daftar.",
            "Project Studio",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    // MUAT PROYEK TERAKHIR
    private void RefreshRecentProjects()
    {
        var projects = ProjectManager.GetRecentProjects();

        PopulateProjectList(
            RecentProjectsPanel,
            EmptyProjectsText,
            projects,
            false);
    }

    // MUAT SEMUA PROYEK, PENCARIAN DAN PENGURUTAN
    private void RefreshAllProjects()
    {
        var projects = ProjectManager.GetAllProjects();

        string search = SearchBox?.Text?.Trim() ?? "";

        if (!string.IsNullOrWhiteSpace(search))
        {
            projects = projects
                .Where(p =>
                    p.Name.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase) ||
                    p.Path.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (SortComboBox?.SelectedIndex == 0)
        {
            projects = projects
                .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        else
        {
            projects = projects
                .OrderByDescending(p => p.LastOpened)
                .ToList();
        }

        AllProjectsCountText.Text =
            projects.Count + " Proyek";

        EmptyAllProjectsText.Text =
            string.IsNullOrWhiteSpace(search)
                ? "Belum ada proyek."
                : "Proyek yang dicari tidak ditemukan.";

        PopulateProjectList(
            AllProjectsPanel,
            EmptyAllProjectsText,
            projects,
            true);
    }
}
