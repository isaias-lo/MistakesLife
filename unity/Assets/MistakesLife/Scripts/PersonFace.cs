#nullable enable

using System.Collections.Generic;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La vida en la cara de la gente de la casa (D16b-3): pestañea cada unos segundos, mueve los ojos según lo que
    /// hace y su gesto (contento, molesto, triste o cansado) se marca y se suaviza de a poco. El gesto lo dice el
    /// núcleo (HomeMemberView.Expression); aquí solo se mueve. Con "Menos movimiento" (y en las capturas) la cara
    /// queda quieta, con su gesto y la mirada en lo que hace.
    /// </summary>
    public sealed class PersonFace : MonoBehaviour
    {
        private const string Blink = "parpadeo";
        private const string LookLeft = "mira_izq";
        private const string LookRight = "mira_der";
        private const string LookDown = "mira_abajo";

        /// <summary>Lo que dura un pestañeo, en segundos: como uno de verdad.</summary>
        private const float BlinkTime = 0.22f;

        /// <summary>Cada cuánto pestañea, en promedio. Cada vez cambia un poco.</summary>
        private const float BlinkEvery = 4.2f;

        /// <summary>Cuánto rato mira a un mismo lado.</summary>
        private const float GazeEvery = 2.3f;

        /// <summary>Los párpados bajan un poco con los ojos al mirar hacia abajo.</summary>
        private const float LidsDown = 0.26f;

        private readonly List<Key> _keys = new List<Key>();
        private float _offset;
        private float _lids;
        private float _gesture;
        private string _expression = string.Empty;
        private PersonDoing _doing;

        /// <summary>
        /// Da vida a la cara armada con las piezas <paramref name="head"/>. <paramref name="weights"/> son las llaves
        /// de forma con que quedó armada, y <paramref name="expression"/> su gesto.
        /// </summary>
        public static void Attach(GameObject root, IEnumerable<GameObject> head, IReadOnlyDictionary<string, float> weights, string expression, int personId, PersonDoing doing)
        {
            PersonFace face = root.AddComponent<PersonFace>();
            face._doing = doing;
            // El cansancio son párpados caídos y la boca de la pena (ver PersonBuilder): lo que se mueve es la pena.
            face._expression = expression == "cansancio" ? "pena" : expression;
            face._gesture = Weight(weights, face._expression);
            face._lids = Weight(weights, Blink);
            // Cada persona pestañea a su ritmo.
            face._offset = Mathf.Abs(personId % 89) * 3.71f;
            foreach (GameObject piece in head)
            {
                foreach (SkinnedMeshRenderer skinned in piece.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    Mesh? mesh = skinned.sharedMesh;
                    for (int i = 0; mesh != null && i < mesh.blendShapeCount; i++)
                    {
                        string name = mesh.GetBlendShapeName(i);
                        name = name.Substring(name.LastIndexOf('.') + 1);
                        if (name == Blink || name == LookLeft || name == LookRight || name == LookDown || (name.Length > 0 && name == face._expression))
                        {
                            face._keys.Add(new Key(skinned, i, name));
                        }
                    }
                }
            }

            face.Apply(face._offset, still: true);
        }

        private static float Weight(IReadOnlyDictionary<string, float> weights, string key) =>
            weights.TryGetValue(key, out float weight) ? weight : 0f;

        private void Update()
        {
            if (Moves.Enabled)
            {
                Apply(UnityEngine.Time.time + _offset, still: false);
            }
        }

        private void Apply(float time, bool still)
        {
            Vector2 gaze = Gaze(_doing, still ? 0f : time);
            float blink = still ? 0f : BlinkAt(time);
            float lids = Mathf.Clamp(Mathf.Max(_lids + (gaze.y * LidsDown), blink * 100f), 0f, 100f);
            // El gesto nunca se va del todo: entre algo más de la mitad y entero.
            float gesture = _gesture * (still ? 1f : 0.78f + (0.22f * Mathf.Sin(time * 0.37f)));
            foreach (Key key in _keys)
            {
                key.Set(key.Name == Blink ? lids
                    : key.Name == LookLeft ? Mathf.Max(0f, gaze.x)
                    : key.Name == LookRight ? Mathf.Max(0f, -gaze.x)
                    : key.Name == LookDown ? gaze.y
                    : gesture);
            }
        }

        /// <summary>Cuánto se cierran los ojos en ese instante (0 abiertos, 1 cerrados): una vez en cada tramo de tiempo.</summary>
        private static float BlinkAt(float time)
        {
            int turn = Mathf.FloorToInt(time / BlinkEvery);
            float start = (turn + (0.75f * Scatter(turn))) * BlinkEvery;
            float t = (time - start) / BlinkTime;
            return t <= 0f || t >= 1f ? 0f : Mathf.Sin(t * Mathf.PI);
        }

        /// <summary>
        /// Hacia dónde miran los ojos (de -100 a 100: x hacia la izquierda de la persona, y hacia abajo). Quien hace
        /// algo con las manos lo mira; quien conversa o está de pie va cambiando de lugar.
        /// </summary>
        private static Vector2 Gaze(PersonDoing doing, float time)
        {
            int turn = Mathf.FloorToInt(time / GazeEvery);
            // Los ojos saltan rápido al lugar nuevo y se quedan ahí.
            float jump = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((time - (turn * GazeEvery)) / 0.12f));
            return Vector2.Lerp(Spot(doing, turn - 1), Spot(doing, turn), jump);
        }

        private static Vector2 Spot(PersonDoing doing, int turn)
        {
            float side = (Scatter(turn * 2) * 2f) - 1f;
            float down = Scatter((turn * 2) + 1);
            switch (doing)
            {
                case PersonDoing.Phone:
                case PersonDoing.Check:
                    return new Vector2(side * 12f, 55f + (down * 15f));
                case PersonDoing.Read:
                case PersonDoing.StudyDesk:
                case PersonDoing.StudyFloor:
                    // De un lado al otro de la línea.
                    return new Vector2(turn % 2 == 0 ? 28f : -28f, 55f + (down * 20f));
                case PersonDoing.Cook:
                case PersonDoing.Play:
                case PersonDoing.Attend:
                case PersonDoing.Arrange:
                case PersonDoing.Shovel:
                case PersonDoing.Plaster:
                    return new Vector2(side * 30f, 40f + (down * 30f));
                case PersonDoing.Rest:
                    // Mira el techo con los ojos a medio cerrar.
                    return new Vector2(side * 8f, 30f + (down * 20f));
                case PersonDoing.WatchTv:
                case PersonDoing.Listen:
                case PersonDoing.HandUp:
                case PersonDoing.Type:
                case PersonDoing.SitTalk:
                    // La mirada queda en quien habla, o en la pantalla.
                    return new Vector2(side * 14f, down * 8f);
                default:
                    return new Vector2(side * 45f, down * 18f);
            }
        }

        /// <summary>Un número entre 0 y 1 que parece al azar y es siempre el mismo para el mismo turno (es solo dibujo).</summary>
        private static float Scatter(int turn) => Mathf.Repeat(Mathf.Sin((turn * 12.9898f) + 4.137f) * 437.585f, 1f);

        /// <summary>Una llave de forma de una pieza de la cabeza. Solo se escribe cuando cambia, para no gastar de más.</summary>
        private sealed class Key
        {
            private readonly SkinnedMeshRenderer _skinned;
            private readonly int _index;
            private float _last;

            public Key(SkinnedMeshRenderer skinned, int index, string name)
            {
                _skinned = skinned;
                _index = index;
                Name = name;
                _last = skinned.GetBlendShapeWeight(index);
            }

            public string Name { get; }

            public void Set(float weight)
            {
                if (_skinned != null && Mathf.Abs(weight - _last) > 0.5f)
                {
                    _last = weight;
                    _skinned.SetBlendShapeWeight(_index, weight);
                }
            }
        }
    }
}
