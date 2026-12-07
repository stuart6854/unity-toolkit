using StuMillman.Toolkit.Greybox;
using UnityEditor;
using UnityEngine;

namespace StuMillman.Toolkit.Editor.Greybox
{
    /// <summary>GameObject > Toolkit > Greybox menu. Shapes spawn where the Scene view is looking.</summary>
    static class GreyboxMenu
    {
        const string Root = "GameObject/Toolkit/Greybox/";

        static void Spawn(MenuCommand command, GreyboxShapeType type, string label = null, Vector3? size = null)
        {
            // With several objects selected Unity calls the menu item once per object; only create one.
            if (command.context != null && Selection.gameObjects.Length > 1 && command.context != Selection.activeGameObject)
                return;

            var parent = (command.context as GameObject)?.transform;
            GreyboxEditorUtility.CreateAtView(new GreyboxEditorUtility.Entry(type, label, size), parent);
        }

        // Basics
        [MenuItem(Root + "Box", false, 10)] static void Box(MenuCommand c) => Spawn(c, GreyboxShapeType.Box);
        [MenuItem(Root + "Ramp", false, 11)] static void Ramp(MenuCommand c) => Spawn(c, GreyboxShapeType.Ramp);
        [MenuItem(Root + "Cylinder", false, 12)] static void Cylinder(MenuCommand c) => Spawn(c, GreyboxShapeType.Cylinder);
        [MenuItem(Root + "Cone", false, 13)] static void Cone(MenuCommand c) => Spawn(c, GreyboxShapeType.Cone);
        [MenuItem(Root + "Sphere", false, 14)] static void Sphere(MenuCommand c) => Spawn(c, GreyboxShapeType.Sphere);
        [MenuItem(Root + "Capsule", false, 15)] static void Capsule(MenuCommand c) => Spawn(c, GreyboxShapeType.Capsule);
        [MenuItem(Root + "Torus", false, 16)] static void Torus(MenuCommand c) => Spawn(c, GreyboxShapeType.Torus);

        // Traversal
        [MenuItem(Root + "Stairs", false, 30)] static void Stairs(MenuCommand c) => Spawn(c, GreyboxShapeType.Stairs);
        [MenuItem(Root + "Spiral Stairs", false, 31)] static void SpiralStairs(MenuCommand c) => Spawn(c, GreyboxShapeType.SpiralStairs);
        [MenuItem(Root + "Curved Ramp", false, 32)] static void CurvedRamp(MenuCommand c) => Spawn(c, GreyboxShapeType.CurvedRamp);
        [MenuItem(Root + "Arch", false, 33)] static void Arch(MenuCommand c) => Spawn(c, GreyboxShapeType.Arch);
        [MenuItem(Root + "Door Frame", false, 34)] static void DoorFrame(MenuCommand c) => Spawn(c, GreyboxShapeType.DoorFrame);
        [MenuItem(Root + "Pillar", false, 35)] static void Pillar(MenuCommand c) => Spawn(c, GreyboxShapeType.Pillar);

        // Architecture
        [MenuItem(Root + "Wall", false, 50)] static void Wall(MenuCommand c) => Spawn(c, GreyboxShapeType.Wall);
        [MenuItem(Root + "Floor", false, 51)] static void Floor(MenuCommand c) => Spawn(c, GreyboxShapeType.Floor);
        [MenuItem(Root + "Room", false, 52)] static void Room(MenuCommand c) => Spawn(c, GreyboxShapeType.Room);
        [MenuItem(Root + "Corner Wall", false, 53)] static void CornerWall(MenuCommand c) => Spawn(c, GreyboxShapeType.CornerWall);
        [MenuItem(Root + "T Wall", false, 54)] static void TWall(MenuCommand c) => Spawn(c, GreyboxShapeType.TWall);

        // Reference
        [MenuItem(Root + "Reference Figure (1.8m)", false, 70)] static void Figure(MenuCommand c) => Spawn(c, GreyboxShapeType.ReferenceFigure);
        [MenuItem(Root + "Jump Gauge", false, 71)] static void JumpGauge(MenuCommand c) => Spawn(c, GreyboxShapeType.JumpGauge);
        [MenuItem(Root + "Grid Floor (50m)", false, 72)]
        static void GridFloor(MenuCommand c) => Spawn(c, GreyboxShapeType.Floor, "Grid Floor", new Vector3(50, 0.1f, 50));

        [MenuItem("Tools/Toolkit/Greybox Palette", priority = 2)]
        static void ShowPalette()
        {
            var view = SceneView.lastActiveSceneView;
            if (view == null)
            {
                EditorApplication.ExecuteMenuItem("Window/General/Scene");
                view = SceneView.lastActiveSceneView;
            }

            if (view != null && view.TryGetOverlay(GreyboxOverlay.Id, out var overlay))
            {
                overlay.displayed = true;
                overlay.collapsed = false;
                view.Focus();
            }
        }
    }
}
