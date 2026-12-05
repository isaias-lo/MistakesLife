namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La casa que estás viendo para comprar (D7b-1b), en la app de casas: cuál es, con qué corredor,
    /// en qué va (visita pedida, ya la viste, ofreciste menos, la elegiste) y lo que puedes hacer ahora.
    /// </summary>
    public sealed class HomeVisitView
    {
        public HomeVisitView(string listingId, string typeId, string formId, string classId, string title, string priceLabel, string agentName,
            int agentId, string stage, string statusLabel, bool canChoose, bool canOffer, string offerLabel)
        {
            ListingId = listingId;
            TypeId = typeId;
            FormId = formId;
            ClassId = classId;
            Title = title;
            PriceLabel = priceLabel;
            AgentName = agentName;
            AgentId = agentId;
            Stage = stage;
            StatusLabel = statusLabel;
            CanChoose = canChoose;
            CanOffer = canOffer;
            OfferLabel = offerLabel;
        }

        /// <summary>El aviso de donde salió (puede que ya no esté en la app este mes).</summary>
        public string ListingId { get; }

        public string TypeId { get; }

        /// <summary>La forma de la vivienda, para la foto ("vivienda.departamento").</summary>
        public string FormId { get; }

        /// <summary>La clase de la vivienda, para la foto.</summary>
        public string ClassId { get; }

        /// <summary>"Depto de 2 dormitorios · Maipú".</summary>
        public string Title { get; }

        /// <summary>El precio acordado o el publicado: "UF 2.370".</summary>
        public string PriceLabel { get; }

        /// <summary>El nombre del corredor ("Carla Muñoz Soto").</summary>
        public string AgentName { get; }

        public int AgentId { get; }

        /// <summary>"visita", "vista", "oferta" o "elegida".</summary>
        public string Stage { get; }

        /// <summary>"Visita el 12 de marzo con Carla, corredora" o "El dueño contesta tu oferta de UF 2.250 en unos días".</summary>
        public string StatusLabel { get; }

        /// <summary>Si puede decir "me la quedo" ahora (ya la vio).</summary>
        public bool CanChoose { get; }

        /// <summary>Si puede ofrecer menos ahora (ya la vio y no ha ofrecido).</summary>
        public bool CanOffer { get; }

        /// <summary>"Ofrecer UF 2.250" (vacío si no puede).</summary>
        public string OfferLabel { get; }

        /// <summary>Si ya la eligió y falta decidir cómo pagarla: abre "¿Cómo la pagas?" (D7b-1c).</summary>
        public bool CanPay { get; set; }

        /// <summary>Si ya está haciendo los papeles (D7b-2): se ven en "Mis trámites" y no se puede "seguir buscando" sin echarse atrás.</summary>
        public bool HasPaperwork { get; set; }
    }
}
