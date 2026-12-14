using UnityEngine;

namespace Audio
{
    public class Skill : MonoBehaviour
    {
        public static Skill Instance { get; private set; }

        private static readonly System.Random _rng = new System.Random();

        [Header("Clips")]
        [SerializeField] private AudioClip[] _laserClips;
        [SerializeField] private AudioClip[] _bombClips;
        [SerializeField] private AudioClip _oilProjClip;
        [SerializeField] private AudioClip[] _oilTriggerClips;

        [Header("Settings")]
        [SerializeField, Range(0f, 1f)] private float _volume = 0.8f;
        [SerializeField] private float _minDistance = 3f;
        [SerializeField] private float _maxDistance = 35f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void PlayLaser(Vector3 position)
        {
            PlayRandomClip(_laserClips, position);
        }

        public void PlayBomb(Vector3 position)
        {
            PlayRandomClip(_bombClips, position);
        }

        public void PlayOilDrop(Vector3 position)
        {
            PlayClip(_oilProjClip, position);
        }

        public void PlayOilTrigger(Vector3 position)
        {
            PlayRandomClip(_oilTriggerClips, position);
        }

        private void PlayRandomClip(AudioClip[] clips, Vector3 position)
        {
            if (clips == null || clips.Length == 0) return;

            AudioClip clip = clips[_rng.Next(0, clips.Length)];
            PlayClip(clip, position);
        }

        private void PlayClip(AudioClip clip, Vector3 position)
        {
            if (clip == null) return;

            GameObject soundObj = new GameObject("SkillAudio");
            soundObj.transform.position = position;

            AudioSource source = soundObj.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = _volume * AudioSettings.SkillVolume;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = _minDistance;
            source.maxDistance = _maxDistance;
            source.pitch = Random.Range(0.95f, 1.05f);
            source.Play();

            Destroy(soundObj, clip.length + 0.1f);
        }
    }
}