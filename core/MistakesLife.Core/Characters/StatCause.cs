using System;
using System.Collections.Generic;

namespace MistakesLife.Core.Characters
{
    /// <summary>
    /// Algo que movió tus estadísticas desde la última vez que avanzaste: qué fue, con quién y cuántos puntos le
    /// hizo a cada barra. No guarda frases, solo ids, para poder contarlo en cualquier idioma.
    /// </summary>
    public sealed class StatCause
    {
        /// <summary>Un momento o una carta: <see cref="Subject"/> es el evento y <see cref="Choice"/> lo que elegiste.</summary>
        public const string Moment = "evento";

        /// <summary>Algo que hiciste con tu tiempo libre: <see cref="Subject"/> es la acción.</summary>
        public const string Action = "accion";

        /// <summary>Lo que respondiste en Mensajito: <see cref="PersonId"/> es con quién.</summary>
        public const string Message = "mensaje";

        /// <summary>Una noticia del país: <see cref="Subject"/> es la noticia.</summary>
        public const string News = "noticia";

        /// <summary>Tu horario y los gastos que elegiste, que te mueven de a poco.</summary>
        public const string Routine = "rutina";

        /// <summary>Lo que tu vida te cansa o te deja descansar.</summary>
        public const string Rest = "descanso";

        public const string Age = "edad";
        public const string Looks = "cuidado";
        public const string Grief = "duelo";
        public const string Wish = "deseo";
        public const string InRed = "en_rojo";
        public const string Study = "estudio";
        public const string Failed = "ramo_reprobado";
        public const string Therapy = "terapia";
        public const string Medicine = "remedio";
        public const string Videos = "mitubo";
        public const string Home = "casa";

        /// <summary>Una enfermedad que dejaste pasar: se nombra sin diagnóstico, porque ningún médico te lo dijo.</summary>
        public const string Untreated = "sin_tratar";

        /// <summary>Lo que cambió sin que nadie anotara la causa.</summary>
        public const string Other = "otro";

        public StatCause(string kind, string subject = "", string choice = "", int? personId = null)
        {
            Kind = kind;
            Subject = subject;
            Choice = choice;
            PersonId = personId;
        }

        public string Kind { get; }

        public string Subject { get; }

        public string Choice { get; }

        public int? PersonId { get; }

        /// <summary>Los puntos que le hizo a cada barra ("felicidad", "salud"...). Lo que subió y bajó igual queda en 0.</summary>
        public SortedDictionary<string, int> Points { get; } = new SortedDictionary<string, int>(StringComparer.Ordinal);

        public bool SameAs(StatCause other) =>
            Kind == other.Kind && Subject == other.Subject && Choice == other.Choice && PersonId == other.PersonId;
    }
}
