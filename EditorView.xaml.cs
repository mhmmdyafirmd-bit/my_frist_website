using System;
using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using Microsoft.Win32;
using ProjectStudio.Engine.Scene;
using ProjectStudio.Engine.Assets;
using ProjectStudio.Engine.Rendering;

namespace ProjectStudio;

public partial class EditorView : UserControl
{
    private string projectPath = "";

    private Model3DGroup? editorScene;
    private string transformMode = "Move";

    private Point lastMousePosition;
    private Point mouseDownPosition;
    private bool isDragging;

    private double cameraYaw = 35;
    private double cameraPitch = 30;
    private double cameraDistance = 12;

    private Point3D cameraTarget = new Point3D(0, 1, 0);

    private PerspectiveCamera camera = null!;

    private readonly ProjectStudio.Engine.Scene.Scene engineScene = new();
    private readonly SceneRenderer sceneRenderer = new();
    private readonly System.Collections.Generic.Dictionary<Guid, GeometryModel3D> renderedModels = new();
    private GameObject? cubeGameObject;
    private GameObject? cameraGameObject;
    private GameObject? directionalLightGameObject;

    private GeometryModel3D? cubeModel;
    private Material cubeMaterial = null!;
    private Material selectedCubeMaterial = null!;

    private Guid? selectedGameObjectId;

    private bool isUpdatingMaterialInspector;
    private bool isMaterialInspectorReady;

    private readonly System.Collections.Generic.Dictionary<
        Guid,
        (System.Numerics.Vector4 BaseColor, float Metallic, float Roughness)>
        originalMaterials = new();

    // Move Gizmo
    private Point3D cubePosition = new Point3D(0, 1, 0);
    private TranslateTransform3D cubeTranslation = new TranslateTransform3D();

    private GeometryModel3D? gizmoX;
    private GeometryModel3D? gizmoY;
    private GeometryModel3D? gizmoZ;

    private bool isGizmoDragging;
    private char activeGizmoAxis;
    private Point gizmoStartMouse;
    private Point3D gizmoStartPosition;

    // Rotate Gizmo
    private AxisAngleRotation3D cubeRotation =
        new AxisAngleRotation3D(new Vector3D(0, 1, 0), 0);

    private RotateTransform3D cubeRotationTransform =
        new RotateTransform3D(
            new AxisAngleRotation3D(new Vector3D(0, 1, 0), 0),
            new Point3D(0, 1, 0));

    private Transform3DGroup cubeTransform = new Transform3DGroup();

    private AxisAngleRotation3D rotationXTransform =
        new AxisAngleRotation3D(new Vector3D(1, 0, 0), 0);

    private AxisAngleRotation3D rotationZTransform =
        new AxisAngleRotation3D(new Vector3D(0, 0, 1), 0);

    private bool isRotateDragging;
    private char activeRotateAxis;
    private Point rotateStartMouse;
    private double rotateStartAngle;

    private GeometryModel3D? rotateX;
    private GeometryModel3D? rotateY;
    private GeometryModel3D? rotateZ;

    private double rotationX;
    private double rotationY;
    private double rotationZ;

    // Scale Gizmo
    private ScaleTransform3D cubeScaleTransform =
        new ScaleTransform3D(1, 1, 1, 0, 1, 0);

    private GeometryModel3D? scaleX;
    private GeometryModel3D? scaleY;
    private GeometryModel3D? scaleZ;

    private bool isScaleDragging;
    private char activeScaleAxis;
    private Point scaleStartMouse;
    private double scaleStartValue;
    private double scaleStartX;
    private double scaleStartY;
    private double scaleStartZ;

    private double scaleXValue = 1;
    private double scaleYValue = 1;
    private double scaleZValue = 1;

    public event EventHandler? BackRequested;

    public EditorView()
    {
        InitializeComponent();
        isMaterialInspectorReady = true;
        InitializeViewport();
        InitializeSceneHierarchy();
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
        editorScene = scene;

        scene.Children.Add(
            new AmbientLight(Color.FromRgb(110, 110, 110)));

        scene.Children.Add(
            new DirectionalLight(
                Colors.White,
                new Vector3D(-1, -2, -1)));

        AddGrid(scene);

        cameraGameObject = engineScene.CreateGameObject("Camera");
        directionalLightGameObject =
            engineScene.CreateGameObject("Directional Light");

        cubeGameObject = engineScene.CreateGameObject("Cube");
        cubeGameObject.Transform.Position =
            new System.Numerics.Vector3(0, 1, 0);

        AddCube(scene);

        SceneViewport.Children.Add(new ModelVisual3D
        {
            Content = scene
        });

        UpdateCamera();

        ConsoleOutput.Text =
            "Project Studio 3D Renderer initialized." +
            Environment.NewLine +
            "Cube created." +
            Environment.NewLine +
            "Scene hierarchy initialized." +
            Environment.NewLine +
            "Object selection ready.";
    }

    private void RefreshRenderedObjects()
    {
        if (editorScene == null)
            return;

        foreach (var model in renderedModels.Values)
            editorScene.Children.Remove(model);

        renderedModels.Clear();

        foreach (var gameObject in engineScene.GetAllGameObjects())
        {
            var model = sceneRenderer.CreateModel(gameObject);

            if (model == null)
                continue;

            editorScene.Children.Add(model);
            renderedModels[gameObject.Id] = model;
        }
    }

    private void InitializeSceneHierarchy()
    {
        SceneHierarchy.Items.Clear();

        var root = new TreeViewItem
        {
            Header = engineScene.Name,
            IsExpanded = true
        };

        foreach (var gameObject in engineScene.RootObjects)
        {
            root.Items.Add(CreateHierarchyItem(gameObject));
        }

        root.IsSelected = true;
        SceneHierarchy.Items.Add(root);

        SelectObject(cubeGameObject!);
    }

    private void ImportGLB_Click(
        object sender,
        RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Import Blender GLB Model",
            Filter = "GLB Model (*.glb)|*.glb",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(Window.GetWindow(this)) != true)
            return;

        try
        {
            var importedRoot = GLBImporter.Import(
                dialog.FileName,
                engineScene);

            selectedGameObjectId = importedRoot.Id;

            RefreshRenderedObjects();
            RefreshSceneHierarchy();

            ConsoleOutput.Text =
                "GLB berhasil diimpor: " + dialog.FileName +
                Environment.NewLine +
                "Root: " + importedRoot.Name;
        }
        catch (Exception ex)
        {
            ConsoleOutput.Text =
                "Gagal mengimpor GLB:" +
                Environment.NewLine +
                ex.Message;

            MessageBox.Show(
                Window.GetWindow(this),
                ex.Message,
                "Import GLB Gagal",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void CreateGameObject_Click(
        object sender,
        RoutedEventArgs e)
    {
        int count = engineScene.GetAllGameObjects().Count() + 1;

        var gameObject = engineScene.CreateGameObject(
            "GameObject " + count);

        gameObject.Transform.Position =
            new System.Numerics.Vector3(count * 2, 1, 0);

        gameObject.AddComponent<MeshFilter>().Mesh =
            PrimitiveMesh.CreateCube();

        gameObject.AddComponent<MeshRenderer>();

        selectedGameObjectId = gameObject.Id;

        RefreshRenderedObjects();
        RefreshSceneHierarchy();

        ConsoleOutput.Text =
            gameObject.Name + " berhasil dibuat.";
    }

    private void DeleteGameObject_Click(
        object sender,
        RoutedEventArgs e)
    {
        var gameObject = GetSelectedGameObject();

        if (gameObject == null)
        {
            ConsoleOutput.Text = "Pilih GameObject yang ingin dihapus.";
            return;
        }

        if (gameObject.Id == cubeGameObject?.Id ||
            gameObject.Id == cameraGameObject?.Id ||
            gameObject.Id == directionalLightGameObject?.Id)
        {
            ConsoleOutput.Text =
                "Objek bawaan Scene tidak dapat dihapus.";
            return;
        }

        string deletedName = gameObject.Name;

        if (!engineScene.RemoveGameObject(gameObject))
        {
            ConsoleOutput.Text = "Gagal menghapus GameObject.";
            return;
        }

        RefreshRenderedObjects();

        selectedGameObjectId = cubeGameObject?.Id;

        RefreshSceneHierarchy();

        ConsoleOutput.Text =
            deletedName + " berhasil dihapus.";
    }

    private void RefreshSceneHierarchy()
    {
        SceneHierarchy.Items.Clear();

        var root = new TreeViewItem
        {
            Header = engineScene.Name,
            IsExpanded = true
        };

        foreach (var gameObject in engineScene.RootObjects)
        {
            root.Items.Add(CreateHierarchyItem(gameObject));
        }

        SceneHierarchy.Items.Add(root);

        var selectedGameObject = GetSelectedGameObject();

        if (selectedGameObject != null)
        {
            SelectObject(selectedGameObject);

            foreach (TreeViewItem item in root.Items)
            {
                if (SelectHierarchyItem(item, selectedGameObject))
                    break;
            }
        }
    }

    private bool SelectHierarchyItem(
        TreeViewItem item,
        GameObject gameObject)
    {
        if (ReferenceEquals(item.Tag, gameObject))
        {
            item.IsSelected = true;
            item.BringIntoView();
            return true;
        }

        foreach (TreeViewItem child in item.Items)
        {
            if (SelectHierarchyItem(child, gameObject))
                return true;
        }

        return false;
    }

    private TreeViewItem CreateHierarchyItem(GameObject gameObject)
    {
        var item = new TreeViewItem
        {
            Header = gameObject.Name,
            Tag = gameObject,
            IsExpanded = true
        };

        foreach (var child in gameObject.Children)
        {
            item.Items.Add(CreateHierarchyItem(child));
        }

        return item;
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

        var material = CreateMaterial(
            Color.FromRgb(65, 72, 85));

        scene.Children.Add(new GeometryModel3D
        {
            Geometry = mesh,
            Material = material,
            BackMaterial = material
        });

        AddAxis(scene, true, Color.FromRgb(210, 75, 75));
        AddAxis(scene, false, Color.FromRgb(75, 130, 220));
    }

    private void AddAxis(
        Model3DGroup scene,
        bool xAxis,
        Color color)
    {
        var mesh = new MeshGeometry3D();

        if (xAxis)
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

        cubeMaterial = CreateMaterial(
            Color.FromRgb(75, 135, 210));

        selectedCubeMaterial = CreateMaterial(
            Color.FromRgb(120, 180, 255));

        cubeModel = new GeometryModel3D
        {
            Geometry = mesh,
            Material = cubeMaterial,
            BackMaterial = cubeMaterial,
            Transform = cubeTransform
        };

        cubeRotationTransform.Rotation = cubeRotation;

        cubeTransform.Children.Add(cubeScaleTransform);

        cubeTransform.Children.Add(
            new RotateTransform3D(rotationXTransform, new Point3D(0, 1, 0)));

        cubeTransform.Children.Add(cubeRotationTransform);

        cubeTransform.Children.Add(
            new RotateTransform3D(rotationZTransform, new Point3D(0, 1, 0)));

        cubeTransform.Children.Add(cubeTranslation);

        scene.Children.Add(cubeModel);

        AddMoveGizmo(scene);
        AddRotateGizmo(scene);
        AddScaleGizmo(scene);
        SetTransformMode("Move");
    }

    private void SetTransformMode(string mode)
    {
        if (editorScene == null)
            return;

        transformMode = mode;

        if (gizmoX != null) editorScene.Children.Remove(gizmoX);
        if (gizmoY != null) editorScene.Children.Remove(gizmoY);
        if (gizmoZ != null) editorScene.Children.Remove(gizmoZ);

        if (rotateX != null) editorScene.Children.Remove(rotateX);
        if (rotateY != null) editorScene.Children.Remove(rotateY);
        if (rotateZ != null) editorScene.Children.Remove(rotateZ);

        if (scaleX != null) editorScene.Children.Remove(scaleX);
        if (scaleY != null) editorScene.Children.Remove(scaleY);
        if (scaleZ != null) editorScene.Children.Remove(scaleZ);

        if (mode == "Move")
        {
            if (gizmoX != null) editorScene.Children.Add(gizmoX);
            if (gizmoY != null) editorScene.Children.Add(gizmoY);
            if (gizmoZ != null) editorScene.Children.Add(gizmoZ);
        }
        else if (mode == "Rotate")
        {
            if (rotateX != null) editorScene.Children.Add(rotateX);
            if (rotateY != null) editorScene.Children.Add(rotateY);
            if (rotateZ != null) editorScene.Children.Add(rotateZ);
        }
        else if (mode == "Scale")
        {
            if (scaleX != null) editorScene.Children.Add(scaleX);
            if (scaleY != null) editorScene.Children.Add(scaleY);
            if (scaleZ != null) editorScene.Children.Add(scaleZ);
        }

        ConsoleOutput.Text = "Transform Tool: " + mode;
    }

    private void MoveTool_Click(object sender, RoutedEventArgs e)
    {
        SetTransformMode("Move");
    }

    private void RotateTool_Click(object sender, RoutedEventArgs e)
    {
        SetTransformMode("Rotate");
    }

    private void ScaleTool_Click(object sender, RoutedEventArgs e)
    {
        SetTransformMode("Scale");
    }

    private void EditorView_PreviewKeyDown(
        object sender,
        KeyEventArgs e)
    {
        if (e.Key == Key.W)
        {
            SetTransformMode("Move");
            e.Handled = true;
        }
        else if (e.Key == Key.E)
        {
            SetTransformMode("Rotate");
            e.Handled = true;
        }
        else if (e.Key == Key.R)
        {
            SetTransformMode("Scale");
            e.Handled = true;
        }
    }

    private void AddMoveGizmo(Model3DGroup scene)
    {
        gizmoX = CreateGizmoAxis(
            new Point3D(0, 1, 0),
            new Point3D(2.2, 1, 0),
            Colors.Red);

        gizmoY = CreateGizmoAxis(
            new Point3D(0, 1, 0),
            new Point3D(0, 3.2, 0),
            Colors.LimeGreen);

        gizmoZ = CreateGizmoAxis(
            new Point3D(0, 1, 0),
            new Point3D(0, 1, 2.2),
            Colors.DodgerBlue);

        scene.Children.Add(gizmoX);
        scene.Children.Add(gizmoY);
        scene.Children.Add(gizmoZ);
    }

    private GeometryModel3D CreateGizmoAxis(
        Point3D start,
        Point3D end,
        Color color)
    {
        var mesh = new MeshGeometry3D();

        Vector3D direction = end - start;
        direction.Normalize();

        Vector3D side = Vector3D.CrossProduct(
            direction, new Vector3D(0, 0, 1));

        if (side.Length < 0.001)
            side = Vector3D.CrossProduct(
                direction, new Vector3D(1, 0, 0));

        side.Normalize();
        side *= 0.045;

        AddQuad(mesh,
            start - side,
            start + side,
            end + side,
            end - side);

        // 3D arrow head
        Vector3D sideUnit = side;
        sideUnit.Normalize();
        sideUnit *= 0.14;

        Vector3D secondSide =
            Vector3D.CrossProduct(direction, sideUnit);
        secondSide.Normalize();
        secondSide *= 0.14;

        Point3D baseCenter = end - direction * 0.30;

        Point3D p1 = baseCenter + sideUnit;
        Point3D p2 = baseCenter - sideUnit;
        Point3D p3 = baseCenter + secondSide;
        Point3D p4 = baseCenter - secondSide;

        AddTriangle(mesh, end, p1, p3);
        AddTriangle(mesh, end, p3, p2);
        AddTriangle(mesh, end, p2, p4);
        AddTriangle(mesh, end, p4, p1);

        Material material = CreateMaterial(color);

        return new GeometryModel3D
        {
            Geometry = mesh,
            Material = material,
            BackMaterial = material
        };
    }

    private void AddTriangle(
        MeshGeometry3D mesh,
        Point3D a,
        Point3D b,
        Point3D c)
    {
        int start = mesh.Positions.Count;

        mesh.Positions.Add(a);
        mesh.Positions.Add(b);
        mesh.Positions.Add(c);

        Vector3D normal = Vector3D.CrossProduct(b - a, c - a);
        normal.Normalize();

        mesh.Normals.Add(normal);
        mesh.Normals.Add(normal);
        mesh.Normals.Add(normal);

        mesh.TriangleIndices.Add(start);
        mesh.TriangleIndices.Add(start + 1);
        mesh.TriangleIndices.Add(start + 2);
    }

    // Scale Gizmo
    private void AddScaleGizmo(Model3DGroup scene)
    {
        scaleX = CreateGizmoAxis(
            new Point3D(0, 1, 0),
            new Point3D(2.0, 1, 0),
            Colors.Red);

        scaleY = CreateGizmoAxis(
            new Point3D(0, 1, 0),
            new Point3D(0, 3.0, 0),
            Colors.LimeGreen);

        scaleZ = CreateGizmoAxis(
            new Point3D(0, 1, 0),
            new Point3D(0, 1, 2.0),
            Colors.DodgerBlue);

        scaleX.Transform = cubeTranslation;
        scaleY.Transform = cubeTranslation;
        scaleZ.Transform = cubeTranslation;

        scene.Children.Add(scaleX);
        scene.Children.Add(scaleY);
        scene.Children.Add(scaleZ);
    }

    // Rotate Gizmo
    private void AddRotateGizmo(Model3DGroup scene)
    {
        rotateX = CreateRotateRing(
            new Vector3D(1, 0, 0), Colors.Red);

        rotateY = CreateRotateRing(
            new Vector3D(0, 1, 0), Colors.LimeGreen);

        rotateZ = CreateRotateRing(
            new Vector3D(0, 0, 1), Colors.DodgerBlue);

        scene.Children.Add(rotateX);
        scene.Children.Add(rotateY);
        scene.Children.Add(rotateZ);
    }

    private GeometryModel3D CreateRotateRing(
        Vector3D normal,
        Color color)
    {
        normal.Normalize();

        Vector3D u = Vector3D.CrossProduct(
            normal, new Vector3D(0, 0, 1));

        if (u.Length < 0.001)
            u = Vector3D.CrossProduct(
                normal, new Vector3D(1, 0, 0));

        u.Normalize();

        Vector3D v = Vector3D.CrossProduct(normal, u);
        v.Normalize();

        var mesh = new MeshGeometry3D();

        const int segments = 64;
        const int sides = 6;

        const double radius = 1.48;
        const double thickness = 0.025;

        Point3D center = new Point3D(0, 1, 0);

        for (int i = 0; i < segments; i++)
        {
            double a1 = 2 * Math.PI * i / segments;
            double a2 = 2 * Math.PI * (i + 1) / segments;

            for (int j = 0; j < sides; j++)
            {
                double b1 = 2 * Math.PI * j / sides;
                double b2 = 2 * Math.PI * (j + 1) / sides;

                Point3D P(double a, double b)
                {
                    Vector3D radial =
                        u * Math.Cos(a) + v * Math.Sin(a);

                    Vector3D tube =
                        radial * (radius + thickness * Math.Cos(b)) +
                        normal * (thickness * Math.Sin(b));

                    return center + tube;
                }

                Point3D p1 = P(a1, b1);
                Point3D p2 = P(a2, b1);
                Point3D p3 = P(a2, b2);
                Point3D p4 = P(a1, b2);

                AddTriangle(mesh, p1, p2, p3);
                AddTriangle(mesh, p1, p3, p4);
            }
        }

        Material material = CreateMaterial(color);

        return new GeometryModel3D
        {
            Geometry = mesh,
            Material = material,
            BackMaterial = material,
            Transform = cubeTranslation
        };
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

    private GameObject? GetSelectedGameObject()
    {
        if (selectedGameObjectId == null)
            return null;

        return engineScene.FindById(selectedGameObjectId.Value);
    }

    private void UpdateInspectorTransformInputs()
    {
        var gameObject = GetSelectedGameObject();
        bool enabled = gameObject != null;

        PositionXInput.IsEnabled = enabled;
        PositionYInput.IsEnabled = enabled;
        PositionZInput.IsEnabled = enabled;

        RotationXInput.IsEnabled = enabled;
        RotationYInput.IsEnabled = enabled;
        RotationZInput.IsEnabled = enabled;

        ScaleXInput.IsEnabled = enabled;
        ScaleYInput.IsEnabled = enabled;
        ScaleZInput.IsEnabled = enabled;

        if (gameObject == null)
            return;

        var position = gameObject.Transform.Position;
        var rotation = gameObject.Transform.RotationEuler;
        var scale = gameObject.Transform.Scale;

        PositionXInput.Text = position.X.ToString("0.##", CultureInfo.InvariantCulture);
        PositionYInput.Text = position.Y.ToString("0.##", CultureInfo.InvariantCulture);
        PositionZInput.Text = position.Z.ToString("0.##", CultureInfo.InvariantCulture);

        RotationXInput.Text = rotation.X.ToString("0.##", CultureInfo.InvariantCulture);
        RotationYInput.Text = rotation.Y.ToString("0.##", CultureInfo.InvariantCulture);
        RotationZInput.Text = rotation.Z.ToString("0.##", CultureInfo.InvariantCulture);

        ScaleXInput.Text = scale.X.ToString("0.##", CultureInfo.InvariantCulture);
        ScaleYInput.Text = scale.Y.ToString("0.##", CultureInfo.InvariantCulture);
        ScaleZInput.Text = scale.Z.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private void SyncCubeGameObjectTransform()
    {
        if (cubeGameObject == null)
            return;

        cubeGameObject.Transform.Position = new System.Numerics.Vector3(
            (float)cubePosition.X,
            (float)cubePosition.Y,
            (float)cubePosition.Z);

        cubeGameObject.Transform.SetRotationEuler(
            new System.Numerics.Vector3(
                (float)rotationX,
                (float)rotationY,
                (float)rotationZ));

        cubeGameObject.Transform.Scale = new System.Numerics.Vector3(
            (float)scaleXValue,
            (float)scaleYValue,
            (float)scaleZValue);
    }

    private void ApplyInspectorTransformInputs()
    {
        var selectedGameObject = GetSelectedGameObject();

        if (selectedGameObject == null)
        {
            UpdateInspectorTransformInputs();
            return;
        }

        double px = 0, py = 0, pz = 0;
        double rx = 0, ry = 0, rz = 0;
        double sx = 0, sy = 0, sz = 0;

        bool valid =
            double.TryParse(PositionXInput.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out px) &&
            double.TryParse(PositionYInput.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out py) &&
            double.TryParse(PositionZInput.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out pz) &&
            double.TryParse(RotationXInput.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out rx) &&
            double.TryParse(RotationYInput.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out ry) &&
            double.TryParse(RotationZInput.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out rz) &&
            double.TryParse(ScaleXInput.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out sx) &&
            double.TryParse(ScaleYInput.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out sy) &&
            double.TryParse(ScaleZInput.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out sz);

        if (!valid ||
            !double.IsFinite(px) || !double.IsFinite(py) || !double.IsFinite(pz) ||
            !double.IsFinite(rx) || !double.IsFinite(ry) || !double.IsFinite(rz) ||
            !double.IsFinite(sx) || !double.IsFinite(sy) || !double.IsFinite(sz))
        {
            ConsoleOutput.Text = "Nilai transform tidak valid. Periksa kembali angka yang dimasukkan.";
            UpdateInspectorTransformInputs();
            return;
        }

        selectedGameObject.Transform.Position =
            new System.Numerics.Vector3((float)px, (float)py, (float)pz);

        selectedGameObject.Transform.SetRotationEuler(
            new System.Numerics.Vector3((float)rx, (float)ry, (float)rz));

        selectedGameObject.Transform.Scale =
            new System.Numerics.Vector3(
                (float)Math.Clamp(sx, 0.05, 20),
                (float)Math.Clamp(sy, 0.05, 20),
                (float)Math.Clamp(sz, 0.05, 20));

        if (selectedGameObjectId != cubeGameObject?.Id)
        {
            SelectedObjectPosition.Text =
                $"X: {px:F2}    Y: {py:F2}    Z: {pz:F2}";

            SelectedObjectRotation.Text =
                $"X: {rx:F1}°    Y: {ry:F1}°    Z: {rz:F1}°";

            SelectedObjectScale.Text =
                $"X: {Math.Clamp(sx, 0.05, 20):F2}    " +
                $"Y: {Math.Clamp(sy, 0.05, 20):F2}    " +
                $"Z: {Math.Clamp(sz, 0.05, 20):F2}";

            UpdateInspectorTransformInputs();
            ConsoleOutput.Text = selectedGameObject.Name + " Transform berhasil diperbarui.";
            return;
        }

        cubePosition = new Point3D(px, py, pz);

        cubeTranslation.OffsetX = px;
        cubeTranslation.OffsetY = py - 1;
        cubeTranslation.OffsetZ = pz;

        rotationX = rx;
        rotationY = ry;
        rotationZ = rz;

        rotationXTransform.Angle = rx;
        cubeRotation.Angle = ry;
        rotationZTransform.Angle = rz;

        scaleXValue = Math.Clamp(sx, 0.05, 20);
        scaleYValue = Math.Clamp(sy, 0.05, 20);
        scaleZValue = Math.Clamp(sz, 0.05, 20);

        cubeScaleTransform.ScaleX = scaleXValue;
        cubeScaleTransform.ScaleY = scaleYValue;
        cubeScaleTransform.ScaleZ = scaleZValue;

        SyncCubeGameObjectTransform();

        SelectedObjectPosition.Text =
            $"X: {px:F2}    Y: {py:F2}    Z: {pz:F2}";

        SelectedObjectRotation.Text =
            $"X: {rx:F1}°    Y: {ry:F1}°    Z: {rz:F1}°";

        SelectedObjectScale.Text =
            $"X: {scaleXValue:F2}    Y: {scaleYValue:F2}    Z: {scaleZValue:F2}";

        UpdateInspectorTransformInputs();
        ConsoleOutput.Text = "Cube Transform berhasil diperbarui melalui Inspector.";
    }

    private void InspectorTransform_LostFocus(
        object sender,
        RoutedEventArgs e)
    {
        ApplyInspectorTransformInputs();
    }

    private void InspectorTransform_KeyDown(
        object sender,
        KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ApplyInspectorTransformInputs();
            e.Handled = true;
        }
    }

    private void UpdateMaterialInspector()
    {
        isUpdatingMaterialInspector = true;

        try
        {
            var gameObject = GetSelectedGameObject();
            var meshRenderer = gameObject?.GetComponent<MeshRenderer>();
            var material = meshRenderer?.Material;

            bool enabled = material != null;

            MaterialRedInput.IsEnabled = enabled;
            MaterialGreenInput.IsEnabled = enabled;
            MaterialBlueInput.IsEnabled = enabled;
            MaterialAlphaInput.IsEnabled = enabled;
            MaterialMetallicInput.IsEnabled = enabled;
            MaterialRoughnessInput.IsEnabled = enabled;
            MaterialMetallicSlider.IsEnabled = enabled;
            MaterialRoughnessSlider.IsEnabled = enabled;
            ChooseMaterialColorButton.IsEnabled = enabled;
            ResetMaterialButton.IsEnabled = enabled;

            if (material == null)
            {
                MaterialNameText.Text = "-";
                MaterialTextureStatus.Text = "Tidak ada MeshRenderer.";
                MaterialTexturePreview.Source = null;
                MaterialColorPreview.Background =
                    new SolidColorBrush(Color.FromRgb(70, 70, 70));
                return;
            }

            if (gameObject != null &&
                !originalMaterials.ContainsKey(gameObject.Id))
            {
                originalMaterials[gameObject.Id] =
                    (material.BaseColor, material.Metallic, material.Roughness);
            }

            MaterialNameText.Text = material.Name;

            MaterialRedInput.Text = material.BaseColor.X.ToString("0.##", CultureInfo.InvariantCulture);
            MaterialGreenInput.Text = material.BaseColor.Y.ToString("0.##", CultureInfo.InvariantCulture);
            MaterialBlueInput.Text = material.BaseColor.Z.ToString("0.##", CultureInfo.InvariantCulture);
            MaterialAlphaInput.Text = material.BaseColor.W.ToString("0.##", CultureInfo.InvariantCulture);

            MaterialMetallicInput.Text = material.Metallic.ToString("0.##", CultureInfo.InvariantCulture);
            MaterialRoughnessInput.Text = material.Roughness.ToString("0.##", CultureInfo.InvariantCulture);

            MaterialMetallicSlider.Value = Math.Clamp(material.Metallic, 0f, 1f);
            MaterialRoughnessSlider.Value = Math.Clamp(material.Roughness, 0f, 1f);

            UpdateMaterialColorPreview(material.BaseColor);

            if (material.BaseColorTexture is { Length: > 0 })
            {
                MaterialTextureStatus.Text =
                    $"Texture tersedia ({material.BaseColorTextureMimeType ?? "unknown"}, {material.BaseColorTexture.Length} bytes)";

                try
                {
                    using var stream = new MemoryStream(material.BaseColorTexture);
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.StreamSource = stream;
                    bitmap.EndInit();
                    bitmap.Freeze();
                    MaterialTexturePreview.Source = bitmap;
                }
                catch (Exception)
                {
                    MaterialTexturePreview.Source = null;
                    MaterialTextureStatus.Text += " - Preview gagal dimuat.";
                }
            }
            else
            {
                MaterialTextureStatus.Text = "No texture";
                MaterialTexturePreview.Source = null;
            }
        }
        finally
        {
            isUpdatingMaterialInspector = false;
        }
    }

    private void UpdateMaterialColorPreview(System.Numerics.Vector4 color)
    {
        var previewColor = Color.FromScRgb(
            Math.Clamp(color.W, 0f, 1f),
            Math.Clamp(color.X, 0f, 1f),
            Math.Clamp(color.Y, 0f, 1f),
            Math.Clamp(color.Z, 0f, 1f));

        MaterialColorPreview.Background = new SolidColorBrush(previewColor);
    }

    private void ApplyInspectorMaterialInputs()
    {
        var gameObject = GetSelectedGameObject();
        var meshRenderer = gameObject?.GetComponent<MeshRenderer>();

        if (meshRenderer == null)
        {
            UpdateMaterialInspector();
            return;
        }

        float red = 1f;
        float green = 1f;
        float blue = 1f;
        float alpha = 1f;
        float metallic = 0f;
        float roughness = 0.5f;

        bool valid =
            float.TryParse(MaterialRedInput.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out red) &&
            float.TryParse(MaterialGreenInput.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out green) &&
            float.TryParse(MaterialBlueInput.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out blue) &&
            float.TryParse(MaterialAlphaInput.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out alpha) &&
            float.TryParse(MaterialMetallicInput.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out metallic) &&
            float.TryParse(MaterialRoughnessInput.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out roughness);

        if (!valid ||
            !float.IsFinite(red) || !float.IsFinite(green) ||
            !float.IsFinite(blue) || !float.IsFinite(alpha) ||
            !float.IsFinite(metallic) || !float.IsFinite(roughness))
        {
            ConsoleOutput.Text = "Nilai material tidak valid.";
            UpdateMaterialInspector();
            return;
        }

        var material = meshRenderer.Material;

        material.BaseColor = new System.Numerics.Vector4(
            Math.Clamp(red, 0f, 1f),
            Math.Clamp(green, 0f, 1f),
            Math.Clamp(blue, 0f, 1f),
            Math.Clamp(alpha, 0f, 1f));

        material.Metallic = Math.Clamp(metallic, 0f, 1f);
        material.Roughness = Math.Clamp(roughness, 0f, 1f);

        RefreshRenderedObjects();
        UpdateMaterialInspector();

        ConsoleOutput.Text = "Material berhasil diperbarui.";
    }

    private void ChooseMaterialColor_Click(object sender, RoutedEventArgs e)
    {
        var gameObject = GetSelectedGameObject();
        var material = gameObject?.GetComponent<MeshRenderer>()?.Material;

        if (material == null)
            return;

        var initialColor = Color.FromScRgb(
            Math.Clamp(material.BaseColor.W, 0f, 1f),
            Math.Clamp(material.BaseColor.X, 0f, 1f),
            Math.Clamp(material.BaseColor.Y, 0f, 1f),
            Math.Clamp(material.BaseColor.Z, 0f, 1f));

        var dialog = new MaterialColorPickerWindow(initialColor)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true)
        {
            var color = dialog.SelectedColor;

            MaterialRedInput.Text = (color.R / 255f).ToString("0.###", CultureInfo.InvariantCulture);
            MaterialGreenInput.Text = (color.G / 255f).ToString("0.###", CultureInfo.InvariantCulture);
            MaterialBlueInput.Text = (color.B / 255f).ToString("0.###", CultureInfo.InvariantCulture);
            MaterialAlphaInput.Text = (color.A / 255f).ToString("0.###", CultureInfo.InvariantCulture);

            ApplyInspectorMaterialInputs();
        }
    }

    private void MaterialSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!isMaterialInspectorReady || isUpdatingMaterialInspector)
            return;

        if (MaterialMetallicSlider == null ||
            MaterialRoughnessSlider == null ||
            MaterialMetallicInput == null ||
            MaterialRoughnessInput == null)
            return;

        if (ReferenceEquals(sender, MaterialMetallicSlider))
            MaterialMetallicInput.Text = MaterialMetallicSlider.Value.ToString("0.##", CultureInfo.InvariantCulture);
        else if (ReferenceEquals(sender, MaterialRoughnessSlider))
            MaterialRoughnessInput.Text = MaterialRoughnessSlider.Value.ToString("0.##", CultureInfo.InvariantCulture);

        ApplyInspectorMaterialInputs();
    }

    private void ResetMaterial_Click(object sender, RoutedEventArgs e)
    {
        var gameObject = GetSelectedGameObject();
        var meshRenderer = gameObject?.GetComponent<MeshRenderer>();

        if (gameObject == null || meshRenderer == null)
            return;

        if (!originalMaterials.TryGetValue(gameObject.Id, out var original))
        {
            ConsoleOutput.Text = "Data material awal tidak ditemukan.";
            return;
        }

        meshRenderer.Material.BaseColor = original.BaseColor;
        meshRenderer.Material.Metallic = original.Metallic;
        meshRenderer.Material.Roughness = original.Roughness;

        RefreshRenderedObjects();
        UpdateMaterialInspector();

        ConsoleOutput.Text = "Material dikembalikan ke nilai awal.";
    }

    private void InspectorMaterial_LostFocus(
        object sender,
        RoutedEventArgs e)
    {
        ApplyInspectorMaterialInputs();
    }

    private void InspectorMaterial_KeyDown(
        object sender,
        KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ApplyInspectorMaterialInputs();
            e.Handled = true;
        }
    }

    private void SelectObject(GameObject gameObject)
    {
        bool selectionChanged = selectedGameObjectId != gameObject.Id;

        selectedGameObjectId = gameObject.Id;

        if (cubeModel != null)
        {
            cubeModel.Material =
                gameObject.Id == cubeGameObject?.Id
                    ? selectedCubeMaterial
                    : cubeMaterial;

            cubeModel.BackMaterial =
                gameObject.Id == cubeGameObject?.Id
                    ? selectedCubeMaterial
                    : cubeMaterial;
        }

        SelectedObjectName.Text = gameObject.Name;

        SelectedObjectType.Text = gameObject.Name switch
        {
            "Cube" => "Mesh / 3D Object",
            "Camera" => "Perspective Camera",
            "Directional Light" => "Light",
            _ => "GameObject"
        };

        var position = gameObject.Transform.Position;
        var scale = gameObject.Transform.Scale;

        SelectedObjectPosition.Text =
            $"X: {position.X:F2}    Y: {position.Y:F2}    Z: {position.Z:F2}";

        SelectedObjectScale.Text =
            $"X: {scale.X:F2}    Y: {scale.Y:F2}    Z: {scale.Z:F2}";

        var rotation = gameObject.Transform.RotationEuler;

        SelectedObjectRotation.Text =
            $"X: {rotation.X:F1}°    Y: {rotation.Y:F1}°    Z: {rotation.Z:F1}°";

        UpdateInspectorTransformInputs();
        UpdateMaterialInspector();

        if (selectionChanged)
        {
            ConsoleOutput.Text +=
                Environment.NewLine +
                "Selected object: " + gameObject.Name;
        }
    }

    private void SceneHierarchy_SelectedItemChanged(
        object sender,
        RoutedPropertyChangedEventArgs<object> e)
    {
        if (e.NewValue is TreeViewItem item &&
            item.Tag is GameObject gameObject)
        {
            SelectObject(gameObject);
        }
    }

    private void SelectObjectFromViewport(Point position)
    {
        bool hitCube = false;

        VisualTreeHelper.HitTest(
            SceneViewport,
            null,
            result =>
            {
                if (result is RayMeshGeometry3DHitTestResult hit &&
                    ReferenceEquals(hit.ModelHit, cubeModel))
                {
                    hitCube = true;
                    return HitTestResultBehavior.Stop;
                }

                return HitTestResultBehavior.Continue;
            },
            new PointHitTestParameters(position));

        if (hitCube)
        {
            SelectObject(cubeGameObject!);

            foreach (object item in SceneHierarchy.Items)
            {
                if (item is TreeViewItem root)
                {
                    foreach (object child in root.Items)
                    {
                        if (child is TreeViewItem node &&
                            ReferenceEquals(node.Tag, cubeGameObject))
                        {
                            node.IsSelected = true;
                            break;
                        }
                    }
                }
            }
        }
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

    private void Viewport_MouseDown(
        object sender,
        MouseButtonEventArgs e)
    {
        SceneViewport.Focus();

        if (e.ChangedButton == MouseButton.Left &&
            selectedGameObjectId == cubeGameObject?.Id)
        {
            Point position = e.GetPosition(SceneViewport);
            char axis = '\0';
            char rotateAxis = '\0';
            char scaleAxis = '\0';

            VisualTreeHelper.HitTest(
                SceneViewport,
                null,
                result =>
                {
                    if (result is RayMeshGeometry3DHitTestResult hit)
                    {
                        if (ReferenceEquals(hit.ModelHit, scaleX))
                            scaleAxis = 'X';
                        else if (ReferenceEquals(hit.ModelHit, scaleY))
                            scaleAxis = 'Y';
                        else if (ReferenceEquals(hit.ModelHit, scaleZ))
                            scaleAxis = 'Z';
                        else if (ReferenceEquals(hit.ModelHit, rotateX))
                            rotateAxis = 'X';
                        else if (ReferenceEquals(hit.ModelHit, rotateY))
                            rotateAxis = 'Y';
                        else if (ReferenceEquals(hit.ModelHit, rotateZ))
                            rotateAxis = 'Z';
                        else if (ReferenceEquals(hit.ModelHit, gizmoX))
                            axis = 'X';
                        else if (ReferenceEquals(hit.ModelHit, gizmoY))
                            axis = 'Y';
                        else if (ReferenceEquals(hit.ModelHit, gizmoZ))
                            axis = 'Z';

                        if (scaleAxis != '\0' ||
                            rotateAxis != '\0' || axis != '\0')
                            return HitTestResultBehavior.Stop;
                    }

                    return HitTestResultBehavior.Continue;
                },
                new PointHitTestParameters(position));

            if (scaleAxis != '\0')
            {
                isScaleDragging = true;
                activeScaleAxis = scaleAxis;
                scaleStartMouse = position;

                scaleStartValue = scaleAxis switch
                {
                    'X' => scaleXValue,
                    'Y' => scaleYValue,
                    'Z' => scaleZValue,
                    _ => 1
                };

                scaleStartX = scaleXValue;
                scaleStartY = scaleYValue;
                scaleStartZ = scaleZValue;

                SceneViewport.CaptureMouse();
                e.Handled = true;
                return;
            }

            if (rotateAxis != '\0')
            {
                isRotateDragging = true;
                activeRotateAxis = rotateAxis;
                rotateStartMouse = position;

                rotateStartAngle = rotateAxis switch
                {
                    'X' => rotationX,
                    'Y' => rotationY,
                    'Z' => rotationZ,
                    _ => 0
                };

                SceneViewport.CaptureMouse();
                e.Handled = true;
                return;
            }

            if (axis != '\0')
            {
                isGizmoDragging = true;
                activeGizmoAxis = axis;
                gizmoStartMouse = position;
                gizmoStartPosition = cubePosition;
                SceneViewport.CaptureMouse();
                e.Handled = true;
                return;
            }
        }

        if (e.ChangedButton == MouseButton.Left ||
            e.ChangedButton == MouseButton.Middle ||
            e.ChangedButton == MouseButton.Right)
        {
            lastMousePosition = e.GetPosition(SceneViewport);
            mouseDownPosition = lastMousePosition;

            isDragging = true;
            SceneViewport.CaptureMouse();
        }
    }

    private void Viewport_MouseUp(
        object sender,
        MouseButtonEventArgs e)
    {
        if (isScaleDragging && e.ChangedButton == MouseButton.Left)
        {
            isScaleDragging = false;
            activeScaleAxis = '\0';
            SceneViewport.ReleaseMouseCapture();
            e.Handled = true;
            return;
        }

        if (isRotateDragging && e.ChangedButton == MouseButton.Left)
        {
            isRotateDragging = false;
            activeRotateAxis = '\0';
            SceneViewport.ReleaseMouseCapture();
            e.Handled = true;
            return;
        }

        if (isGizmoDragging && e.ChangedButton == MouseButton.Left)
        {
            isGizmoDragging = false;
            activeGizmoAxis = '\0';
            SceneViewport.ReleaseMouseCapture();
            e.Handled = true;
            return;
        }

        if (e.ChangedButton == MouseButton.Left)
        {
            Point current = e.GetPosition(SceneViewport);

            double dx = current.X - mouseDownPosition.X;
            double dy = current.Y - mouseDownPosition.Y;

            if (Math.Sqrt(dx * dx + dy * dy) < 5)
                SelectObjectFromViewport(current);
        }

        isDragging = false;
        SceneViewport.ReleaseMouseCapture();
    }

    private void Viewport_MouseMove(
        object sender,
        MouseEventArgs e)
    {
        Point current = e.GetPosition(SceneViewport);

        if (isScaleDragging)
        {
            Vector3D axis = activeScaleAxis switch
            {
                'X' => new Vector3D(1, 0, 0),
                'Y' => new Vector3D(0, 1, 0),
                'Z' => new Vector3D(0, 0, 1),
                _ => new Vector3D()
            };

            Point start = ProjectPoint(cubePosition);
            Point end = ProjectPoint(cubePosition + axis);

            Vector projectedAxis = end - start;
            double lengthSquared =
                projectedAxis.X * projectedAxis.X +
                projectedAxis.Y * projectedAxis.Y;

            double amount;

            if (lengthSquared > 0.001)
            {
                Vector mouseDelta = current - scaleStartMouse;
                amount =
                    (mouseDelta.X * projectedAxis.X +
                     mouseDelta.Y * projectedAxis.Y) / lengthSquared;
            }
            else
            {
                amount = -(current.Y - scaleStartMouse.Y) * 0.01;
            }

            double value = Math.Clamp(
                scaleStartValue + amount * 0.5,
                0.05,
                20.0);

            if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0)
            {
                double factor = value / scaleStartValue;

                scaleXValue = Math.Clamp(scaleStartX * factor, 0.05, 20);
                scaleYValue = Math.Clamp(scaleStartY * factor, 0.05, 20);
                scaleZValue = Math.Clamp(scaleStartZ * factor, 0.05, 20);

                cubeScaleTransform.ScaleX = scaleXValue;
                cubeScaleTransform.ScaleY = scaleYValue;
                cubeScaleTransform.ScaleZ = scaleZValue;
            }
            else
            {
                switch (activeScaleAxis)
                {
                    case 'X':
                        scaleXValue = value;
                        cubeScaleTransform.ScaleX = value;
                        break;

                    case 'Y':
                        scaleYValue = value;
                        cubeScaleTransform.ScaleY = value;
                        break;

                    case 'Z':
                        scaleZValue = value;
                        cubeScaleTransform.ScaleZ = value;
                        break;
                }
            }

            SyncCubeGameObjectTransform();

            SelectedObjectScale.Text =
                $"X: {scaleXValue:F2}    " +
                $"Y: {scaleYValue:F2}    " +
                $"Z: {scaleZValue:F2}";

            UpdateInspectorTransformInputs();
            return;
        }

        if (isRotateDragging)
        {
            double rotateDx = current.X - rotateStartMouse.X;
            double rotateDy = current.Y - rotateStartMouse.Y;
            double angle = rotateStartAngle + (rotateDx - rotateDy) * 0.7;

            switch (activeRotateAxis)
            {
                case 'X':
                    rotationX = angle;
                    rotationXTransform.Angle = angle;
                    break;

                case 'Y':
                    rotationY = angle;
                    cubeRotation.Angle = angle;
                    break;

                case 'Z':
                    rotationZ = angle;
                    rotationZTransform.Angle = angle;
                    break;
            }

            SyncCubeGameObjectTransform();

            SelectedObjectRotation.Text =
                $"X: {rotationX:F1}°    " +
                $"Y: {rotationY:F1}°    " +
                $"Z: {rotationZ:F1}°";

            UpdateInspectorTransformInputs();
            return;
        }

        if (isGizmoDragging)
        {
            Vector3D axis = activeGizmoAxis switch
            {
                'X' => new Vector3D(1, 0, 0),
                'Y' => new Vector3D(0, 1, 0),
                'Z' => new Vector3D(0, 0, 1),
                _ => new Vector3D()
            };

            Point start = ProjectPoint(gizmoStartPosition);
            Point end = ProjectPoint(gizmoStartPosition + axis);

            Vector delta = end - start;
            double lengthSquared = delta.X * delta.X + delta.Y * delta.Y;

            if (lengthSquared > 0.001)
            {
                Vector mouseDelta = current - gizmoStartMouse;
                double amount =
                    (mouseDelta.X * delta.X +
                     mouseDelta.Y * delta.Y) / lengthSquared;

                cubePosition = gizmoStartPosition + axis * amount;

                cubeTranslation.OffsetX = cubePosition.X;
                cubeTranslation.OffsetY = cubePosition.Y - 1;
                cubeTranslation.OffsetZ = cubePosition.Z;

                SyncCubeGameObjectTransform();

                SelectedObjectPosition.Text =
                    $"X: {cubePosition.X:F2}    " +
                    $"Y: {cubePosition.Y:F2}    " +
                    $"Z: {cubePosition.Z:F2}";

                UpdateInspectorTransformInputs();
            }

            return;
        }

        if (!isDragging)
            return;

        double dx = current.X - lastMousePosition.X;
        double dy = current.Y - lastMousePosition.Y;

        lastMousePosition = current;

        if (Mouse.LeftButton == MouseButtonState.Pressed)
        {
            cameraYaw += dx * 0.5;
            cameraPitch = Math.Clamp(
                cameraPitch - dy * 0.5, 5, 85);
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

    private Point ProjectPoint(Point3D point)
    {
        Vector3D forward = camera.LookDirection;
        forward.Normalize();

        Vector3D right = Vector3D.CrossProduct(
            forward, camera.UpDirection);
        right.Normalize();

        Vector3D up = Vector3D.CrossProduct(right, forward);
        up.Normalize();

        Vector3D relative = point - camera.Position;
        double depth = Vector3D.DotProduct(relative, forward);

        if (depth <= 0.001)
            return new Point(-10000, -10000);

        double focal = SceneViewport.ActualHeight /
            (2 * Math.Tan(camera.FieldOfView * Math.PI / 360));

        return new Point(
            SceneViewport.ActualWidth / 2 +
                Vector3D.DotProduct(relative, right) * focal / depth,
            SceneViewport.ActualHeight / 2 -
                Vector3D.DotProduct(relative, up) * focal / depth);
    }

    private void Viewport_MouseWheel(
        object sender,
        MouseWheelEventArgs e)
    {
        cameraDistance *= e.Delta > 0 ? 0.85 : 1.15;
        cameraDistance = Math.Clamp(cameraDistance, 0.001, 1000000);

        UpdateCamera();
    }

    private void ResetTransform_Click(
        object sender,
        RoutedEventArgs e)
    {
        var gameObject = GetSelectedGameObject();

        if (gameObject == null)
        {
            ConsoleOutput.Text = "Pilih GameObject terlebih dahulu.";
            return;
        }

        gameObject.Transform.Reset();

        if (gameObject.Id == cubeGameObject?.Id)
        {
            gameObject.Transform.Position =
                new System.Numerics.Vector3(0, 1, 0);

            cubePosition = new Point3D(0, 1, 0);

            cubeTranslation.OffsetX = 0;
            cubeTranslation.OffsetY = 0;
            cubeTranslation.OffsetZ = 0;

            rotationX = 0;
            rotationY = 0;
            rotationZ = 0;

            rotationXTransform.Angle = 0;
            cubeRotation.Angle = 0;
            rotationZTransform.Angle = 0;

            scaleXValue = 1;
            scaleYValue = 1;
            scaleZValue = 1;

            cubeScaleTransform.ScaleX = 1;
            cubeScaleTransform.ScaleY = 1;
            cubeScaleTransform.ScaleZ = 1;

            SyncCubeGameObjectTransform();
        }

        UpdateInspectorTransformInputs();

        var position = gameObject.Transform.Position;
        var rotation = gameObject.Transform.RotationEuler;
        var scale = gameObject.Transform.Scale;

        SelectedObjectPosition.Text =
            $"X: {position.X:F2}    Y: {position.Y:F2}    Z: {position.Z:F2}";

        SelectedObjectRotation.Text =
            $"X: {rotation.X:F1}°    Y: {rotation.Y:F1}°    Z: {rotation.Z:F1}°";

        SelectedObjectScale.Text =
            $"X: {scale.X:F2}    Y: {scale.Y:F2}    Z: {scale.Z:F2}";

        ConsoleOutput.Text =
            gameObject.Name + " Transform berhasil di-reset.";
    }

    private void ResetCamera_Click(
        object sender,
        RoutedEventArgs e)
    {
        // Hitung batas semua model yang sedang dirender.
        Rect3D bounds = Rect3D.Empty;

        foreach (var model in renderedModels.Values)
        {
            Rect3D modelBounds = model.Bounds;

            if (!modelBounds.IsEmpty)
                bounds.Union(modelBounds);
        }

        // Jika belum ada model, gunakan posisi kamera awal.
        if (bounds.IsEmpty)
        {
            cameraYaw = 35;
            cameraPitch = 30;
            cameraDistance = 12;
            cameraTarget = new Point3D(0, 1, 0);

            UpdateCamera();
            return;
        }

        // Pusat seluruh objek menjadi target kamera.
        cameraTarget = new Point3D(
            bounds.X + bounds.SizeX / 2,
            bounds.Y + bounds.SizeY / 2,
            bounds.Z + bounds.SizeZ / 2);

        // Gunakan setengah diagonal bounding box sebagai radius.
        double radius = Math.Sqrt(
            bounds.SizeX * bounds.SizeX +
            bounds.SizeY * bounds.SizeY +
            bounds.SizeZ * bounds.SizeZ) / 2;

        radius = Math.Max(radius, 0.01);

        // Sesuaikan jarak kamera dengan Field of View.
        double halfFov = camera.FieldOfView * Math.PI / 360;
        cameraDistance = radius / Math.Sin(halfFov) * 1.3;

        cameraDistance = Math.Max(cameraDistance, 0.05);

        camera.NearPlaneDistance =
            Math.Max(0.001, Math.Min(0.1, radius * 0.01));

        camera.FarPlaneDistance =
            Math.Max(1000, cameraDistance + radius * 4);

        UpdateCamera();

        ConsoleOutput.Text =
            "Frame All: seluruh objek berhasil ditampilkan.";
    }

    public void LoadProject(ProjectInfo project)
    {
        projectPath = project.Path;

        ProjectTitle.Text =
            project.Name + " - Project Studio 3D";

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
            "3D Viewport ready." +
            Environment.NewLine +
            "Scene hierarchy ready.";
    }

    private void AddDirectoryContents(
        TreeViewItem parent,
        string path)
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

    private void BackButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        BackRequested?.Invoke(this, EventArgs.Empty);
    }
}
