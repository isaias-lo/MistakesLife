using System.Collections.Generic;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Un directo de MiTubo (parte 4, boceto v3 aprobado por Isaias el 11-12-2026): lo que se
    /// preparó, el chat hasta ahora, cuánta gente mira y, al terminar, su resumen. Vive en
    /// <see cref="MiTuboStudio.Live"/> hasta que el jugador cierra el resumen. Ver <see cref="MiTuboLiveRules"/>.
    /// </summary>
    public sealed class MiTuboLive
    {
        public MiTuboLive(string categoryId, string goal, GameDate date, int number)
        {
            CategoryId = categoryId;
            Goal = goal;
            Date = date;
            Number = number;
        }

        public string CategoryId { get; }

        /// <summary>La meta: suscriptores o el micrófono.</summary>
        public string Goal { get; }

        /// <summary>La semana en que lo hizo.</summary>
        public GameDate Date { get; }

        /// <summary>Qué directo de su canal es (0 el primero): de aquí sale su azar.</summary>
        public int Number { get; }

        /// <summary>Cuánto pide la meta: suscriptores nuevos, o la plata que falta.</summary>
        public decimal GoalAmount { get; internal set; }

        /// <summary>Quién modera, o null.</summary>
        public int? ModeratorId { get; internal set; }

        public bool Notify { get; internal set; }

        public bool SlowChat { get; internal set; }

        /// <summary>La gente de tu vida que entró a verte.</summary>
        public List<int> Present { get; } = new List<int>();

        /// <summary>El chat, de lo más viejo a lo más nuevo.</summary>
        public List<MiTuboLiveLine> Lines { get; } = new List<MiTuboLiveLine>();

        /// <summary>Cuántos ratos lleva (de <see cref="MiTuboLiveRules.Steps"/>).</summary>
        public int Step { get; internal set; }

        /// <summary>Cuánta gente mira ahora.</summary>
        public int Viewers { get; internal set; }

        /// <summary>Lo más que hubo mirando a la vez.</summary>
        public int Peak { get; internal set; }

        /// <summary>La suma de quienes miraban en cada rato (para el promedio y las horas vistas).</summary>
        public int ViewerSum { get; internal set; }

        /// <summary>Cuánto más o menos gente se queda por lo que hiciste (1 = lo de siempre).</summary>
        public double Mood { get; internal set; } = 1;

        /// <summary>La gente que mandó otro canal.</summary>
        public int Visitors { get; internal set; }

        /// <summary>Lo que hay que resolver ahora: <see cref="MiTuboLiveRules.AskTroll"/>, <see cref="MiTuboLiveRules.AskStreet"/> o vacío.</summary>
        public string Ask { get; internal set; } = string.Empty;

        /// <summary>Lo que ya hizo en este directo (encuesta, gracias, pedir suscribirse) y cómo resolvió cada cosa (<c>pesado.humor</c>).</summary>
        public HashSet<string> Done { get; } = new HashSet<string>();

        /// <summary>Las dos ideas de la encuesta (vacío si no hizo) y qué porcentaje sacó la primera.</summary>
        public List<string> Poll { get; } = new List<string>();

        public int PollFirst { get; internal set; }

        /// <summary>Lo que le dieron en aportes, antes de lo que se queda MiTubo.</summary>
        public decimal Raised { get; internal set; }

        /// <summary>Lo que le llegó de los aportes.</summary>
        public decimal Paid { get; internal set; }

        /// <summary>Los suscriptores nuevos (al terminar).</summary>
        public int NewSubscribers { get; internal set; }

        /// <summary>Si ya terminó y se muestra el resumen.</summary>
        public bool Finished { get; internal set; }

        /// <summary>Si llegó a la meta.</summary>
        public bool GoalMet { get; internal set; }
    }
}
