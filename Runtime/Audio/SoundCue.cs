using UnityEngine;
using UnityEngine.Audio;

namespace StuMillman.Toolkit.Audio
{
    /// <summary>
    /// A sound with random clip, volume and pitch variation, played through a pooled AudioSource.
    /// <code>
    /// [SerializeField] SoundCue footstep;
    /// footstep.Play(transform.position);
    /// </code>
    /// </summary>
    [CreateAssetMenu(menuName = "Toolkit/Sound Cue", fileName = "SFX_New")]
    public class SoundCue : ScriptableObject
    {
        [Tooltip("One is picked at random each time.")]
        public AudioClip[] clips = System.Array.Empty<AudioClip>();

        [Tooltip("Don't play the same clip twice in a row (when there is more than one).")]
        public bool avoidRepeat = true;

        [Tooltip("Random volume between X and Y.")]
        public Vector2 volume = new(0.9f, 1f);

        [Tooltip("Random pitch between X and Y.")]
        public Vector2 pitch = new(0.95f, 1.05f);

        [Tooltip("0 = 2D, 1 = fully 3D. Play() without a position always plays 2D.")]
        [Range(0f, 1f)] public float spatialBlend = 1f;

        [Tooltip("3D: full volume within this distance.")]
        [Min(0.01f)] public float minDistance = 1f;

        [Tooltip("3D: inaudible beyond this distance.")]
        [Min(0.1f)] public float maxDistance = 30f;

        [Tooltip("Mixer group to output to (e.g. SFX). Optional.")]
        public AudioMixerGroup output;

        [Tooltip("Minimum seconds between plays. 0 = no limit.")]
        [Min(0f)] public float cooldown;

        [Tooltip("Lower plays first when voices run out (0-256, like AudioSource.priority).")]
        [Range(0, 256)] public int priority = 128;

        [System.NonSerialized] int _lastClip = -1;
        [System.NonSerialized] float _lastPlayed = float.NegativeInfinity;

        /// <summary>Plays in 2D (UI, music stingers).</summary>
        public AudioSource Play() => PlayInternal(null, null, force2D: true);

        /// <summary>Plays at a world position.</summary>
        public AudioSource Play(Vector3 position) => PlayInternal(position, null, force2D: false);

        /// <summary>Plays attached to a transform, so it follows it (e.g. an engine or a voice line).</summary>
        public AudioSource PlayAttached(Transform target) =>
            target == null ? null : PlayInternal(target.position, target, force2D: false);

        /// <summary>Picks the next clip (random, avoiding repeats). Null if there are none.</summary>
        public AudioClip NextClip()
        {
            if (clips == null || clips.Length == 0) return null;
            if (clips.Length == 1) return clips[0];

            int index;
            do index = Random.Range(0, clips.Length);
            while (avoidRepeat && index == _lastClip);
            _lastClip = index;
            return clips[index];
        }

        AudioSource PlayInternal(Vector3? position, Transform attach, bool force2D)
        {
            var now = Time.unscaledTime;
            if (_lastPlayed > now) _lastPlayed = float.NegativeInfinity; // new play session
            if (cooldown > 0f && now - _lastPlayed < cooldown) return null;

            var clip = NextClip();
            if (clip == null) return null;
            _lastPlayed = now;

            var source = SoundPlayer.Acquire(attach, position ?? Vector3.zero);
            source.clip = clip;
            source.outputAudioMixerGroup = output;
            source.volume = Random.Range(volume.x, volume.y);
            source.pitch = Random.Range(pitch.x, pitch.y);
            source.spatialBlend = force2D ? 0f : spatialBlend;
            source.minDistance = minDistance;
            source.maxDistance = maxDistance;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.priority = priority;
            source.loop = false;
            source.Play();
            return source;
        }
    }
}
