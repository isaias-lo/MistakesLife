#nullable enable

using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Hace avanzar a alguien que camina por la vereda (D16b): va de una punta a la otra, se da vuelta y vuelve. Los
    /// pasos los da <see cref="PersonMotion"/>. Con "Menos movimiento" (y en las capturas) queda donde partió.
    /// </summary>
    public sealed class PersonWalk : MonoBehaviour
    {
        /// <summary>Lo que demora en darse vuelta, en segundos.</summary>
        private const float TurnTime = 1.1f;

        private float _left;
        private float _right;
        private float _speed;
        private float _start;

        /// <summary>
        /// Le da camino a <paramref name="walker"/> (el objeto que lleva a la persona, que mira hacia -z): entre
        /// <paramref name="left"/> y <paramref name="right"/>, partiendo en la parte <paramref name="part"/> (0 a 1) de su vuelta.
        /// </summary>
        public static void Attach(GameObject walker, float left, float right, float height, float part)
        {
            PersonWalk walk = walker.AddComponent<PersonWalk>();
            walk._left = left;
            walk._right = right;
            walk._speed = PersonPoses.WalkSpeed * height / 1.70f;
            walk._start = part * walk.Round;
            walk.Place(walk._start);
        }

        /// <summary>Lo que demora en caminar de una punta a la otra.</summary>
        private float OneWay => (_right - _left) / _speed;

        /// <summary>Lo que demora la vuelta entera.</summary>
        private float Round => 2f * (OneWay + TurnTime);

        private void Update()
        {
            if (Moves.Enabled)
            {
                Place(UnityEngine.Time.time + _start);
            }
        }

        private void Place(float time)
        {
            float half = OneWay + TurnTime;
            float t = Mathf.Repeat(time, 2f * half);
            bool back = t >= half;
            t = back ? t - half : t;
            float walked = Mathf.Clamp01(t / OneWay);
            // Hacia la derecha mira a -90 grados y hacia la izquierda a 90; se da vuelta de cara a la cámara.
            float turning = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - OneWay) / TurnTime));
            float yaw = Mathf.Lerp(-90f, 90f, turning);
            Vector3 at = transform.localPosition;
            at.x = back ? Mathf.Lerp(_right, _left, walked) : Mathf.Lerp(_left, _right, walked);
            transform.localPosition = at;
            transform.localRotation = Quaternion.Euler(0f, back ? -yaw : yaw, 0f);
        }
    }
}
