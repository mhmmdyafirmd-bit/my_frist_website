using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace ProjectStudio;

public partial class EditorView : UserControl
{
    private string projectPath = "";

    private Point lastMousePosition;
    private bool isDragging;

    private double cameraYaw = 35;
    private double cameraPitch = 30;
    private double cameraDistance = 12;

    private Point3D cameraTarget = new Point3D(0, 1, 0);

    private PerspectiveCamera camera = null!;

    public event EventHandler? BackRequested;

    public EditorView()
    {
        InitializeComponent();
        InitializeViewport();
    }

    private void InitializeViewport()
    {
        camera = new PerspectiveCamera
        {
            FieldOfView = 55,
            NearPlaneDistance = 0.1,
            FarPlaneDistance = 1000
        };

        SceneViewport.Camera = camera;

        var scene = new Model3DGroup();

        scene.Children.Add(new AmbientLight(Color.FromRgb(110, 110, 110)));
        scene.Children.Add(new DirectionalLight(
            Colors.White, new Vector3D(-1, -2, -1)));

        AddGrid(scene);
        AddCube(scene);

        SceneViewport.Children.Add(new ModelVisual3D
        {
            Content = scene
        });

        UpdateCamera();

        ConsoleOutput.Text =
            "Project Studio 3D Renderer initialized." +
            Environment.NewLine +
            "Default cube created." +
            Environment.NewLine +
            "Perspective camera ready." +
            Environment.NewLine +
            "Floor grid created.";
    }

    private void AddGrid(Model3DGroup scene)
    {
        var mesh = new MeshGeometry3D();

        for (int i = -10; i <= 10; i++)
        {
            double p = i;
            double w = 0.012;

            AddQuad(mesh,
                new Point3D(-10, -0.02, p - w),
                new Point3D(-10, -0.02, p + w),
                new Point3D(10, -0.02, p + w),
                new Point3D(10, -0.02, p - w));

            AddQuad(mesh,
                new Point3D(p - w, -0.02, -10),
                new Point3D(p - w, -0.02, 10),
                new Point3D(p + w, -0.02, 10),
                new Point3D(p + w, -0.02, -10));
        }

        var gridMaterial = CreateMaterial(Color.FromRgb(65, 72, 85));

        scene.Children.Add(new GeometryModel3D
        {
            Geometry = mesh,
            Material = gridMaterial,
            BackMaterial = gridMaterial
        });

        AddAxis(scene,
            new Point3D(-10, 0, 0),
            new Point3D(10, 0, 0),
            Color.FromRgb(210, 75, 75));

        AddAxis(scene,
            new Point3D(0, 0, -10),
            new Point3D(0, 0, 10),
            Color.FromRgb(75, 130, 220));
    }

    private void AddAxis(
        Model3DGroup scene,
        Point3D start,
        Point3D end,
        Color color)
    {
        var mesh = new MeshGeometry3D();

        if (start.X != end.X)
        {
            AddQuad(mesh,
                new Point3D(-10, 0, -0.025),
                new Point3D(-10, 0, 0.025),
                new Point3D(10, 0, 0.025),
                new Point3D(10, 0, -0.025));
        }
        else
        {
            AddQuad(mesh,
                new Point3D(-0.025, 0, -10),
                new Point3D(-0.025, 0, 10),
                new Point3D(0.025, 0, 10),
                new Point3D(0.025, 0, -10));
        }

        var material = CreateMaterial(color);

        scene.Children.Add(new GeometryModel3D
        {
            Geometry = mesh,
            Material = material,
            BackMaterial = material
        });
    }

    private void AddCube(Model3DGroup scene)
    {
        var mesh = new MeshGeometry3D();
        double s = 1;

        AddFace(mesh,
            new Point3D(-s, 0, s),
            new Point3D(s, 0, s),
            new Point3D(s, 2 * s, s),
            new Point3D(-s, 2 * s, s),
            new Vector3D(0, 0, 1));

        AddFace(mesh,
            new Point3D(s, 0, -s),
            new Point3D(-s, 0, -s),
            new Point3D(-s, 2 * s, -s),
            new Point3D(s, 2 * s, -s),
            new Vector3D(0, 0, -1));

        AddFace(mesh,
            new Point3D(-s, 0, -s),
            new Point3D(-s, 0, s),
            new Point3D(-s, 2 * s, s),
            new Point3D(-s, 2 * s, -s),
            new Vector3D(-1, 0, 0));

        AddFace(mesh,
            new Point3D(s, 0, s),
            new Point3D(s, 0, -s),
            new Point3D(s, 2 * s, -s),
            new Point3D(s, 2 * s, s),
            new Vector3D(1, 0, 0));

        AddFace(mesh,
            new Point3D(-s, 2 * s, s),
            new Point3D(s, 2 * s, s),
            new Point3D(s, 2 * s, -s),
            new Point3D(-s, 2 * s, -s),
            new Vector3D(0, 1, 0));

        AddFace(mesh,
            new Point3D(-s, 0, -s),
            new Point3D(s, 0, -s),
            new Point3D(s, 0, s),
            new Point3D(-s, 0, s),
            new Vector3D(0, -1, 0));

        var material = CreateMaterial(Color.FromRgb(75, 135, 210));

        scene.Children.Add(new GeometryModel3D
        {
            Geometry = mesh,
            Material = material,
            BackMaterial = material
        });
    }

    private void AddFace(
        MeshGeometry3D mesh,
        Point3D a, Point3D b, Point3D c, Point3D d,
        Vector3D normal)
    {
        int start = mesh.Positions.Count;

        mesh.Positions.Add(a);
        mesh.Positions.Add(b);
        mesh.Positions.Add(c);
        mesh.Positions.Add(d);

        for (int i = 0; i < 4; i++)
            mesh.Normals.Add(normal);

        mesh.TriangleIndices.Add(start);
        mesh.TriangleIndices.Add(start + 1);
        mesh.TriangleIndices.Add(start + 2);
        mesh.TriangleIndices.Add(start);
        mesh.TriangleIndices.Add(start + 2);
        mesh.TriangleIndices.Add(start + 3);
    }

    private void AddQuad(
        MeshGeometry3D mesh,
        Point3D a, Point3D b, Point3D c, Point3D d)
    {
        int start = mesh.Positions.Count;

        mesh.Positions.Add(a);
        mesh.Positions.Add(b);
        mesh.Positions.Add(c);
        mesh.Positions.Add(d);

        for (int i = 0; i < 4; i++)
            mesh.Normals.Add(new Vector3D(0, 1, 0));

        mesh.TriangleIndices.Add(start);
        mesh.TriangleIndices.Add(start + 1);
        mesh.TriangleIndices.Add(start + 2);
        mesh.TriangleIndices.Add(start);
        mesh.TriangleIndices.Add(start + 2);
        mesh.TriangleIndices.Add(start + 3);
    }

    private Material CreateMaterial(Color color)
    {
        return new DiffuseMaterial(new SolidColorBrush(color));
    }

    private void UpdateCamera()
    {
        double yaw = cameraYaw * Math.PI / 180;
        double pitch = cameraPitch * Math.PI / 180;

        double x = cameraDistance * Math.Cos(pitch) * Math.Sin(yaw);
        double y = cameraDistance * Math.Sin(pitch);
        double z = cameraDistance * Math.Cos(pitch) * Math.Cos(yaw);

        Point3D position = new Point3D(
            cameraTarget.X + x,
            cameraTarget.Y + y,
            cameraTarget.Z + z);

        Vector3D direction = cameraTarget - position;
        direction.Normalize();

        camera.Position = position;
        camera.LookDirection = direction;
        camera.UpDirection = new Vector3D(0, 1, 0);
    }

    private void Viewport_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left ||
            e.ChangedButton == MouseButton.Middle ||
            e.ChangedButton == MouseButton.Right)
        {
            lastMousePosition = e.GetPosition(SceneViewport);
            isDragging = true;
            SceneViewport.CaptureMouse();
        }
    }

    private void Viewport_MouseUp(object sender, MouseButtonEventArgs e)
    {
        isDragging = false;
        SceneViewport.ReleaseMouseCapture();
    }

    private void Viewport_MouseMove(object sender, MouseEventArgs e)
    {
        if (!isDragging)
            return;

        Point current = e.GetPosition(SceneViewport);

        double dx = current.X - lastMousePosition.X;
        double dy = current.Y - lastMousePosition.Y;

        lastMousePosition = current;

        if (Mouse.LeftButton == MouseButtonState.Pressed)
        {
            cameraYaw += dx * 0.5;
            cameraPitch = Math.Clamp(cameraPitch - dy * 0.5, 5, 85);
        }
        else if (Mouse.MiddleButton == MouseButtonState.Pressed ||
                 Mouse.RightButton == MouseButtonState.Pressed)
        {
            double scale = cameraDistance * 0.002;
            double yaw = cameraYaw * Math.PI / 180;
            double pitch = cameraPitch * Math.PI / 180;

            Vector3D right = new Vector3D(
                Math.Cos(yaw), 0, -Math.Sin(yaw));

            Vector3D up = new Vector3D(
                -Math.Sin(yaw) * Math.Sin(pitch),
                Math.Cos(pitch),
                -Math.Cos(yaw) * Math.Sin(pitch));

            cameraTarget += right * (-dx * scale);
            cameraTarget += up * (dy * scale);
        }

        UpdateCamera();
    }

    private void Viewport_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        cameraDistance *= e.Delta > 0 ? 0.85 : 1.15;
        cameraDistance = Math.Clamp(cameraDistance, 2, 100);
        UpdateCamera();
    }

    private void ResetCamera_Click(object sender, RoutedEventArgs e)
    {
        cameraYaw = 35;
        cameraPitch = 30;
        cameraDistance = 12;
        cameraTarget = new Point3D(0, 1, 0);
        UpdateCamera();
    }

    public void LoadProject(ProjectInfo project)
    {
        projectPath = project.Path;

        ProjectTitle.Text = project.Name + " - Project Studio 3D";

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
            "Project: " + project.Name +
            Environment.NewLine +
            "Location: " + projectPath +
            Environment.NewLine +
            "3D Viewport ready.";
    }

    private void AddDirectoryContents(TreeViewItem parent, string path)
    {
        try
        {
            foreach (string directory in Directory.GetDirectories(path))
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

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        BackRequested?.Invoke(this, EventArgs.Empty);
    }
}
