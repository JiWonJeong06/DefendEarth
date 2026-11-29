using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 타격감 세기 한곳 모음: 맞을 때·처치할 때 역경직(시간을 잠깐 거의 멈춤), 화면 흔들림, 폰 진동.
    /// 파편(Effects.Burst)·하얗게 번쩍임은 Monster가 따로 한다.
    /// 11/29 자동 발사: 총알이 1초에 3발씩 맞으므로, 그냥 맞음은 멈춤·흔들림·진동 없이(화면이 덜컥거리지 않게)
    /// 처치는 박치기 때보다 짧게. 보스 처치는 그대로 크게.
    /// </summary>
    public static class HitFeedback
    {
        // 역경직(초) / 흔들림(픽셀, 초)
        private const float KillStop = 0.03f, KillShakePx = 1f, KillShakeTime = 0.1f;
        private const float BossHitShakePx = 1f, HitShakeTime = 0.08f;
        private const float BossKillStop = 0.18f, BossKillShakePx = 4f, BossKillShakeTime = 0.4f;

        // 폰 진동(ms, 세기 0~1)
        private const int KillBuzzMs = 20, BossKillBuzzMs = 120, EarthBuzzMs = 60;

        // ---- 맞힐 때 소리 높이: 콤보가 오를수록 도→레→미… (한 옥타브 반에서 다시 처음으로) ----
        private static readonly int[] Scale = { 0, 2, 4, 5, 7, 9, 11, 12, 14, 16, 17, 19 };

        /// <summary>이번 맞음 소리의 높이. 지금 콤보 수를 따라 올라간다.</summary>
        public static float HitPitch()
        {
            int step = Scale[Combo.Count % Scale.Length];
            return Mathf.Pow(2f, step / 12f);
        }

        public static void Hit(bool killed, bool boss)
        {
            var session = GameSession.Instance;
            if (boss)
            {
                if (killed) { session?.HitStop(BossKillStop); PlayAreaCamera.Shake(BossKillShakePx, BossKillShakeTime); Haptics.Pulse(BossKillBuzzMs, 1f); }
                else PlayAreaCamera.Shake(BossHitShakePx, HitShakeTime);
                return;
            }
            if (killed) { session?.HitStop(KillStop); PlayAreaCamera.Shake(KillShakePx, KillShakeTime); Haptics.Pulse(KillBuzzMs, 0.4f); }
        }

        /// <summary>지구가 맞았을 때(묵직하게 한 번).</summary>
        public static void EarthHurt() => Haptics.Pulse(EarthBuzzMs, 0.8f);
    }
}
