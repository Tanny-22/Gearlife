using System;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace DivingInBangkok
{
    public sealed class CarMusicPlayer : MonoBehaviour
    {
        private enum Playback { Stopped, Playing, Paused }

        [Serializable] private sealed class Track
        {
            public string title;
            public AudioClip clip;
        }

        [SerializeField] private Track[] playlist;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private Text trackName;
        [SerializeField] private Text playLabel;
        [SerializeField] private Text muteLabel;
        [SerializeField] private Slider volumeSlider;
        private Playback playback;
        private bool canResume;

        public int CurrentTrack { get; private set; } = -1;

        private void Awake()
        {
            if (!source || !mixer || !trackName || !playLabel || !muteLabel || !volumeSlider)
            {
                Debug.LogError("Taxi music references are incomplete.", this);
                enabled = false;
                return;
            }
            source.playOnAwake = false;
            source.loop = false;
            SelectOffset(1);
        }

        private void LateUpdate()
        {
            if (playback == Playback.Playing && !source.isPlaying && source.timeSamples == 0)
                SelectOffset(1);

            bool muted = SettingsService.Current.musicMuted;
            if (source.mute != muted) source.mute = muted;
            volumeSlider.SetValueWithoutNotify(SettingsService.Current.music);
            SetLabel(muteLabel, muted ? "UNMUTE" : "MUTE");
        }

        public void PlayPause()
        {
            if (CurrentTrack < 0) return;
            if (playback == Playback.Playing)
            {
                source.Pause();
                playback = Playback.Paused;
                canResume = true;
            }
            else
            {
                if (canResume) source.UnPause();
                else source.Play();
                playback = Playback.Playing;
                canResume = false;
            }
            RefreshLabels();
        }

        public void Stop()
        {
            source.Stop();
            playback = Playback.Stopped;
            canResume = false;
            RefreshLabels();
        }

        public void NextTrack() => SelectOffset(1);
        public void PreviousTrack() => SelectOffset(-1);

        private void SelectOffset(int direction)
        {
            int count = playlist?.Length ?? 0;
            for (int i = 1; i <= count; i++)
            {
                int origin = CurrentTrack >= 0 ? CurrentTrack : direction > 0 ? -1 : 0;
                int index = (origin + direction * i + count) % count;
                Track track = playlist[index];
                if (track == null || !track.clip) continue;

                source.Stop();
                CurrentTrack = index;
                source.clip = track.clip;
                canResume = false;
                if (playback == Playback.Playing) source.Play();
                RefreshLabels();
                return;
            }
            CurrentTrack = -1;
            Stop();
        }

        public void SetVolume(float value)
        {
            SettingsService.Current.music = Mathf.Clamp01(value);
            SettingsService.ApplyMixer(mixer);
            SettingsService.Save();
        }

        public void ToggleMute()
        {
            SettingsService.Current.musicMuted = !SettingsService.Current.musicMuted;
            source.mute = SettingsService.Current.musicMuted;
            SettingsService.ApplyMixer(mixer);
            SettingsService.Save(true);
            SetLabel(muteLabel, source.mute ? "UNMUTE" : "MUTE");
        }

        private void RefreshLabels()
        {
            string title = CurrentTrack >= 0 ? playlist[CurrentTrack].title : string.Empty;
            if (string.IsNullOrWhiteSpace(title)) title = source.clip ? source.clip.name : "NO TRACK";
            SetLabel(trackName, title);
            SetLabel(playLabel, playback == Playback.Playing ? "PAUSE" : "PLAY");
        }

        private static void SetLabel(Text label, string value)
        {
            if (label.text != value) label.text = value;
        }
    }
}
