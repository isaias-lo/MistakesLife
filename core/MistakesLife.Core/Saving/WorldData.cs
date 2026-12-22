using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>El mundo guardado: fecha, azar, personajes, semillas, economía, leyes, diario y eventos.</summary>
    internal sealed class WorldData
    {
        public ulong Seed { get; set; }

        /// <summary>Estado del generador de azar de la partida.</summary>
        public ulong RandomState { get; set; }

        /// <summary>Fecha en semanas desde el inicio del mundo.</summary>
        public int Week { get; set; }

        public int PlayerId { get; set; }

        public int NextCharacterId { get; set; }

        public List<int> FormerPlayers { get; set; } = new List<int>();

        /// <summary>Personajes en el orden en que se crearon (el orden importa para repetir la vida exacta).</summary>
        public List<CharacterData> Characters { get; set; } = new List<CharacterData>();

        public int NextSeedId { get; set; }

        /// <summary>Semanas en que despertó alguna semilla (para el límite por mes).</summary>
        public List<int> SeedAwakenings { get; set; } = new List<int>();

        public List<SeedData> Seeds { get; set; } = new List<SeedData>();

        public List<EconomyData> Economies { get; set; } = new List<EconomyData>();

        public List<LawChangeData> LawChanges { get; set; } = new List<LawChangeData>();

        public List<JournalData> Journal { get; set; } = new List<JournalData>();

        public List<PendingEventData> PendingEvents { get; set; } = new List<PendingEventData>();

        /// <summary>Las decisiones chicas del mes que esperan como cartas (null en guardados viejos o sin cartas).</summary>
        public List<PendingEventData>? Cards { get; set; }

        /// <summary>La forma de vivir (desde la versión 107; 0 = Vida intensa).</summary>
        public int Pace { get; set; }

        /// <summary>La forma de vivir que rige al cerrar el año, si el jugador la cambió (desde la versión 107).</summary>
        public int? NextPace { get; set; }

        /// <summary>Los momentos con "Decido yo desde ahora" (desde la versión 114; null si no hay).</summary>
        public List<string>? DecideYourself { get; set; }

        /// <summary>Las personas marcadas con estrella (desde la versión 114; null si no hay).</summary>
        public List<int>? PausePeople { get; set; }

        /// <summary>Las partes de la vida apagadas en "Qué te detiene el tiempo" (desde la versión 119; null si no hay).</summary>
        public List<string>? QuietTopics { get; set; }

        /// <summary>La semana en que el jugador tomó su vida con Desde los 18 (desde la versión 120; null = desde que nace).</summary>
        public int? TookOverWeek { get; set; }

        public List<EventRecordData> EventHistory { get; set; } = new List<EventRecordData>();

        /// <summary>Las empresas que conoce el mundo (desde la versión 6).</summary>
        public List<CompanyData> Companies { get; set; } = new List<CompanyData>();

        [System.ComponentModel.DefaultValue(1)]
        public int NextCompanyId { get; set; } = 1;

        /// <summary>Las bolsas de los países (desde la versión 73).</summary>
        public List<StockMarketData> StockMarkets { get; set; } = new List<StockMarketData>();

        /// <summary>Las noticias del mundo (desde la versión 10).</summary>
        public List<NewsData> News { get; set; } = new List<NewsData>();

        /// <summary>Las causas judiciales (desde la versión 14).</summary>
        public List<CourtCaseData> CourtCases { get; set; } = new List<CourtCaseData>();
    }
}
