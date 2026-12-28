#nullable enable

using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Un auto que pasa por el lado libre de la calle (D16b): cruza de una punta a la otra a velocidad de barrio y, después
    /// de un rato con la calle libre, vuelve a pasar. Con "Menos movimiento" (y en las capturas) queda quieto donde partió.
    /// </summary>
    public sealed class StreetCar : MonoBehaviour
    {
        /// <summary>Metros por segundo: unos 25 km/h.</summary>
        private const float Speed = 7f;

        /// <summary>Cuántos segundos queda la calle libre entre una pasada y la otra.</summary>
        private const float Pause = 9f;

        private float _from;
        private float _to;
        private float _start;

        public static void Attach(GameObject car, float from, float to, float start)
        {
            StreetCar moving = car.AddComponent<StreetCar>();
            moving._from = from;
            moving._to = to;
            moving._start = start;
            moving.Place(start);
        }

        private void Update()
        {
            if (Moves.Enabled)
            {
                Place(UnityEngine.Time.time + _start);
            }
        }

        private void Place(float time)
        {
            float crossing = Mathf.Abs(_to - _from) / Speed;
            float t = Mathf.Repeat(time, crossing + Pause);
            Vector3 at = transform.localPosition;
            // En la pausa espera fuera de la vista, pasado el final de la calle.
            at.x = Mathf.Lerp(_from, _to, t / crossing);
            transform.localPosition = at;
        }
    }
}
