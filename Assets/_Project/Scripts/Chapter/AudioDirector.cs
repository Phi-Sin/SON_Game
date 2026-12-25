using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Phát nhạc nền (hòa dần khi đổi khu), tiếng môi trường và hiệu ứng theo khóa trong <see cref="AudioLibrarySO"/>.
    /// Thiếu file thì bỏ qua, không báo lỗi. Âm lượng lưu ở PlayerPrefs.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Current tự dọn qua OnDisable
    public class AudioDirector : MonoBehaviour
    {
        const int Voices = 14;
        const float Fade = 1.4f;
        static AudioDirector s_current;

        AudioSource[] _music, _ambience, _voices;
        AudioSource _blip;
        AudioClip _blipClip;
        int _m, _a, _v;
        string _musicKey, _ambienceKey;
        float _duck = 1f, _duckTarget = 1f;

        public static float Master { get => PlayerPrefs.GetFloat("son.vol.master", 1f); set => PlayerPrefs.SetFloat("son.vol.master", Mathf.Clamp01(value)); }
        public static float MusicVolume { get => PlayerPrefs.GetFloat("son.vol.music", 0.8f); set => PlayerPrefs.SetFloat("son.vol.music", Mathf.Clamp01(value)); }
        public static float SfxVolume { get => PlayerPrefs.GetFloat("son.vol.sfx", 0.9f); set => PlayerPrefs.SetFloat("son.vol.sfx", Mathf.Clamp01(value)); }

        float _master = 1f, _musicVol = 0.8f, _sfxVol = 0.9f;

        void Awake()
        {
            _music = Pair("Music");
            _ambience = Pair("Ambience");
            _voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++) _voices[i] = Source("Voice" + i, false);
            _blip = Source("Blip", false);
            _blip.volume = 1f;
            RefreshVolumes();
        }

        void OnEnable() => s_current = this;
        void OnDisable() { if (s_current == this) s_current = null; }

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
            d._m = Cross(d._music, d._m, Pick(key));
        }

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
            Mix(_music, _m, _musicVol * _master * _duck, dt);
            Mix(_ambience, _a, 0.7f * _sfxVol * _master, dt);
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
