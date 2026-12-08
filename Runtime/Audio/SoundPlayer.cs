using System.Collections.Generic;
using UnityEngine;

namespace StuMillman.Toolkit.Audio
{
    /// <summary>Pool of AudioSources used by <see cref="SoundCue"/>. Also usable directly for one-off clips.</summary>
    public static class SoundPlayer
    {
        /// <summary>Maximum simultaneous pooled sounds. When full, the oldest is stopped and reused.</summary>
        public static int MaxVoices = 32;

        static readonly List<AudioSource> Sources = new();
        static readonly Dictionary<AudioSource, float> Started = new();
        static Transform _root;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Sources.Clear();
            Started.Clear();
            _root = null;
        }

        static Transform Root
        {
            get
            {
                if (_root != null) return _root;
                var go = new GameObject("[Audio Pool]");
                Object.DontDestroyOnLoad(go);
                _root = go.transform;
                return _root;
            }
        }

        /// <summary>Plays a clip at a position (or 2D with spatialBlend 0).</summary>
        public static AudioSource PlayClip(AudioClip clip, Vector3 position, float volume = 1f, float spatialBlend = 1f)
        {
            if (clip == null) return null;
            var source = Acquire(null, position);
            source.clip = clip;
            source.volume = volume;
            source.pitch = 1f;
            source.spatialBlend = spatialBlend;
            source.outputAudioMixerGroup = null;
            source.loop = false;
            source.Play();
            return source;
        }

        /// <summary>
        /// Puts a pooled source back to the same settings a newly created one has, so nothing leaks from its
        /// previous use. Callers (PlayClip, SoundCue) then apply their own values.
        /// </summary>
        static void ResetToDefaults(AudioSource source)
        {
            source.clip = null;
            source.outputAudioMixerGroup = null;
            source.playOnAwake = false;
            source.loop = false;
            source.mute = false;
            source.bypassEffects = false;
            source.bypassListenerEffects = false;
            source.bypassReverbZones = false;
            source.ignoreListenerPause = false;
            source.ignoreListenerVolume = false;
            source.volume = 1f;
            source.pitch = 1f;
            source.priority = 128;
            source.panStereo = 0f;
            source.spatialBlend = 0f;
            source.reverbZoneMix = 1f;
            source.dopplerLevel = 0f; // pool default: no doppler on one-shots
            source.spread = 0f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 1f;
            source.maxDistance = 500f;
        }

        /// <summary>Gets a free AudioSource, placed at <paramref name="position"/> or attached to <paramref name="attach"/>.</summary>
        public static AudioSource Acquire(Transform attach, Vector3 position)
        {
            // Sources attached to destroyed objects are destroyed with them.
            if (Sources.RemoveAll(s => s == null) > 0)
            {
                var stale = new List<AudioSource>();
                foreach (var key in Started.Keys)
                    if (key == null) stale.Add(key);
                foreach (var key in stale) Started.Remove(key);
            }

            AudioSource source = null;
            foreach (var s in Sources)
            {
                if (!s.isPlaying)
                {
                    source = s;
                    break;
                }
            }

            if (source == null && Sources.Count >= MaxVoices)
            {
                var oldest = float.MaxValue;
                foreach (var s in Sources)
                {
                    if (Started.TryGetValue(s, out var t) && t < oldest)
                    {
                        oldest = t;
                        source = s;
                    }
                }

                if (source != null) source.Stop();
            }

            if (source == null)
            {
                var go = new GameObject("Sound");
                go.transform.SetParent(Root, false);
                source = go.AddComponent<AudioSource>();
                Sources.Add(source);
            }

            ResetToDefaults(source);
            source.transform.SetParent(attach != null ? attach : Root, false);
            source.transform.position = position;
            Started[source] = Time.unscaledTime;
            return source;
        }
    }
}
