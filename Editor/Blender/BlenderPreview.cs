using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace StuMillman.Toolkit.Editor.Blender
{
    /// <summary>A message from the Blender add-on. Positions, rotations and meshes are already in Unity's axes.</summary>
    [Serializable]
    class BlenderMessage
    {
        public string t;            // hello, update or saved
        public int protocol;
        public string name;
        public string[] assets = Array.Empty<string>();
        public float unit = 1f;
        public BlenderObject[] objects = Array.Empty<BlenderObject>();
        public BlenderMesh[] meshes = Array.Empty<BlenderMesh>();
    }

    [Serializable]
    class BlenderObject
    {
        public string name;
        public string parent;
        public bool mesh;
        public float[] pos;
        public float[] rot;
        public float[] scl;
        public string[] mats;
    }

    /// <summary>Base64 little-endian arrays. One vertex per face corner; one triangle list per material slot.</summary>
    [Serializable]
    class BlenderMesh
    {
        public string name;
        public string v;
        public string n;
        public string uv;
        public string[] sub;
    }

    /// <summary>
    /// Unsaved scene objects that mirror one connected Blender file. If the exported model is in the scene, the preview
    /// takes its place and the model is hidden in the Scene view.
    /// </summary>
    class BlenderPreview
    {
        readonly string _name;
        readonly string[] _assets;
        readonly Dictionary<string, GameObject> _objects = new();
        readonly Dictionary<string, Mesh> _meshes = new();
        GameObject _root;
        GameObject _hidden;
        Transform _instance;
        Matrix4x4 _assetToRoot = Matrix4x4.identity;

        public BlenderPreview(string name, string[] assets)
        {
            _name = name;
            _assets = assets;
        }

        public void Apply(BlenderMessage message, BlenderMaterials materials)
        {
            if (_root == null) CreateRoot();
            PlaceRoot(message.unit);

            foreach (var data in message.meshes)
                UpdateMesh(data);

            // Create everything before parenting, because a child can be listed before its parent.
            foreach (var data in message.objects)
            {
                if (_objects.TryGetValue(data.name, out var existing) && existing != null) continue;
                _objects[data.name] = new GameObject(data.name) { hideFlags = HideFlags.DontSave };
                _objects[data.name].transform.SetParent(_root.transform, false);
            }

            foreach (var data in message.objects)
            {
                var go = _objects[data.name];
                var parent = !string.IsNullOrEmpty(data.parent) && _objects.TryGetValue(data.parent, out var p) ? p : _root;
                go.transform.SetParent(parent.transform, false);
                go.transform.SetLocalPositionAndRotation(
                    new Vector3(data.pos[0], data.pos[1], data.pos[2]),
                    new Quaternion(data.rot[0], data.rot[1], data.rot[2], data.rot[3]));
                go.transform.localScale = new Vector3(data.scl[0], data.scl[1], data.scl[2]);
                if (data.mesh) UpdateRenderer(go, data, materials);
            }

            // Last, so children that moved to another parent aren't destroyed with the old one.
            var current = new HashSet<string>(message.objects.Select(o => o.name));
            foreach (var name in _objects.Keys.Where(n => !current.Contains(n)).ToList())
            {
                Object.DestroyImmediate(_objects[name]);
                _objects.Remove(name);
                if (_meshes.Remove(name, out var mesh)) Object.DestroyImmediate(mesh);
            }
        }

        public void Clear()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            foreach (var mesh in _meshes.Values)
                if (mesh != null) Object.DestroyImmediate(mesh);
            if (_hidden != null) SceneVisibilityManager.instance.Show(_hidden, true);
            _objects.Clear();
            _meshes.Clear();
            _root = _hidden = null;
            _instance = null;
        }

        void CreateRoot()
        {
            Clear();
            _root = new GameObject($"[Blender] {_name}") { hideFlags = HideFlags.DontSave };

            // With one FBX per collection there's no single model to line up with.
            var instance = _assets.Length == 1 ? FindInstance(_assets[0]) : null;
            if (instance == null) return;

            _instance = instance.transform;
            // Unity merges a lone object into the model's root, so its Blender transform is part of the instance's own.
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(_assets[0]).transform;
            _assetToRoot = Matrix4x4.TRS(asset.localPosition, asset.localRotation, asset.localScale).inverse;

            if (SceneVisibilityManager.instance.IsHidden(instance)) return;
            SceneVisibilityManager.instance.Hide(instance, true);
            _hidden = instance;
        }

        void PlaceRoot(float unit)
        {
            var matrix = _instance != null ? _instance.localToWorldMatrix * _assetToRoot : Matrix4x4.identity;
            _root.transform.SetPositionAndRotation(matrix.GetPosition(), matrix.rotation);
            _root.transform.localScale = matrix.lossyScale * unit;
        }

        /// <summary>The selected instance of the model, else the first one in the active scene.</summary>
        static GameObject FindInstance(string assetPath)
        {
            bool IsInstance(GameObject go) =>
                PrefabUtility.IsAnyPrefabInstanceRoot(go) &&
                string.Equals(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go), assetPath, StringComparison.OrdinalIgnoreCase);

            var selected = Selection.activeGameObject;
            if (selected != null && selected.scene.IsValid() && IsInstance(selected)) return selected;

            return SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<Transform>())
                .Select(t => t.gameObject)
                .FirstOrDefault(IsInstance);
        }

        void UpdateMesh(BlenderMesh data)
        {
            if (!_meshes.TryGetValue(data.name, out var mesh) || mesh == null)
                _meshes[data.name] = mesh = new Mesh { name = data.name, hideFlags = HideFlags.DontSave };

            mesh.Clear();
            var vertices = Decode<Vector3>(data.v, 3);
            if (vertices.Length == 0) return;

            mesh.indexFormat = vertices.Length > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = vertices;
            mesh.normals = Decode<Vector3>(data.n, 3);
            var uvs = Decode<Vector2>(data.uv, 2);
            if (uvs.Length > 0) mesh.uv = uvs;

            mesh.subMeshCount = data.sub.Length;
            for (var i = 0; i < data.sub.Length; i++)
                mesh.SetTriangles(Decode<int>(data.sub[i], 1), i, false);
            if (uvs.Length > 0) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
        }

        void UpdateRenderer(GameObject go, BlenderObject data, BlenderMaterials materials)
        {
            if (!go.TryGetComponent<MeshFilter>(out var filter)) filter = go.AddComponent<MeshFilter>();
            if (!go.TryGetComponent<MeshRenderer>(out var renderer)) renderer = go.AddComponent<MeshRenderer>();
            _meshes.TryGetValue(data.name, out var mesh);
            filter.sharedMesh = mesh;

            var names = data.mats is { Length: > 0 } ? data.mats : new[] { "" };
            renderer.sharedMaterials = names.Select(n =>
            {
                var material = materials.Find(n, out _);
                return material != null ? material : DefaultMaterial;
            }).ToArray();
        }

        static Material DefaultMaterial
        {
            get
            {
                var pipeline = GraphicsSettings.currentRenderPipeline;
                return pipeline != null
                    ? pipeline.defaultMaterial
                    : AssetDatabase.GetBuiltinExtraResource<Material>("Default-Material.mat");
            }
        }

        /// <summary>Reads base64 data as an array of T, where T is <paramref name="components"/> 4-byte values.</summary>
        static T[] Decode<T>(string base64, int components) where T : unmanaged
        {
            if (string.IsNullOrEmpty(base64)) return Array.Empty<T>();
            var bytes = Convert.FromBase64String(base64);
            return System.Runtime.InteropServices.MemoryMarshal
                .Cast<byte, T>(bytes.AsSpan(0, bytes.Length - bytes.Length % (components * 4)))
                .ToArray();
        }
    }
}
