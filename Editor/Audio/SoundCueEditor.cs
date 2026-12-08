using StuMillman.Toolkit.Audio;
using UnityEditor;
using UnityEngine;

namespace StuMillman.Toolkit.Editor.Audio
{
    /// <summary>Sound Cue inspector with a Play button that previews a random clip, volume and pitch.</summary>
    [CustomEditor(typeof(SoundCue)), CanEditMultipleObjects]
    class SoundCueEditor : UnityEditor.Editor
    {
        static AudioSource _preview;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("▶ Play", GUILayout.Height(24)))
                    Preview((SoundCue)target);
                if (GUILayout.Button("■ Stop", GUILayout.Height(24), GUILayout.Width(70)) && _preview != null)
                    _preview.Stop();
            }

            var cue = (SoundCue)target;
            if (cue.clips == null || cue.clips.Length == 0)
                EditorGUILayout.HelpBox("Add at least one clip.", MessageType.Warning);
        }

        static void Preview(SoundCue cue)
        {
            var clip = cue.NextClip();
            if (clip == null) return;

            if (_preview == null)
            {
                var go = EditorUtility.CreateGameObjectWithHideFlags("SoundCue Preview", HideFlags.HideAndDontSave, typeof(AudioSource));
                _preview = go.GetComponent<AudioSource>();
                _preview.playOnAwake = false;
            }

            _preview.Stop();
            _preview.clip = clip;
            _preview.outputAudioMixerGroup = cue.output;
            _preview.volume = Random.Range(cue.volume.x, cue.volume.y);
            _preview.pitch = Random.Range(cue.pitch.x, cue.pitch.y);
            _preview.spatialBlend = 0f;
            _preview.Play();
        }

        void OnDisable()
        {
            if (_preview != null) _preview.Stop();
        }
    }
}
