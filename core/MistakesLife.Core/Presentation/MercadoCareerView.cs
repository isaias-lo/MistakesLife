using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu camino a gerente general en la ficha de la empresa donde trabajas (Mercado parte 4c): qué
    /// cumples y qué falta, la búsqueda abierta con la otra persona y, si ya eres gerente general, el
    /// candado de tus acciones en el mes de los resultados.
    /// </summary>
    public sealed class MercadoCareerView
    {
        public MercadoCareerView(string title, string subtitle, bool isManager, IReadOnlyList<MercadoCheckView> checks, string statusLabel, MercadoPersonView? rival, bool locked, string lockLabel)
        {
            Title = title;
            Subtitle = subtitle;
            IsManager = isManager;
            Checks = checks;
            StatusLabel = statusLabel;
            Rival = rival;
            Locked = locked;
            LockLabel = lockLabel;
        }

        /// <summary>"Camino a gerente general" o "Eres gerente general".</summary>
        public string Title { get; }

        /// <summary>Tu cargo de hoy o desde cuándo eres gerente general.</summary>
        public string Subtitle { get; }

        /// <summary>Si ya eres gerente general de esta empresa.</summary>
        public bool IsManager { get; }

        /// <summary>Lo que pide el directorio, cumplido o no (vacío si ya eres gerente general).</summary>
        public IReadOnlyList<MercadoCheckView> Checks { get; }

        /// <summary>Cómo va la búsqueda (la entrevista, la espera o lo que decidió el directorio), o vacío.</summary>
        public string StatusLabel { get; }

        /// <summary>La otra persona de la búsqueda, con su cara, o null.</summary>
        public MercadoPersonView? Rival { get; }

        /// <summary>Si este mes tus acciones de la empresa están bloqueadas.</summary>
        public bool Locked { get; }

        /// <summary>El periodo de bloqueo en palabras (este mes o el próximo), o vacío si no diriges la empresa.</summary>
        public string LockLabel { get; }
    }
}
