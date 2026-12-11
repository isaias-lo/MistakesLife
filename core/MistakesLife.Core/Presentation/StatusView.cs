using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un estado con su causa, listo para dibujar (D15-5, idea 11): la ficha chica ("Hijos chicos
    /// en casa · −energía") y, al tocarla, de qué viene, cuánto lleva, cómo se va y qué te hace.
    /// </summary>
    public sealed class StatusView
    {
        public StatusView(string id, string title, string effect, bool good, string cause, string since, string ends,
            IReadOnlyList<(string Text, bool Good)> effects, IReadOnlyList<string> bars)
        {
            Id = id;
            Title = title;
            Effect = effect;
            Good = good;
            Cause = cause;
            Since = since;
            Ends = ends;
            Effects = effects;
            Bars = bars;
        }

        public string Id { get; }

        /// <summary>Su nombre: "Jornada de trabajo", "Fútbol con amigos", "Duelo por Rosa".</summary>
        public string Title { get; }

        /// <summary>Lo principal que hace, corto, para la ficha: "−energía", "+felicidad".</summary>
        public string Effect { get; }

        /// <summary>Si lo principal que hace es bueno (verde, flecha arriba) o malo (rojo, flecha abajo).</summary>
        public bool Good { get; }

        /// <summary>De qué decisión o hecho viene: "Trabajas como Reponedor.".</summary>
        public string Cause { get; }

        /// <summary>Cuánto lleva, en meses o años: "3 meses", "Empezó este mes".</summary>
        public string Since { get; }

        /// <summary>Cómo se va: "Si dejas ese trabajo.".</summary>
        public string Ends { get; }

        /// <summary>Todo lo que hace, una línea por barra: ("Energía −14", malo).</summary>
        public IReadOnlyList<(string Text, bool Good)> Effects { get; }

        /// <summary>Las barras que mueve (sus ids), para mostrarlo al tocar una barra.</summary>
        public IReadOnlyList<string> Bars { get; }

        /// <summary>
        /// La etapa de un estado que se agrava (idea 33): 0 recién empieza, 1 sigue, 2 se agravó. Solo
        /// el cansancio tiene etapas por ahora.
        /// </summary>
        public int Stage { get; set; }

        /// <summary>Si conviene ver a un médico (el cansancio que ya es agotamiento): la ficha abre tu salud.</summary>
        public bool SeeDoctor { get; set; }

        /// <summary>"Llevas 6 meses así: ve a un médico" o vacío.</summary>
        public string StageNote { get; set; } = string.Empty;
    }
}
