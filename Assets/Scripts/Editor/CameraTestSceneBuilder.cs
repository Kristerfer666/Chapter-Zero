using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static ChapterZero.EditorTools.BlockoutKit;

namespace ChapterZero.EditorTools
{
    // Menu: Chapter Zero > Build Camera Test Scene
    // Builds a grey-box level for trying the side camera: a floor, steps up to a tall room
    // (Lock Height zone), a drop into a "puzzle room" (Fixed Shot zone), and a pit that respawns you.
    public static class CameraTestSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/CameraTest.unity";
        static readonly Color FogColor = new Color(0.55f, 0.58f, 0.6f);

        [MenuItem("Chapter Zero/Build Camera Test Scene")]
        public static void Build()
        {
            if (!ConfirmNewScene(ScenePath)) return;

            Material floorMat = GetMaterial("Floor", new Color(0.45f, 0.45f, 0.47f));
            Material darkMat = GetMaterial("Dark", new Color(0.12f, 0.12f, 0.13f));
            Material propMat = GetMaterial("Prop", new Color(0.35f, 0.32f, 0.3f));
            Material playerMat = GetMaterial("Player", new Color(0.9f, 0.88f, 0.85f));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting and mood
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(40f, -30f, 0f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogStartDistance = 12f;
            RenderSettings.fogEndDistance = 45f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.35f, 0.37f, 0.4f);

            // Level (all along X; the character walks on the z = 0 plane)
            var level = new GameObject("Level").transform;
            Box(level, "Floor A", new Vector3(7.5f, -0.5f, 0f), new Vector3(25f, 1f, 4f), floorMat);
            Box(level, "Step 1", new Vector3(19f, 0.4f, 0f), new Vector3(2f, 0.8f, 4f), floorMat);
            Box(level, "Step 2", new Vector3(21f, 0.8f, 0f), new Vector3(2f, 1.6f, 4f), floorMat);
            Box(level, "Tall Room Floor", new Vector3(28.5f, 1.2f, 0f), new Vector3(13f, 2.4f, 4f), floorMat);
            Box(level, "Lower Floor", new Vector3(45f, -3.5f, 0f), new Vector3(20f, 1f, 4f), floorMat);

            // Props and depth layers
            Box(level, "Back Wall", new Vector3(27.5f, 1f, 3.5f), new Vector3(70f, 26f, 1f), darkMat);
            Box(level, "Tall Pillar 1", new Vector3(24f, 7f, 2.5f), new Vector3(1f, 10f, 1f), propMat);
            Box(level, "Tall Pillar 2", new Vector3(30f, 7f, 2.5f), new Vector3(1f, 10f, 1f), propMat);
            Box(level, "Tall Pillar 3", new Vector3(34f, 7f, 2.5f), new Vector3(1f, 10f, 1f), propMat);
            Box(level, "Crate 1", new Vector3(48f, -2.5f, 0f), new Vector3(1f, 1f, 1f), propMat);
            Box(level, "Crate 2", new Vector3(51f, -2.5f, 1f), new Vector3(1f, 1f, 1f), propMat);
            Box(level, "Foreground Pillar 1", new Vector3(10f, 3f, -2.5f), new Vector3(0.4f, 8f, 0.4f), darkMat);
            Box(level, "Foreground Pillar 2", new Vector3(41f, 0f, -2.5f), new Vector3(0.4f, 8f, 0.4f), darkMat);

            Transform cameraTarget = CreatePlayer(Vector3.zero, playerMat, darkMat, out _);
            SideCamera side = CreateCamera(cameraTarget, FogColor);

            var zones = new GameObject("Camera Zones").transform;
            Zone(zones, "Tall Room (Lock Height)", CameraZone.Mode.LockHeight,
                new Vector3(28.5f, 5f, 0f), new Vector3(13f, 6f, 6f),
                new Vector3(0f, 2.5f, -11f), 18f, 39f);
            Zone(zones, "Puzzle Room (Fixed Shot)", CameraZone.Mode.FixedShot,
                new Vector3(50f, 0f, 0f), new Vector3(10f, 6f, 6f),
                new Vector3(0f, 1.5f, -13f), 15f, 43f);

            side.Snap();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Selection.activeGameObject = side.gameObject;
            Debug.Log("Camera test scene built: " + ScenePath + ". Press Play. A/D to run, Space to jump.");
        }
    }
}
