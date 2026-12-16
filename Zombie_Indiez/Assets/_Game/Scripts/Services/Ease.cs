using System;
using System.Collections;
using UnityEngine;

namespace ZombieWar.Services
{
    /// <summary>
    /// Bộ hàm nội suy nhẹ cho tween giao diện (hỗ trợ unscaledDeltaTime khi Pause).
    /// </summary>
    public static class Ease
    {
        public static float OutCubic(float t)
        {
            float u = 1f - Mathf.Clamp01(t);
            return 1f - u * u * u;
        }

        public static float OutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = Mathf.Clamp01(t) - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        public static float InOutQuad(float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) * 0.5f;
        }

        public static IEnumerator Tween(float thoiGian, Action<float> apDung, Func<float, float> hamNoiSuy, bool khongBiTamDung = true)
        {
            if (thoiGian <= 0.0001f)
            {
                apDung(1f);
                yield break;
            }

            float daChay = 0f;
            while (daChay < thoiGian)
            {
                daChay += khongBiTamDung ? Time.unscaledDeltaTime : Time.deltaTime;
                apDung(hamNoiSuy(Mathf.Clamp01(daChay / thoiGian)));
                yield return null;
            }
            apDung(1f);
        }
    }
}
