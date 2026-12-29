using SON.Core;
using SON.Combat;
using SON.Player;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Bình Nhựa Hoa: bấm R uống, hồi máu sau một nhịp ngắn (trúng đòn thì hụt). Nạp đầy ở Đài Hoa Nhụy.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public class FlaskBelt : MonoBehaviour
    {
        public static int Count { get; private set; }
        public static bool Drinking { get; private set; }
        PlayerHealth _health;
        float _t;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Count = 3; Drinking = false; }

        public static void Refill() => Count = WorldState.Data.flaskMax;

        void Awake() => _health = GetComponent<PlayerHealth>();
        void OnEnable() { _health.Damaged += OnHurt; }
        void OnDisable() { _health.Damaged -= OnHurt; Drinking = false; }
        void OnHurt(float a) { Drinking = false; }

        void Update()
        {
            if (Drinking)
            {
                if (_health.IsDead) { Drinking = false; return; }
                if ((_t -= Time.deltaTime) > 0f) return;
                Drinking = false;
                Count--;
                float heal = ChapterContentSO.Current.flaskHeal * (1f + Loadout.Perk(ElementType.Moc));
                _health.Vitals.Heal(heal);
                DamageNumbers.Spawn(_health.Center + Vector2.up * 1.4f, heal, new Color(0.96f, 0.55f, 0.75f), false, '+');
                VfxPool.Play(SpriteBankSO.Fx("react_bloom"), _health.Center, false, 0f, _health.transform);
                AudioDirector.Play("flask_heal");
                return;
            }
            if (PlayerControl.Blocked || _health.IsDead || Time.timeScale <= 0f || !GameInput.Flask) return;
            if (Count <= 0) { ChapterUI.Toast("Hết Bình Nhựa Hoa. Tìm Đài Hoa Nhụy để nạp lại"); return; }
            if (_health.Vitals.Hp >= _health.Vitals.MaxHp - 0.5f) return;
            Drinking = true;
            _t = ChapterContentSO.Current.flaskTime;
            AudioDirector.Play("flask_drink");
        }
    }
}
