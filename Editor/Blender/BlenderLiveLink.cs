using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace StuMillman.Toolkit.Editor.Blender
{
    /// <summary>
    /// Shows a live preview of open Blender files in the active scene, and imports exported models as soon as Blender
    /// saves them. Off by default. The setting is per user.
    /// </summary>
    [InitializeOnLoad]
    public static class BlenderLiveLink
    {
        const string EnabledKey = "StuMillman.Toolkit.BlenderLiveLink";
        const int Protocol = 1;

        static BlenderLiveLinkServer _server;
        static readonly Dictionary<int, BlenderPreview> Previews = new();
        static string _error;

        static BlenderLiveLink()
        {
            // After loading: settings and scenes aren't ready in a static constructor.
            EditorApplication.delayCall += Restart;
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            EditorApplication.quitting += Stop;
            EditorSceneManager.activeSceneChangedInEditMode += (_, _) => Resync();
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingEditMode) ClearPreviews();
                if (state == PlayModeStateChange.EnteredEditMode) Resync();
            };
        }

        public static bool Enabled
        {
            get => EditorPrefs.GetBool(EnabledKey, false);
            set
            {
                if (value == Enabled) return;
                EditorPrefs.SetBool(EnabledKey, value);
                Restart();
            }
        }

        public static string Status =>
            _error ?? (_server == null ? "Off" : _server.ClientCount == 0 ? "Waiting for Blender" : $"Connected to {_server.ClientCount} Blender file(s)");

        /// <summary>Starts listening again, e.g. after the port changed.</summary>
        public static void Restart()
        {
            Stop();
            if (!Enabled || Application.isBatchMode) return;

            var port = BlenderSyncSettings.instance.port;
            try
            {
                _server = new BlenderLiveLinkServer(port);
                EditorApplication.update += Update;
            }
            catch (SocketException e)
            {
                _error = $"Can't use port {port}: {e.Message}";
                Debug.LogWarning($"[Toolkit] Blender live link: {_error}. Is another Unity project using it? Change it in Project Settings > Toolkit > Blender Sync.");
            }
        }

        static void Stop()
        {
            EditorApplication.update -= Update;
            _server?.Dispose();
            _server = null;
            _error = null;
            ClearPreviews();
            Previews.Clear();
        }

        static void ClearPreviews()
        {
            foreach (var preview in Previews.Values)
                preview.Clear();
        }

        static void Resync()
        {
            ClearPreviews();
            _server?.SendToAll("{\"t\":\"resync\"}");
        }

        static void Update()
        {
            if (_server.Received.IsEmpty || EditorApplication.isCompiling || EditorApplication.isUpdating) return;

            BlenderMaterials materials = null;
            while (_server != null && _server.Received.TryDequeue(out var item))
            {
                try
                {
                    Handle(item.client, item.line, ref materials);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }

            SceneView.RepaintAll();
            EditorApplication.QueuePlayerLoopUpdate();
        }

        static void Handle(int client, string line, ref BlenderMaterials materials)
        {
            if (line == null)
            {
                if (Previews.Remove(client, out var closed)) closed.Clear();
                return;
            }

            BlenderMessage message;
            try { message = JsonUtility.FromJson<BlenderMessage>(line); }
            catch (ArgumentException) { message = null; }

            if (!Previews.TryGetValue(client, out var preview))
            {
                // Anything that doesn't introduce itself isn't the add-on (a browser could reach this port, for example).
                if (message is { t: "hello", protocol: Protocol })
                {
                    Previews[client] = new BlenderPreview(message.name, message.assets);
                    return;
                }

                if (message is { t: "hello" })
                    Debug.LogWarning("[Toolkit] The Blender add-on doesn't match this Toolkit version. Reinstall it from Tools > Toolkit > Blender Sync.");
                _server.Disconnect(client);
                return;
            }

            switch (message?.t)
            {
                case "update" when !EditorApplication.isPlayingOrWillChangePlaymode:
                    materials ??= new BlenderMaterials(BlenderSyncSettings.instance);
                    preview.Apply(message, materials);
                    break;
                case "saved":
                    preview.Clear();
                    if (!EditorApplication.isPlayingOrWillChangePlaymode && message.assets.Any(BlenderSyncSettings.instance.IsSynced))
                        AssetDatabase.Refresh();
                    break;
            }
        }
    }
}
