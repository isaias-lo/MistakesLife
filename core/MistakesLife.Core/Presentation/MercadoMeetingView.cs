using System.Collections.Generic;
using MistakesLife.Core.Economy;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La junta de accionistas de una empresa en la que tienes acciones (Mercado parte 4a): cuándo
    /// es, la tabla, el dividendo que proponen y lo que te tocaría, quién tiene los votos, cuánto
    /// necesitas para poner a alguien en el directorio, cómo votaste y, después, lo que salió.
    /// </summary>
    public sealed class MercadoMeetingView
    {
        public MercadoMeetingView(string instrumentId, string name, string dateLabel, bool held, IReadOnlyList<string> agenda, string dividendLabel,
            IReadOnlyList<MercadoOwnerView> owners, string seatLabel, bool canVote, StockMeetingVote vote, StockMeetingDirector director, string voteLabel, string resultLabel)
        {
            InstrumentId = instrumentId;
            Name = name;
            DateLabel = dateLabel;
            Held = held;
            Agenda = agenda;
            DividendLabel = dividendLabel;
            Owners = owners;
            SeatLabel = seatLabel;
            CanVote = canVote;
            Vote = vote;
            Director = director;
            VoteLabel = voteLabel;
            ResultLabel = resultLabel;
        }

        public string InstrumentId { get; }

        public string Name { get; }

        /// <summary>"abril · semana 3".</summary>
        public string DateLabel { get; }

        /// <summary>Si ya se hizo (entonces trae el resultado).</summary>
        public bool Held { get; }

        /// <summary>Los puntos de la tabla, en orden.</summary>
        public IReadOnlyList<string> Agenda { get; }

        /// <summary>"Proponen $18,40 por acción: a ti te tocarían $22.080."</summary>
        public string DividendLabel { get; }

        /// <summary>Quién tiene los votos: el controlador, los fondos, el resto y tú.</summary>
        public IReadOnlyList<MercadoOwnerView> Owners { get; }

        /// <summary>Lo que se necesita para poner a una persona en el directorio con voto acumulativo, y tus votos.</summary>
        public string SeatLabel { get; }

        /// <summary>Si todavía puedes votar desde el celular.</summary>
        public bool CanVote { get; }

        public StockMeetingVote Vote { get; }

        public StockMeetingDirector Director { get; }

        /// <summary>"Votaste a favor del dividendo y por la persona independiente", "Todavía no votas" o "No votaste".</summary>
        public string VoteLabel { get; }

        /// <summary>Lo que salió en la junta (vacío si todavía no se hace).</summary>
        public string ResultLabel { get; }

        /// <summary>Si todavía puedes decidir ir en persona al salón del hotel (parte 4b).</summary>
        public bool CanGoInPerson { get; set; }

        /// <summary>Si vas (o fuiste) a esta junta en persona.</summary>
        public bool InPerson { get; set; }

        /// <summary>"Vas en persona: Salón Los Andes del Hotel Cordillera" o "Fuiste en persona"; vacío si no.</summary>
        public string InPersonLabel { get; set; } = string.Empty;

        /// <summary>Lo que dice el acta de ti si pediste la palabra; vacío si no hablaste.</summary>
        public string SpokeLabel { get; set; } = string.Empty;
    }
}
