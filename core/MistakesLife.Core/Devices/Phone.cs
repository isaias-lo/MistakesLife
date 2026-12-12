using System;
using System.Collections.Generic;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// El celular de un personaje: desde cuándo lo tiene y qué apps tiene
    /// instaladas (ids de packs/*/apps/, por ejemplo "app.instante"). Si lo
    /// pierde o se lo roban, se pierde el celular con sus apps; el correo sigue
    /// existiendo (es una cuenta, no está en el aparato).
    /// </summary>
    public sealed class Phone
    {
        /// <summary>Cuántas llamadas guarda el historial (las más viejas se borran).</summary>
        public const int MaxCalls = 30;

        private readonly List<string> _apps = new List<string>();
        private readonly List<PhoneCall> _calls = new List<PhoneCall>();
        private readonly List<string> _order = new List<string>();

        public Phone(GameDate since)
        {
            Since = since;
        }

        /// <summary>Desde cuándo tiene este celular.</summary>
        public GameDate Since { get; }

        /// <summary>Las apps instaladas, en el orden en que las instaló.</summary>
        public IReadOnlyList<string> Apps => _apps;

        public bool Has(string appId) => _apps.Contains(appId);

        /// <summary>Instala una app (si ya la tiene, no pasa nada).</summary>
        public void Install(string appId)
        {
            if (string.IsNullOrWhiteSpace(appId))
            {
                throw new ArgumentException("Falta el id de la app.", nameof(appId));
            }

            if (!Has(appId))
            {
                _apps.Add(appId);
            }
        }

        /// <summary>Desinstala una app (si no la tiene, no pasa nada).</summary>
        public void Uninstall(string appId) => _apps.Remove(appId);

        /// <summary>
        /// Ordenar tu celular (idea 10 de los logos, aprobada por Isaias el 07-12-2026): el orden en que
        /// el jugador dejó sus apps, de la primera (el dock, abajo) a la última. Vacío si nunca lo ordenó.
        /// Una app que no está aquí (porque llegó después) va al final.
        /// </summary>
        public IReadOnlyList<string> Order => _order;

        /// <summary>Anota el orden de las apps que eligió el jugador (sin repetidas).</summary>
        public void SetOrder(IEnumerable<string> order)
        {
            _order.Clear();
            foreach (string appId in order)
            {
                if (!string.IsNullOrWhiteSpace(appId) && !_order.Contains(appId))
                {
                    _order.Add(appId);
                }
            }
        }

        /// <summary>D15-3e: el historial de llamadas, la más vieja primero.</summary>
        public IReadOnlyList<PhoneCall> Calls => _calls;

        /// <summary>Anota una llamada en el historial (guarda las últimas <see cref="MaxCalls"/>).</summary>
        public void AddCall(PhoneCall call)
        {
            _calls.Add(call ?? throw new ArgumentNullException(nameof(call)));
            if (_calls.Count > MaxCalls)
            {
                _calls.RemoveAt(0);
            }
        }
    }
}
