using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una fila de un lugar de "Tu vida" (opción A "por lugares", elegida por Isaias el 16-12-2026): algo que puedes
    /// HACER, con verbo. Hay cuatro clases (<see cref="Kind"/>): una acción que se hace al tiro con la carta del
    /// centro, una actividad de un lugar del barrio (se elige con quién vas en el mapa), una puerta a un módulo
    /// (Salud, tu pega, Mi Techo…) y lo que todavía no puedes, apagado y con su requisito real (idea 59).
    /// </summary>
    public sealed class LifeDoView
    {
        /// <summary>Se hace al tiro: <see cref="LifePresenter.DoAction"/> con <see cref="Id"/> y <see cref="PersonId"/>.</summary>
        public const string ActionKind = "accion";

        /// <summary>Una actividad de un lugar del barrio: abre el mapa en <see cref="PlaceId"/> para elegir con quién vas (idea 62).</summary>
        public const string PlaceKind = "lugar";

        /// <summary>Abre el módulo <see cref="Id"/> ("salud", "trabajo", "donde_vives"…).</summary>
        public const string DoorKind = "puerta";

        /// <summary>Todavía no se puede: va apagada con <see cref="Locked"/>.</summary>
        public const string LockedKind = "candado";

        public LifeDoView(string kind, string id, string verb, string line)
        {
            Kind = kind;
            Id = id;
            Verb = verb;
            Line = line;
        }

        public string Kind { get; }

        /// <summary>El id de la acción o del módulo que abre.</summary>
        public string Id { get; }

        /// <summary>Lo que haces, con verbo: "Salir a trotar", "Pedir hora", "Buscar pega en Vacante".</summary>
        public string Verb { get; }

        /// <summary>Por qué ahora o cómo vas: "Hace un mes que no entrenas", "Hora con la doctora en junio".</summary>
        public string Line { get; }

        /// <summary>Con quién (si la acción es con alguien).</summary>
        public int? PersonId { get; set; }

        /// <summary>El lugar del barrio ("lugar.barrio.parque") de una actividad.</summary>
        public string? PlaceId { get; set; }

        /// <summary>Lo que cambia, en fichas: verde lo bueno, rojo lo que cuesta (idea 60).</summary>
        public IReadOnlyList<ChangeView> Gives { get; set; } = new List<ChangeView>();

        /// <summary>Cuántos tiempos libres gasta (el reloj rosa); 0 si no gasta.</summary>
        public int FreeTimeCost { get; set; }

        /// <summary>Lo que cuesta en plata a precios de hoy ("$5.000"), "Gratis" o "Lo paga tu casa"; null en una puerta.</summary>
        public string? Price { get; set; }

        /// <summary>Cuántas veces la hiciste este mes y cuántas se puede ("1 DE 2", idea 61); null si es una vez al mes.</summary>
        public string? Times { get; set; }

        /// <summary>Si te alcanzan el tiempo libre y la plata para hacerla ahora.</summary>
        public bool CanAfford { get; set; } = true;

        /// <summary>Por qué no te alcanza ("No te queda tiempo libre este mes"); null si alcanza.</summary>
        public string? Blocked { get; set; }

        /// <summary>El requisito real de lo que todavía no puedes ("Desde los 18 años"); null si se puede.</summary>
        public string? Locked { get; set; }

        /// <summary>La app donde pasa (idea 63: "vacante", "mitecho"…): la fila lleva su logo en vez del ícono.</summary>
        public string? App { get; set; }

        /// <summary>Cuántas cosas esperan detrás de esta puerta (el número rojo).</summary>
        public int Badge { get; set; }

        public bool IsLocked => Kind == LockedKind;
    }
}
