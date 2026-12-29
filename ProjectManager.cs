using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Google.FlatBuffers;
using FlatProjectInfo = ProjectStudio.Data.ProjectInfo;
using FlatProjectEntry = ProjectStudio.Data.ProjectEntry;
using FlatProjectList = ProjectStudio.Data.ProjectList;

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
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ProjectStudio");

    private static readonly string RecentFile =
        System.IO.Path.Combine(AppFolder, "recent-projects.dat");

    private static readonly string AllProjectsFile =
        System.IO.Path.Combine(AppFolder, "all-projects.dat");

    private static readonly string LegacyRecentFile =
        System.IO.Path.Combine(AppFolder, "recent-projects.json");

    private static readonly string LegacyAllProjectsFile =
        System.IO.Path.Combine(AppFolder, "all-projects.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private static long ToUnixMs(DateTime value)
    {
        return new DateTimeOffset(value).ToUnixTimeMilliseconds();
    }

    private static DateTime FromUnixMs(long value)
    {
        if (value <= 0)
            return DateTime.MinValue;

        try
        {
            return DateTimeOffset.FromUnixTimeMilliseconds(value).LocalDateTime;
        }
        catch
        {
            return DateTime.MinValue;
        }
    }

    // Membuat metadata proyek baru dalam format FlatBuffers.
    public static void CreateProjectMetadata(
        string folder,
        string name,
        string version = "1.0")
    {
        Directory.CreateDirectory(folder);

        var now = DateTime.Now;
        var builder = new FlatBufferBuilder(1024);

        var nameOffset = builder.CreateString(name);
        var pathOffset = builder.CreateString(
            System.IO.Path.GetFullPath(folder));
        var versionOffset = builder.CreateString(version);

        var metadata = FlatProjectInfo.CreateProjectInfo(
            builder,
            nameOffset,
            pathOffset,
            versionOffset,
            ToUnixMs(now),
            ToUnixMs(now));

        FlatProjectInfo.FinishProjectInfoBuffer(builder, metadata);

        File.WriteAllBytes(
            System.IO.Path.Combine(folder, "project.dat"),
            builder.SizedByteArray());
    }

    private static ProjectInfo? ReadFlatMetadata(string file, string folder)
    {
        try
        {
            if (!File.Exists(file))
                return null;

            var buffer = new ByteBuffer(File.ReadAllBytes(file));

            if (!FlatProjectInfo.ProjectInfoBufferHasIdentifier(buffer))
                return null;

            var data = FlatProjectInfo.GetRootAsProjectInfo(buffer);

            if (string.IsNullOrWhiteSpace(data.Name))
                return null;

            return new ProjectInfo
            {
                Name = data.Name,
                Path = string.IsNullOrWhiteSpace(data.Path)
                    ? folder
                    : data.Path,
                Version = string.IsNullOrWhiteSpace(data.Version)
                    ? "1.0"
                    : data.Version,
                LastOpened = FromUnixMs(data.LastOpenedUnixMs)
            };
        }
        catch
        {
            return null;
        }
    }

    // Membaca project.dat terlebih dahulu, kemudian project.json lama.
    public static ProjectInfo? LoadProject(string folder)
    {
        string fullFolder;

        try
        {
            fullFolder = System.IO.Path.GetFullPath(folder);
        }
        catch
        {
            return null;
        }

        if (!Directory.Exists(fullFolder))
            return null;

        string flatFile =
            System.IO.Path.Combine(fullFolder, "project.dat");

        var flatProject = ReadFlatMetadata(flatFile, fullFolder);

        if (flatProject != null)
            return flatProject;

        string jsonFile =
            System.IO.Path.Combine(fullFolder, "project.json");

        if (!File.Exists(jsonFile))
            return null;

        try
        {
            using JsonDocument document =
                JsonDocument.Parse(File.ReadAllText(jsonFile));

            var root = document.RootElement;

            var project = new ProjectInfo
            {
                Name = root.GetProperty("name").GetString() ?? "",
                Path = fullFolder,
                Version = root.TryGetProperty("version", out var version)
                    ? version.GetString() ?? "1.0"
                    : "1.0",
                LastOpened = DateTime.Now
            };

            if (string.IsNullOrWhiteSpace(project.Name))
                return null;

            // Migrasi metadata JSON ke FlatBuffers.
            try
            {
                CreateProjectMetadata(
                    fullFolder,
                    project.Name,
                    project.Version);
            }
            catch
            {
                // JSON lama tetap dipertahankan jika migrasi gagal.
            }

            return project;
        }
        catch
        {
            return null;
        }
    }

    private static List<ProjectInfo> ReadLegacyProjects(string file)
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

    private static List<ProjectInfo> ReadProjects(
        string flatFile,
        string legacyFile)
    {
        try
        {
            if (File.Exists(flatFile))
            {
                var buffer = new ByteBuffer(File.ReadAllBytes(flatFile));

                if (FlatProjectList.ProjectListBufferHasIdentifier(buffer))
                {
                    var data = FlatProjectList.GetRootAsProjectList(buffer);
                    var result = new List<ProjectInfo>();

                    for (int i = 0; i < data.ProjectsLength; i++)
                    {
                        var entry = data.Projects(i);

                        if (!entry.HasValue)
                            continue;

                        var item = entry.Value;

                        result.Add(new ProjectInfo
                        {
                            Name = item.Name ?? "",
                            Path = item.Path ?? "",
                            Version = item.Version ?? "1.0",
                            LastOpened = FromUnixMs(item.LastOpenedUnixMs)
                        });
                    }

                    return result;
                }
            }
        }
        catch
        {
            // Jika file FlatBuffers rusak, coba baca JSON lama.
        }

        return ReadLegacyProjects(legacyFile);
    }

    private static void SaveProjects(
        string file,
        List<ProjectInfo> projects)
    {
        Directory.CreateDirectory(AppFolder);

        var builder = new FlatBufferBuilder(1024);

        var entries = new Offset<FlatProjectEntry>[projects.Count];

        for (int i = 0; i < projects.Count; i++)
        {
            var project = projects[i];

            var nameOffset = builder.CreateString(project.Name ?? "");
            var pathOffset = builder.CreateString(project.Path ?? "");
            var versionOffset = builder.CreateString(project.Version ?? "1.0");

            entries[i] = FlatProjectEntry.CreateProjectEntry(
                builder,
                nameOffset,
                pathOffset,
                versionOffset,
                ToUnixMs(project.LastOpened));
        }

        var vector = FlatProjectList.CreateProjectsVector(
            builder,
            entries);

        var list = FlatProjectList.CreateProjectList(
            builder,
            vector);

        FlatProjectList.FinishProjectListBuffer(builder, list);

        File.WriteAllBytes(file, builder.SizedByteArray());
    }

    private static List<ProjectInfo> FilterValidProjects(
        List<ProjectInfo> projects)
    {
        return projects
            .Where(p =>
                !string.IsNullOrWhiteSpace(p.Path) &&
                Directory.Exists(p.Path) &&
                (File.Exists(System.IO.Path.Combine(p.Path, "project.dat")) ||
                 File.Exists(System.IO.Path.Combine(p.Path, "project.json"))))
            .GroupBy(
                p => p.Path,
                StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(p => p.LastOpened).First())
            .ToList();
    }

    public static List<ProjectInfo> GetRecentProjects()
    {
        var projects = ReadProjects(RecentFile, LegacyRecentFile);

        var valid = FilterValidProjects(projects)
            .OrderByDescending(p => p.LastOpened)
            .Take(20)
            .ToList();

        try
        {
            SaveProjects(RecentFile, valid);
        }
        catch
        {
            // Jangan gagalkan aplikasi jika penyimpanan riwayat gagal.
        }

        return valid;
    }

    public static List<ProjectInfo> GetAllProjects()
    {
        var allProjects = ReadProjects(
            AllProjectsFile,
            LegacyAllProjectsFile);

        var recentProjects = ReadProjects(
            RecentFile,
            LegacyRecentFile);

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

            var allProjects = ReadProjects(
                AllProjectsFile,
                LegacyAllProjectsFile);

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
            var recentProjects = ReadProjects(
                RecentFile,
                LegacyRecentFile);

            recentProjects.RemoveAll(p =>
                string.Equals(
                    p.Path,
                    folder,
                    StringComparison.OrdinalIgnoreCase));

            SaveProjects(RecentFile, recentProjects);

            var allProjects = ReadProjects(
                AllProjectsFile,
                LegacyAllProjectsFile);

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
