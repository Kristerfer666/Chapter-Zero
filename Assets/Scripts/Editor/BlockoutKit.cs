using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ChapterZero.EditorTools
{
    // Shared helpers for the grey-box scene builders.
    public static class BlockoutKit
    {
        public const string MaterialFolder = "Assets/Placeholder/Materials";

        // Asks to save open changes and confirms overwriting. Returns false to cancel.
        public static bool ConfirmNewScene(string scenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) != null &&
                !EditorUtility.DisplayDialog("Rebuild scene", scenePath + " already exists. Rebuild it from scratch?", "Rebuild", "Cancel"))
                return false;
            return true;
        }

        public static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        [System.Flags]
        public enum Side { None = 0, Left = 1, Right = 2, Back = 4, Front = 8, Floor = 16, Ceiling = 32 }

        // A closed room built from its INSIDE bounds: floor, ceiling and four walls.
        // House rule: the camera always sits inside a room like this, so the player never sees
        // the cut edge of a floor, wall or ceiling. Skip a side when another piece (e.g. a wall
        // with a doorway) fills it. Walls extend past the corners so nothing leaks.
        public static Transform RoomShell(Transform parent, string name, Vector3 min, Vector3 max,
                                          Material walls, Material floor, Material ceiling,
                                          Side skip = Side.None, float thickness = 0.4f)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);

            float t = thickness;
            Vector3 c = (min + max) * 0.5f;
            Vector3 s = max - min;
            float w = s.x + 2f * t, h = s.y + 2f * t, d = s.z + 2f * t;

            if ((skip & Side.Floor) == 0) Box(root, "Floor", new Vector3(c.x, min.y - t * 0.5f, c.z), new Vector3(w, t, d), floor);
            if ((skip & Side.Ceiling) == 0) Box(root, "Ceiling", new Vector3(c.x, max.y + t * 0.5f, c.z), new Vector3(w, t, d), ceiling);
            if ((skip & Side.Left) == 0) Box(root, "Left Wall", new Vector3(min.x - t * 0.5f, c.y, c.z), new Vector3(t, h, d), walls);
            if ((skip & Side.Right) == 0) Box(root, "Right Wall", new Vector3(max.x + t * 0.5f, c.y, c.z), new Vector3(t, h, d), walls);
            if ((skip & Side.Back) == 0) Box(root, "Back Wall", new Vector3(c.x, c.y, max.z + t * 0.5f), new Vector3(w, h, t), walls);
            if ((skip & Side.Front) == 0) Box(root, "Front Wall (behind camera)", new Vector3(c.x, c.y, min.z - t * 0.5f), new Vector3(w, h, t), walls);
            return root;
        }

        // Loads the material if it exists (keeping any tweaks you made), otherwise creates it.
        public static Material GetMaterial(string name, Color color, float smoothness = 0.2f, float emission = 0f)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            if (!AssetDatabase.IsValidFolder("Assets/Placeholder")) AssetDatabase.CreateFolder("Assets", "Placeholder");
            if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Placeholder", "Materials");

            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            if (emission > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * emission);
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // Player stand-in. Returns the "Camera Target" point at his center.
        public static Transform CreatePlayer(Vector3 feetPosition, Material bodyMat, Material markMat, out PlaceholderPlayer player)
        {
            var go = new GameObject("Player");
            go.tag = "Player";
            go.transform.position = feetPosition;
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            player = go.AddComponent<PlaceholderPlayer>();

            Capsule(go.transform, "Body", new Vector3(0f, 0.9f, 0f), bodyMat);
            var facing = Box(go.transform, "Facing", Vector3.zero, new Vector3(0.2f, 0.12f, 0.2f), markMat, false);
            facing.transform.localPosition = new Vector3(0f, 1.45f, 0.3f);

            var target = new GameObject("Camera Target").transform;
            target.SetParent(go.transform, false);
            target.localPosition = new Vector3(0f, 0.9f, 0f);
            return target;
        }

        // A person-sized capsule without a collider.
        public static GameObject Capsule(Transform parent, string name, Vector3 localPosition, Material mat)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = name;
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(parent, false);
            body.transform.localPosition = localPosition;
            body.transform.localScale = new Vector3(0.6f, 0.9f, 0.6f);
            body.GetComponent<Renderer>().sharedMaterial = mat;
            return body;
        }

        public static SideCamera CreateCamera(Transform target, Color background)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 80f;
            camGo.AddComponent<AudioListener>();
            var side = camGo.AddComponent<SideCamera>();
            side.target = target;
            return side;
        }

        public static CameraZone Zone(Transform parent, string name, CameraZone.Mode mode, Vector3 center, Vector3 size,
                                      Vector3 shotOffset, float shotTilt, float fov)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var zone = go.AddComponent<CameraZone>();
            zone.mode = mode;
            zone.size = size;
            zone.fieldOfView = fov;
            if (zone.shot == null)
            {
                var shotGo = new GameObject("Camera Shot");
                shotGo.transform.SetParent(go.transform, false);
                zone.shot = shotGo.transform;
            }
            zone.shot.localPosition = shotOffset;
            zone.shot.localRotation = Quaternion.Euler(shotTilt, 0f, 0f);
            return zone;
        }

        // Puts a zone's shot at a world position, looking at a world point.
        public static void AimShot(CameraZone zone, Vector3 position, Vector3 lookAt)
        {
            zone.shot.position = position;
            zone.shot.rotation = Quaternion.LookRotation(lookAt - position);
        }

        public static Light PointLight(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None; // point-light shadows are expensive on the web
            return light;
        }
    }
}
