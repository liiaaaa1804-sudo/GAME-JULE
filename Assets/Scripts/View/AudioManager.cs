using System;
using UnityEngine;

namespace ChessMaster.View
{
    /// <summary>Efek suara yang disintesis lewat kode sehingga tidak memerlukan file audio.</summary>
    public sealed class AudioManager : MonoBehaviour
    {
        private const int Rate = 44100;
        private AudioSource source;
        private AudioClip select, move, capture, check, win;

        public bool Muted;

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            var noise = new System.Random(7);

            select = Make("Select", 0.06f, t => Tone(720, t) * Decay(t, 70) * 0.25f);
            move = Make("Move", 0.18f, t => Knock(t, noise));
            capture = Make("Capture", 0.30f, t => Knock(t, noise) + (t > 0.08f ? Knock(t - 0.08f, noise) * 1.2f : 0f));
            check = Make("Check", 0.40f, t => (t < 0.18f ? Tone(660, t) : Tone(880, t)) * Decay(t % 0.18f, 10) * 0.35f);
            win = Make("Win", 1.3f, t =>
            {
                float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
                int i = Math.Min(3, (int)(t / 0.18f));
                float local = t - i * 0.18f;
                return (Tone(notes[i], t) + 0.3f * Tone(notes[i] * 2, t)) * Decay(local, i == 3 ? 3 : 7) * 0.3f;
            });
        }

        private static float Tone(float frequency, float t) { return Mathf.Sin(2f * Mathf.PI * frequency * t); }
        private static float Decay(float t, float speed) { return Mathf.Exp(-speed * t); }

        private static float Knock(float t, System.Random noise)
        {
            float wood = Tone(170, t) * Decay(t, 35) * 0.6f + Tone(430, t) * Decay(t, 60) * 0.25f;
            float click = ((float)noise.NextDouble() * 2f - 1f) * Decay(t, 250) * 0.35f;
            return wood + click;
        }

        private static AudioClip Make(string name, float seconds, Func<float, float> wave)
        {
            var data = new float[(int)(seconds * Rate)];
            for (int i = 0; i < data.Length; i++)
            {
                float fade = Mathf.Min(1f, (data.Length - i) / 400f);
                data[i] = Mathf.Clamp(wave((float)i / Rate) * fade, -1f, 1f);
            }
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void Play(AudioClip clip)
        {
            if (!Muted) source.PlayOneShot(clip);
        }

        public void PlaySelect() { Play(select); }
        public void PlayMove() { Play(move); }
        public void PlayCapture() { Play(capture); }
        public void PlayCheck() { Play(check); }
        public void PlayWin() { Play(win); }
    }
}
