#nullable enable

using TMPro;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// El movimiento corto de las piezas (D15-3h, ideas aprobadas por Isaias el 03-12-2026): la
    /// plata que sube contando, el timbre que cae, lo que aparece de a poco. Cada movimiento dura
    /// menos de un segundo, pasa una sola vez y nunca parpadea. Con <see cref="Enabled"/> apagado
    /// (o fuera del juego, como en las capturas) todo queda de inmediato en su estado final, así
    /// nadie depende del movimiento para leer la pantalla ("Accesible para todos").
    /// </summary>
    public sealed class Moves : MonoBehaviour
    {
        /// <summary>Si el juego mueve las piezas; apagado, todo aparece ya en su lugar.</summary>
        public static bool Enabled { get; set; } = true;

        private float _start;
        private float _duration;
        private System.Action<float> _step = _ => { };
        private System.Action? _onStart;

        /// <summary>
        /// Lleva algo de 0 a 1 en <paramref name="seconds"/>, después de <paramref name="delay"/>.
        /// <paramref name="step"/> recibe el avance ya suavizado (rápido al principio, lento al llegar).
        /// </summary>
        public static void Run(GameObject target, float seconds, System.Action<float> step, float delay = 0f, System.Action? onStart = null)
        {
            if (!Enabled || !Application.isPlaying || seconds <= 0f)
            {
                onStart?.Invoke();
                step(1f);
                return;
            }

            Moves motion = target.AddComponent<Moves>();
            motion._start = UnityEngine.Time.unscaledTime + delay;
            motion._duration = seconds;
            motion._step = step;
            motion._onStart = onStart;
            step(0f);
        }

        /// <summary>El número sube (o baja) contando desde <paramref name="from"/> hasta <paramref name="to"/>.</summary>
        public static void Count(TextMeshProUGUI label, decimal from, decimal to, System.Func<decimal, string> write, float seconds = 0.7f)
        {
            Run(label.gameObject, seconds, t => label.text = write(t >= 1f ? to : from + ((to - from) * (decimal)t)));
        }

        /// <summary>Aparece de a poco.</summary>
        public static void FadeIn(GameObject target, float seconds = 0.35f, float delay = 0f)
        {
            CanvasGroup group = Group(target);
            Run(target, seconds, t => group.alpha = t, delay);
        }

        /// <summary>
        /// La hoja del calendario del mes que pasó se va (D15-5e): sube un poco, se gira apenas y se
        /// desvanece, una sola vez; al final queda escondida.
        /// </summary>
        public static void PageAway(RectTransform page, float seconds = 0.6f, float delay = 0.15f)
        {
            CanvasGroup group = Group(page.gameObject);
            group.blocksRaycasts = false;
            Vector2 start = page.anchoredPosition;
            Run(page.gameObject, seconds, t =>
            {
                group.alpha = 1f - t;
                page.anchoredPosition = start + new Vector2(0f, PageLift * t);
                page.localRotation = Quaternion.Euler(0f, 0f, -PageTurn * t);
                if (t >= 1f)
                {
                    page.gameObject.SetActive(false);
                }
            }, delay);
        }

        private const float PageLift = 140f;
        private const float PageTurn = 5f;

        /// <summary>El timbre cae: llega grande y transparente y queda en su tamaño con el golpe.</summary>
        public static void StampHit(RectTransform stamp, float delay = 0.5f)
        {
            CanvasGroup group = Group(stamp.gameObject);
            Run(stamp.gameObject, 0.18f, t =>
            {
                group.alpha = t;
                float scale = Mathf.Lerp(2.2f, 1f, t);
                stamp.localScale = new Vector3(scale, scale, 1f);
            }, delay, () => Sounds.Play(Sound.Stamp));
        }

        private static CanvasGroup Group(GameObject target) =>
            target.TryGetComponent(out CanvasGroup group) ? group : target.AddComponent<CanvasGroup>();

        private void Update()
        {
            float elapsed = UnityEngine.Time.unscaledTime - _start;
            if (elapsed < 0f)
            {
                return;
            }

            if (_onStart != null)
            {
                _onStart();
                _onStart = null;
            }

            float t = elapsed / _duration;
            if (t >= 1f)
            {
                _step(1f);
                Destroy(this);
                return;
            }

            // Sale rápido y llega lento.
            _step(1f - ((1f - t) * (1f - t) * (1f - t)));
        }
    }
}
