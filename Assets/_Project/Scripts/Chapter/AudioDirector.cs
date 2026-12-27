using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Phát nhạc nền (hòa dần khi đổi khu), tiếng môi trường, hiệu ứng và lồng tiếng theo khóa trong <see cref="AudioLibrarySO"/>.
    /// Mỗi bản nhạc có tối đa ba lớp chạy cùng nhịp: nền, <c>_combat</c> (to dần khi quái đuổi) và <c>_restored</c> (vùng đã khôi phục).
    /// Thiếu file thì bỏ qua, không báo lỗi. Âm lượng lưu ở PlayerPrefs.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Current tự dọn qua OnDisable
    public class AudioDirector : MonoBehaviour
    {
        const int Voices = 14;
        const float Fade = 1.4f;
        static AudioDirector s_current;

        /// <summary>Một bản nhạc: ba lớp phát cùng một mốc đồng hồ âm thanh nên không lệch nhịp.</summary>
        class Deck { public readonly AudioSource[] S = new AudioSource[Layers]; public readonly float[] Mix = new float[Layers]; public float Gain; }
        const int Layers = 3;
        const float CombatIn = 0.7f, CombatOut = 3.5f, CombatHold = 3f, DiveCutoff = 750f, OpenCutoff = 22000f;
        readonly Deck[] _decks = new Deck[2];
        AudioLowPassFilter[] _dive;
        AudioSource[] _ambience, _voices;
        AudioSource _blip, _speech;
        float _threatUntil, _cutoff = OpenCutoff;
        AudioClip _blipClip;
        int _m, _a, _v;
        string _musicKey, _ambienceKey;
        float _duck = 1f, _duckTarget = 1f, _talk = 1f;

        public static float Master { get => PlayerPrefs.GetFloat("son.vol.master", 1f); set => PlayerPrefs.SetFloat("son.vol.master", Mathf.Clamp01(value)); }
        public static float MusicVolume { get => PlayerPrefs.GetFloat("son.vol.music", 0.8f); set => PlayerPrefs.SetFloat("son.vol.music", Mathf.Clamp01(value)); }
        public static float SfxVolume { get => PlayerPrefs.GetFloat("son.vol.sfx", 0.9f); set => PlayerPrefs.SetFloat("son.vol.sfx", Mathf.Clamp01(value)); }

        public static float VoiceVolume { get => PlayerPrefs.GetFloat("son.vol.voice", 0.9f); set => PlayerPrefs.SetFloat("son.vol.voice", Mathf.Clamp01(value)); }

        float _master = 1f, _musicVol = 0.8f, _sfxVol = 0.9f, _voiceVol = 0.9f;

        void Awake()
        {
            _dive = new AudioLowPassFilter[2 * Layers + 2];
            for (int d = 0; d < 2; d++)
            {
                _decks[d] = new Deck();
                for (int l = 0; l < Layers; l++) { _decks[d].S[l] = Source("Music" + d + l, true); _dive[d * Layers + l] = Filter(_decks[d].S[l]); }
            }
            _ambience = Pair("Ambience");
            for (int i = 0; i < 2; i++) _dive[2 * Layers + i] = Filter(_ambience[i]);
            _voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++) _voices[i] = Source("Voice" + i, false);
            _blip = Source("Blip", false);
            _blip.volume = 1f;
            _speech = Source("Speech", false);
            RefreshVolumes();
        }

        void OnEnable() => s_current = this;
        void OnDisable() { if (s_current == this) s_current = null; Restored = Underwater = false; }

        static AudioLowPassFilter Filter(AudioSource s)
        {
            var f = s.gameObject.AddComponent<AudioLowPassFilter>();
            f.cutoffFrequency = OpenCutoff;
            f.enabled = false;
            return f;
        }

        AudioSource[] Pair(string n) => new[] { Source(n + "A", true), Source(n + "B", true) };

        AudioSource Source(string n, bool loop)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.volume = 0f;
            return s;
        }

        public static void RefreshVolumes()
        {
            if (s_current == null) return;
            s_current._master = Master;
            s_current._musicVol = MusicVolume;
            s_current._sfxVol = SfxVolume;
            s_current._voiceVol = VoiceVolume;
        }

        static AudioClip Pick(string key)
        {
            ChapterContentSO c = ChapterContentSO.Current;
            AudioClip[] set = c != null && c.audio != null ? c.audio.Get(key) : null;
            return set == null ? null : set[set.Length == 1 ? 0 : Random.Range(0, set.Length)];
        }

        /// <summary>Đổi nhạc nền; khóa rỗng hoặc thiếu file thì nhạc tắt dần.</summary>
        public static void PlayMusic(string key)
        {
            AudioDirector d = s_current;
            if (d == null || d._musicKey == key) return;
            d._musicKey = key;
            d._m = 1 - d._m;
            Deck n = d._decks[d._m];
            n.Gain = 0f;
            double at = AudioSettings.dspTime + 0.12;
            for (int l = 0; l < Layers; l++)
            {
                AudioClip c = string.IsNullOrEmpty(key) ? null : Pick(l == 0 ? key : key + (l == 1 ? "_combat" : "_restored"));
                n.S[l].Stop();
                n.S[l].clip = c;
                n.S[l].volume = 0f;
                n.Mix[l] = l == 0 || (l == 2 && Restored) ? 1f : 0f;
                if (c != null) n.S[l].PlayScheduled(at);
            }
        }

        public static string MusicKey => s_current != null ? s_current._musicKey : null;
        /// <summary>Vùng đang đứng đã khôi phục: bật lớp nhạc thứ ba.</summary>
        public static bool Restored { get; set; }
        /// <summary>SON đang ở dưới nước: nhạc và tiếng nền nghe đục đi.</summary>
        public static bool Underwater { get; set; }
        /// <summary>Có quái đang đuổi hoặc phòng đang khóa: giữ lớp nhạc đánh nhau thêm vài giây.</summary>
        public static void Threat() { if (s_current != null) s_current._threatUntil = Time.unscaledTime + CombatHold; }
        /// <summary>Độ to hiện tại của lớp nhạc đánh nhau (0..1).</summary>
        public static float CombatMix => s_current != null ? s_current._decks[s_current._m].Mix[1] : 0f;

        /// <summary>Đọc một câu thoại. Trả về độ dài (giây); không có file hoặc đã tắt lồng tiếng thì 0.</summary>
        public static float Speak(string key)
        {
            AudioDirector d = s_current;
            if (d == null) return 0f;
            d._speech.Stop();
            AudioClip c = d._voiceVol * d._master > 0.001f ? Pick(key) : null;
            d._speech.clip = c;
            if (c == null) return 0f;
            d._speech.volume = d._voiceVol * d._master;
            d._speech.Play();
            return c.length;
        }
        public static void Hush() { if (s_current != null) s_current._speech.Stop(); }
        public static bool Speaking => s_current != null && s_current._speech.isPlaying;

        public static void PlayAmbience(string key)
        {
            AudioDirector d = s_current;
            if (d == null || d._ambienceKey == key) return;
            d._ambienceKey = key;
            d._a = Cross(d._ambience, d._a, Pick(key));
        }

        static int Cross(AudioSource[] pair, int current, AudioClip next)
        {
            int n = 1 - current;
            pair[n].clip = next;
            pair[n].volume = 0f;
            if (next != null) pair[n].Play(); else pair[n].Stop();
            return n;
        }

        /// <summary>Nhạc nhỏ lại lúc hội thoại / tạm dừng.</summary>
        public static void Duck(bool on) { if (s_current != null) s_current._duckTarget = on ? 0.45f : 1f; }

        /// <summary>Phát một hiệu ứng theo khóa; xa SON thì nhỏ dần.</summary>
        public static void Play(string key, float volume = 1f, float pitchJitter = 0.06f)
        {
            AudioDirector d = s_current;
            if (d == null) return;
            AudioClip c = Pick(key);
            if (c == null) return;
            AudioSource s = d._voices[d._v];
            d._v = (d._v + 1) % Voices;
            s.clip = c;
            s.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            s.volume = volume * d._sfxVol * d._master;
            s.Play();
        }

        /// <summary>Tiếng tít của một ký tự hội thoại, phát chồng lên nhau bằng PlayOneShot. Cao độ riêng cho từng nhân vật.</summary>
        public static void Blip(float pitch, float volume)
        {
            AudioDirector d = s_current;
            if (d == null) return;
            if (d._blipClip == null) d._blipClip = Pick("ui_talk");
            if (d._blipClip == null) return;
            d._blip.pitch = pitch;
            d._blip.PlayOneShot(d._blipClip, volume * d._sfxVol * d._master);
        }

        /// <summary>Như <see cref="Play"/> nhưng chọn được cao độ (chuông câu đố).</summary>
        public static void Tone(string key, float pitch, float volume = 1f)
        {
            Play(key, volume, 0f);
            AudioDirector d = s_current;
            if (d != null) d._voices[(d._v + Voices - 1) % Voices].pitch = pitch;
        }

        public static void PlayAt(string key, Vector2 at, float volume = 1f)
        {
            Combat.PlayerHealth p = Combat.PlayerHealth.Current;
            float k = p == null ? 1f : Mathf.Clamp01(1.25f - (p.Center - at).magnitude / 40f);
            if (k > 0.02f) Play(key, volume * k);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _duck = Mathf.MoveTowards(_duck, _duckTarget, dt * 2f);
            _talk = Mathf.MoveTowards(_talk, _speech.isPlaying ? 0.62f : 1f, dt * 2.5f);
            float music = _musicVol * _master * Mathf.Min(_duck, _talk);
            bool fight = Time.unscaledTime < _threatUntil;
            for (int i = 0; i < 2; i++)
            {
                Deck k = _decks[i];
                bool on = i == _m;
                k.Gain = Mathf.MoveTowards(k.Gain, on ? 1f : 0f, dt / Fade);
                k.Mix[1] = Mathf.MoveTowards(k.Mix[1], fight ? 1f : 0f, dt / (fight ? CombatIn : CombatOut));
                k.Mix[2] = Mathf.MoveTowards(k.Mix[2], Restored ? 1f : 0f, dt / CombatOut);
                for (int l = 0; l < Layers; l++)
                {
                    if (k.S[l].clip == null) continue;
                    k.S[l].volume = music * k.Gain * k.Mix[l];
                    if (!on && k.Gain <= 0f) { k.S[l].Stop(); k.S[l].clip = null; }
                }
            }
            Mix(_ambience, _a, 0.7f * _sfxVol * _master, dt);
            float cut = Underwater ? DiveCutoff : OpenCutoff;
            if (_cutoff != cut)
            {
                _cutoff = Mathf.Abs(Mathf.Log(cut / _cutoff)) < 0.02f ? cut : _cutoff * Mathf.Exp(Mathf.Log(cut / _cutoff) * Mathf.Min(1f, dt * 7f));
                foreach (AudioLowPassFilter f in _dive) { f.enabled = _cutoff < OpenCutoff; f.cutoffFrequency = _cutoff; }
            }
        }

        static void Mix(AudioSource[] pair, int on, float volume, float dt)
        {
            for (int i = 0; i < 2; i++)
            {
                float target = i == on ? volume : 0f;
                pair[i].volume = Mathf.MoveTowards(pair[i].volume, target, dt / Fade);
                if (i != on && pair[i].volume <= 0f && pair[i].isPlaying) pair[i].Stop();
            }
        }
    }
}
