// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.Core
{
    [RequireComponent(typeof(AudioSource))]
    public class SimpleMusicPlayer : MonoBehaviour
    {
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private List<AudioClip> tracks = new List<AudioClip>();
        [SerializeField] private float volume = 0.6f;
        [SerializeField] private float crossfadeDuration = 0.5f;
        [SerializeField] private bool playOnStart = true;
        [SerializeField] private bool loopTracks = true;

        private int _currentIndex;
        private bool _isMuted;
        private Coroutine _fadeRoutine;

        public int CurrentIndex => _currentIndex;
        public bool IsMuted => _isMuted;

        private void Reset()
        {
            musicSource = GetComponent<AudioSource>();
        }

        private void Awake()
        {
            if (musicSource == null)
            {
                musicSource = GetComponent<AudioSource>();
            }

            musicSource.loop = loopTracks;
            musicSource.playOnAwake = false;
            musicSource.volume = _isMuted ? 0f : Mathf.Clamp01(volume);
        }

        private void Start()
        {
            if (playOnStart && tracks.Count > 0)
            {
                PlayTrack(0, instant: true);
            }
        }

        public void PlayTrack(int index, bool instant = false)
        {
            if (tracks == null || tracks.Count == 0)
            {
                return;
            }

            _currentIndex = ((index % tracks.Count) + tracks.Count) % tracks.Count;
            AudioClip nextClip = tracks[_currentIndex];
            if (nextClip == null)
            {
                return;
            }

            if (_fadeRoutine != null)
            {
                StopCoroutine(_fadeRoutine);
                _fadeRoutine = null;
            }

            if (instant || crossfadeDuration <= 0.01f || !musicSource.isPlaying)
            {
                musicSource.clip = nextClip;
                musicSource.volume = _isMuted ? 0f : Mathf.Clamp01(volume);
                musicSource.Play();
            }
            else
            {
                _fadeRoutine = StartCoroutine(SwitchTrackRoutine(nextClip));
            }
        }

        public void NextTrack()
        {
            PlayTrack(_currentIndex + 1);
        }

        public void PreviousTrack()
        {
            PlayTrack(_currentIndex - 1);
        }

        public void SetVolume(float newVolume)
        {
            volume = Mathf.Clamp01(newVolume);
            if (!_isMuted && musicSource != null && _fadeRoutine == null)
            {
                musicSource.volume = volume;
            }
        }

        public void SetMuted(bool muted)
        {
            _isMuted = muted;
            if (musicSource != null)
            {
                musicSource.volume = _isMuted ? 0f : Mathf.Clamp01(volume);
            }
        }

        private IEnumerator SwitchTrackRoutine(AudioClip nextClip)
        {
            float targetVol = _isMuted ? 0f : Mathf.Clamp01(volume);
            float halfTime = crossfadeDuration * 0.5f;
            float startVol = musicSource.volume;
            float t = 0f;

            while (t < halfTime)
            {
                t += Time.unscaledDeltaTime;
                musicSource.volume = Mathf.Lerp(startVol, 0f, Mathf.Clamp01(t / halfTime));
                yield return null;
            }

            musicSource.clip = nextClip;
            musicSource.Play();

            t = 0f;
            while (t < halfTime)
            {
                t += Time.unscaledDeltaTime;
                musicSource.volume = Mathf.Lerp(0f, targetVol, Mathf.Clamp01(t / halfTime));
                yield return null;
            }

            musicSource.volume = targetVol;
            _fadeRoutine = null;
        }
    }
}