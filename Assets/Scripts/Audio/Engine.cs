using System.Collections.Generic;
using UnityEngine;

namespace Audio
{
    public class Engine : MonoBehaviour
    {
        private static readonly System.Random _rng = new System.Random();

        [SerializeField] private AudioClip[] _clips;
        [SerializeField] private float _maxSpeed = 36f;
        [SerializeField] private float _fadeSpeed = 3f;
        [SerializeField] private float _idleVolume = 0.85f;
        [SerializeField] private float _otherMaxVolume = 0.3f;
        [SerializeField] private float _minDistance = 2f;
        [SerializeField] private float _maxDistance = 25f;

        private Rigidbody _rb;
        private AudioSource _idleSource;
        private AudioSource _lowSource;
        private AudioSource _midSource;
        private AudioSource _highSource;
        private AudioSource _limiterSource;

        private void Start()
        {
            _rb = GetComponent<Rigidbody>();

            int carIndex = _rng.Next(0, 5);
            string prefix = carIndex + "_";

            List<AudioClip> lowClips = new List<AudioClip>();
            List<AudioClip> midClips = new List<AudioClip>();
            List<AudioClip> highClips = new List<AudioClip>();

            foreach (AudioClip clip in _clips)
            {
                if (clip == null || !clip.name.StartsWith(prefix)) continue;

                if (clip.name.Contains("_idle_"))
                    _idleSource = CreateSource(clip, 0.35f);
                else if (clip.name.Contains("_low_"))
                    lowClips.Add(clip);
                else if (clip.name.Contains("_mid_"))
                    midClips.Add(clip);
                else if (clip.name.Contains("_high_"))
                    highClips.Add(clip);
                else if (clip.name.Contains("_limiter_"))
                    _limiterSource = CreateSource(clip, 0f);
            }

            if (lowClips.Count > 0)
                _lowSource = CreateSource(lowClips[_rng.Next(0, lowClips.Count)], 0f);

            if (midClips.Count > 0)
                _midSource = CreateSource(midClips[_rng.Next(0, midClips.Count)], 0f);

            if (highClips.Count > 0)
                _highSource = CreateSource(highClips[_rng.Next(0, highClips.Count)], 0f);
            else if (midClips.Count > 0)
                _highSource = CreateSource(midClips[_rng.Next(0, midClips.Count)], 0f);
        }

        private AudioSource CreateSource(AudioClip clip, float startVolume)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = _minDistance;
            source.maxDistance = _maxDistance;
            source.volume = startVolume;
            source.Play();
            return source;
        }

        private void Update()
        {
            float speed = _rb.linearVelocity.magnitude;
            float ratio = Mathf.Clamp01(speed / _maxSpeed);

            float lowTarget = 0f;
            float midTarget = 0f;
            float highTarget = 0f;
            float limiterTarget = 0f;

            if (ratio > 0.05f && ratio <= 0.35f)
                lowTarget = _otherMaxVolume * ratio;
            else if (ratio > 0.35f && ratio <= 0.65f)
                midTarget = _otherMaxVolume * ratio;
            else if (ratio > 0.65f && ratio <= 0.9f)
                highTarget = _otherMaxVolume * ratio;
            else if (ratio > 0.9f)
                limiterTarget = _otherMaxVolume * ratio;

            UpdateSource(_idleSource, Mathf.Lerp(0.35f, _idleVolume, ratio), Mathf.Lerp(0.9f, 1.3f, ratio));
            UpdateSource(_lowSource, lowTarget, Mathf.Lerp(0.9f, 1.15f, ratio));
            UpdateSource(_midSource, midTarget, Mathf.Lerp(0.9f, 1.15f, ratio));
            UpdateSource(_highSource, highTarget, Mathf.Lerp(0.9f, 1.15f, ratio));
            UpdateSource(_limiterSource, limiterTarget, Mathf.Lerp(0.95f, 1.1f, ratio));
        }

        private void UpdateSource(AudioSource source, float targetVolume, float targetPitch)
        {
            if (source == null) return;

            float scaledVolume = targetVolume * AudioSettings.EngineVolume;
            source.volume = Mathf.Lerp(source.volume, scaledVolume, Time.deltaTime * _fadeSpeed);
            source.pitch = Mathf.Lerp(source.pitch, targetPitch, Time.deltaTime * _fadeSpeed);
        }
    }
}