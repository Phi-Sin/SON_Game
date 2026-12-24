using SON.Combat;
using SON.Player;
using SON.VFX;
using UnityEngine;

namespace SON.Enemies
{
    /// <summary>
    /// Đi lại tự do (bật bằng <see cref="EnemyDefinitionSO.roams"/>): quái không có chỗ gốc để quay về. Nó tự đi, nghỉ, ngó quanh, nhảy bậc và khe,
    /// thả mình xuống tầng dưới. Phát hiện bằng mắt (phía trước mặt, không xuyên tường) hoặc tai (gần, mọi hướng), rồi gọi đồng bọn quanh đó.
    /// Mất dấu thì tới chỗ thấy cuối tìm một lúc, không thấy thì đi lang thang tiếp từ ngay chỗ đang đứng.
    /// </summary>
    public partial class EnemyController
    {
        const float LookEvery = 0.12f; // không bắn tia nhìn mỗi khung hình

        float _legTime;     // còn đi (dương) hoặc còn nghỉ (âm) bao lâu
        float _unseen;
        float _nextLook;
        bool _seesNow;
        Vector2 _lastSeen;
        bool _leaping;
        float _leapVx;
        float _lastGroundY;
        float _roamY;
        float _lastX;

        /// <summary>Đang thật sự dời chỗ (hình chọn dáng đi hay dáng đứng).</summary>
        public bool Moving { get; private set; }
        /// <summary>Đang biết SON ở đâu.</summary>
        public bool Hunting => State == EnemyState.Chase || State == EnemyState.Alerted || State == EnemyState.Telegraph || State == EnemyState.Attack || State == EnemyState.Recover;
        public Vector2 LastSeen => _lastSeen;
        /// <summary>Quái trong phòng khóa: luôn biết SON ở đâu, để trận đánh không bị kẹt vì một con đi lạc.</summary>
        public bool AlwaysHunts { get; set; }

        void ResetRoam()
        {
            _legTime = 0f;
            _unseen = 0f;
            _leaping = false;
            _seesNow = false;
            _lastGroundY = _home.y;
            _roamY = _home.y;
        }

        void Remember(PlayerHealth p)
        {
            _lastSeen = p.Center;
            _unseen = 0f;
        }

        /// <summary>Thấy (trước mặt, không bị tường che) hoặc nghe (gần) SON.</summary>
        bool Notices(PlayerHealth p)
        {
            if (AlwaysHunts) return true;
            if (Time.time < _nextLook) return _seesNow;
            _nextLook = Time.time + LookEvery;
            Vector2 eye = _target.Center + Vector2.up * (_target.Size.y * 0.25f), d = p.Center - eye;
            float hear = definition.hearRange;
            _seesNow = d.sqrMagnitude <= hear * hear;
            if (_seesNow) return true;
            bool ahead = d.x * Facing > 0f || Hunting; // đang đuổi thì ngoái theo được
            if (!ahead || Mathf.Abs(d.x) > definition.aggroRange || Mathf.Abs(d.y) > definition.aggroHeight) return false;
            _seesNow = !Physics.Raycast(eye, d.normalized, d.magnitude, worldMask, QueryTriggerInteraction.Ignore);
            return _seesNow;
        }

        void Spot(PlayerHealth p, bool call)
        {
            Remember(p);
            Facing = p.Center.x >= _target.Center.x ? 1 : -1;
            Enter(EnemyState.Alerted);
            if (definition.alert != null) VfxPool.Play(definition.alert, transform.position + Vector3.up * (_target.Size.y + 0.1f), false, 0f, transform);
            if (!call || definition.callRange <= 0f) return;
            for (int i = 0; i < s_all.Count; i++)
            {
                EnemyController o = s_all[i];
                if (o == this || o.definition == null || !o.definition.roams || !o._target.IsAlive || (o.State != EnemyState.Patrol && o.State != EnemyState.Search)) continue;
                if (((Vector2)(o.transform.position - transform.position)).sqrMagnitude <= definition.callRange * definition.callRange) o.Spot(p, false);
            }
        }

        float RoamStep(PlayerHealth player, bool hasPlayer)
        {
            if (hasPlayer && Notices(player)) { Spot(player, true); return 0f; }
            float dt = Time.deltaTime;
            if (_legTime > 0f)
            {
                if ((_legTime -= dt) <= 0f) _legTime = -Random.Range(0.7f, 2.4f);
            }
            else if (_legTime >= -0.001f || (_legTime += dt) >= 0f)
            {
                _legTime = Random.Range(2f, 6.5f);
                if (Random.value < 0.45f) _patrolDir = -_patrolDir;
                if (definition.flying) _roamY = Mathf.Clamp(transform.position.y + Random.Range(-3f, 3f), _lastGroundY - 6f, _lastGroundY + 6f);
            }
            Facing = _patrolDir;
            return _legTime > 0f ? _patrolDir * definition.patrolSpeed : 0f;
        }

        float AlertStep(PlayerHealth player, bool hasPlayer)
        {
            if (!hasPlayer) { Enter(EnemyState.Patrol); return 0f; }
            if (StateTime >= definition.alertTime) Enter(EnemyState.Chase);
            return 0f;
        }

        /// <summary>Đang đuổi: còn dấu thì true; mất dấu quá lâu thì chuyển sang tìm.</summary>
        bool KeepsTrack(PlayerHealth player, bool hasPlayer)
        {
            if (!hasPlayer) { Enter(EnemyState.Patrol); return false; }
            if (Notices(player)) { Remember(player); return true; }
            _unseen += Time.deltaTime;
            if (_unseen < definition.loseTime) return true;
            Enter(EnemyState.Search);
            return false;
        }

        float ChaseStep(PlayerHealth player, float gap)
        {
            if (Grounded && !_leaping && definition.jumpHeight > 0f && player.Hurtbox.yMin > transform.position.y + 1.8f && gap < 5f)
            {
                // SON đứng trên bệ mỏng ngay phía trên: nhảy xuyên lên theo
                Vector3 p = transform.position;
                if (Physics.Raycast(new Vector3(p.x, p.y + 0.5f, 0f), Vector3.up, out RaycastHit ledge, definition.jumpHeight, WorldLayers.OneWayMask | worldMask, QueryTriggerInteraction.Ignore)
                    && ledge.collider.gameObject.layer == WorldLayers.OneWay)
                    return Leap(ledge.collider.bounds.max.y - p.y + 0.7f, 0f);
            }
            if (gap > 0.25f) return Facing * definition.moveSpeed * SpeedScale;
            return 0f;
        }

        float SearchStep(PlayerHealth player, bool hasPlayer)
        {
            if (hasPlayer && Notices(player)) { Spot(player, true); return 0f; }
            if (StateTime >= definition.searchTime) { _legTime = 0f; Enter(EnemyState.Patrol); return 0f; }
            float dx = _lastSeen.x - transform.position.x;
            if (Mathf.Abs(dx) > 1f && StateTime < definition.searchTime * 0.6f)
            {
                Facing = _patrolDir = dx > 0f ? 1 : -1;
                return Facing * definition.moveSpeed * 0.75f;
            }
            Facing = Mathf.Repeat(StateTime, 1.6f) < 0.8f ? 1 : -1; // ngó hai phía
            return 0f;
        }

        float RoamHeight() => State == EnemyState.Search ? _lastSeen.y + 1.5f : _roamY;

        /// <summary>Đụng tường hoặc mép không qua được: quay đầu nếu đang lang thang.</summary>
        void RoamTurn()
        {
            if (State != EnemyState.Patrol) return;
            _patrolDir = -_patrolDir;
            _legTime = Mathf.Max(_legTime, 1.2f);
        }

        /// <summary>Gặp bậc, khe hoặc mép: quyết định nhảy lên, nhảy qua, thả xuống hay dừng. Trả về vận tốc ngang dùng cho khung này.</summary>
        float Climb(float selfVx, Vector3 p, float half, int groundMask, float dt)
        {
            Moving = Mathf.Abs(p.x - _lastX) > 0.15f * dt;
            _lastX = p.x;
            if (Grounded) _lastGroundY = p.y;
            if (_leaping) return _leapVx;
            if (!Grounded || selfVx == 0f || (State != EnemyState.Patrol && State != EnemyState.Chase && State != EnemyState.Search)) return selfVx;
            float dir = Mathf.Sign(selfVx), run = Mathf.Max(3.4f, Mathf.Abs(selfVx));
            float front = p.x + dir * (half + 0.15f);

            // bậc hoặc bệ chắn trước mặt
            if (Physics.Raycast(new Vector3(p.x, p.y + 0.5f, 0f), new Vector3(dir, 0f, 0f), half + 0.6f, worldMask, QueryTriggerInteraction.Ignore))
            {
                if (definition.jumpHeight <= 0f) return selfVx;
                Vector3 top = new Vector3(front + dir * 0.7f, p.y + definition.jumpHeight + 0.4f, 0f);
                if (!Physics.CheckSphere(top, 0.2f, worldMask, QueryTriggerInteraction.Ignore)
                    && Physics.Raycast(top, Vector3.down, out RaycastHit step, definition.jumpHeight, groundMask, QueryTriggerInteraction.Ignore)
                    && Fits(new Vector3(top.x, step.point.y, 0f)))
                    return Leap(step.point.y - p.y + 0.9f, dir * run);
                return selfVx;
            }

            // còn đất phía trước thì đi tiếp
            Vector3 probe = new Vector3(front + selfVx * dt, p.y + 0.5f, 0f);
            if (Physics.Raycast(probe, Vector3.down, 1.2f, groundMask, QueryTriggerInteraction.Ignore)) return selfVx;

            bool wantsDown = State != EnemyState.Patrol && _lastSeen.y < p.y - 2f;
            // khe: có bờ bên kia trong tầm nhảy
            if (!wantsDown)
                for (float g = 1.5f; g <= definition.jumpGap; g += 0.5f)
                {
                    Vector3 far = new Vector3(front + dir * (g + half), p.y + 1.4f, 0f);
                    if (!Physics.Raycast(far, Vector3.down, out RaycastHit land, 2.6f, groundMask, QueryTriggerInteraction.Ignore)) continue;
                    if (!Fits(new Vector3(far.x, land.point.y, 0f))) break;
                    float air = 2f * Mathf.Sqrt(2f * 2.2f / Gravity);
                    return Leap(2.2f, dir * (g + half * 2f + 0.8f) / air);
                }
            // thả mình xuống tầng dưới; đang lang thang thì chỉ thỉnh thoảng
            if (definition.dropDepth > 0f && (State != EnemyState.Patrol || Random.value < 0.35f)
                && Physics.Raycast(new Vector3(front + dir * (half + 0.4f), p.y + 0.5f, 0f), Vector3.down, out RaycastHit floor, definition.dropDepth + 0.5f, groundMask, QueryTriggerInteraction.Ignore)
                && !HazardAt(floor.point))
                return Leap(0.5f, dir * 3f);
            if (State == EnemyState.Patrol) RoamTurn();
            return 0f;
        }

        bool Fits(Vector3 feet)
        {
            Vector3 h = new Vector3(_target.Size.x * 0.4f, _target.Size.y * 0.42f, 0.2f);
            return !HazardAt(feet) && !Physics.CheckBox(feet + Vector3.up * (_target.Size.y * 0.5f + 0.15f), h, Quaternion.identity, worldMask, QueryTriggerInteraction.Ignore);
        }

        static bool HazardAt(Vector3 p) => EnemyHazards.Contains(p);

        float Leap(float height, float vx)
        {
            _vy = Mathf.Sqrt(2f * Gravity * height);
            _leapVx = vx;
            _leaping = true;
            Grounded = false;
            return vx;
        }
    }
}
