
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace ProjectStudio;

public class ProjectInfo
{
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    public string Version { get; set; } = "1.0";
    public DateTime LastOpened { get; set; }
}

public static class ProjectManager
{
    private static readonly string AppFolder =
        System.IO.Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.ApplicationData),
            "ProjectStudio");

    private static readonly string RecentFile =
        System.IO.Path.Combine(AppFolder, "recent-projects.json");

    private static readonly string AllProjectsFile =
        System.IO.Path.Combine(AppFolder, "all-projects.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static ProjectInfo? LoadProject(string folder)
    {
        string file = System.IO.Path.Combine(folder, "project.json");

        if (!File.Exists(file))
            return null;

        try
        {
            using JsonDocument document =
                JsonDocument.Parse(File.ReadAllText(file));

            var root = document.RootElement;

            return new ProjectInfo
            {
                Name = root.GetProperty("name").GetString() ?? "",
                Path = folder,
                Version = root.TryGetProperty("version", out var version)
                    ? version.GetString() ?? "1.0"
                    : "1.0",
                LastOpened = DateTime.Now
            };
        }
        catch
        {
            return null;
        }
    }

    private static List<ProjectInfo> ReadProjects(string file)
    {
        try
        {
            if (!File.Exists(file))
                return new List<ProjectInfo>();

            return JsonSerializer.Deserialize<List<ProjectInfo>>(
                File.ReadAllText(file)) ?? new List<ProjectInfo>();
        }
        catch
        {
            return new List<ProjectInfo>();
        }
    }

    private static void SaveProjects(
        string file,
        List<ProjectInfo> projects)
    {
        Directory.CreateDirectory(AppFolder);

        File.WriteAllText(
            file,
            JsonSerializer.Serialize(projects, JsonOptions));
    }

    private static List<ProjectInfo> FilterValidProjects(
        List<ProjectInfo> projects)
    {
        return projects
            .Where(p =>
                !string.IsNullOrWhiteSpace(p.Path) &&
                Directory.Exists(p.Path) &&
                File.Exists(System.IO.Path.Combine(
                    p.Path, "project.json")))
            .GroupBy(
                p => p.Path,
                StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(p => p.LastOpened).First())
            .ToList();
    }

    public static List<ProjectInfo> GetRecentProjects()
    {
        return FilterValidProjects(ReadProjects(RecentFile))
            .OrderByDescending(p => p.LastOpened)
            .Take(20)
            .ToList();
    }

    public static List<ProjectInfo> GetAllProjects()
    {
        var allProjects = ReadProjects(AllProjectsFile);
        var recentProjects = ReadProjects(RecentFile);

        allProjects.AddRange(recentProjects);

        allProjects = FilterValidProjects(allProjects);

        try
        {
            SaveProjects(AllProjectsFile, allProjects);
        }
        catch
        {
            // Abaikan kesalahan penyimpanan daftar proyek.
        }

        return allProjects;
    }

    public static void AddRecentProject(ProjectInfo project)
    {
        try
        {
            Directory.CreateDirectory(AppFolder);

            project.LastOpened = DateTime.Now;

            var recentProjects = GetRecentProjects();

            recentProjects.RemoveAll(p =>
                string.Equals(
                    p.Path,
                    project.Path,
                    StringComparison.OrdinalIgnoreCase));

            recentProjects.Insert(0, project);

            SaveProjects(
                RecentFile,
                recentProjects.Take(20).ToList());

            var allProjects = ReadProjects(AllProjectsFile);

            allProjects.RemoveAll(p =>
                string.Equals(
                    p.Path,
                    project.Path,
                    StringComparison.OrdinalIgnoreCase));

            allProjects.Add(project);

            SaveProjects(
                AllProjectsFile,
                FilterValidProjects(allProjects));
        }
        catch
        {
            // Riwayat tidak boleh membuat aplikasi gagal dibuka.
        }
    }

    public static void RemoveProjectFromLists(string folder)
    {
        try
        {
            var recentProjects = ReadProjects(RecentFile);

            recentProjects.RemoveAll(p =>
                string.Equals(
                    p.Path,
                    folder,
                    StringComparison.OrdinalIgnoreCase));

            SaveProjects(RecentFile, recentProjects);

            var allProjects = ReadProjects(AllProjectsFile);

            allProjects.RemoveAll(p =>
                string.Equals(
                    p.Path,
                    folder,
                    StringComparison.OrdinalIgnoreCase));

            SaveProjects(AllProjectsFile, allProjects);
        }
        catch
        {
            // Abaikan kesalahan penghapusan dari daftar.
        }
    }
}
