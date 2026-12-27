namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un botón para algo que el jugador decide por su cuenta (un momento "a_pedido": pedir un
    /// aumento, tomar vacaciones, renunciar). Al apretarlo se llama a
    /// <see cref="Game.LifeSession.Request"/> con <see cref="EventId"/>.
    /// </summary>
    public sealed class ActionView
    {
        public ActionView(string eventId, string label, bool opensBank = false, string? note = null, string? icon = null)
        {
            EventId = eventId;
            Label = label;
            OpensBank = opensBank;
            Note = note;
            Icon = icon;
        }

        /// <summary>
        /// Si el momento es abrir tu cuenta (sus opciones abren una cuenta en un banco): la pantalla
        /// puede mostrar en su lugar los bancos para elegir (<see cref="LifePresenter.BankOffers"/>).
        /// </summary>
        public bool OpensBank { get; }

        /// <summary>El momento que se pide.</summary>
        public string EventId { get; }

        /// <summary>El dibujo del botón ("subir", "puerta"); null si el paquete no lo trae.</summary>
        public string? Icon { get; }

        /// <summary>El texto del botón ("Pedir un aumento").</summary>
        public string Label { get; }

        /// <summary>
        /// Qué trae decidirlo, en una línea ("Descansas: suben tu energía, tu felicidad y tu salud"),
        /// para mostrarlo debajo del botón; null si el paquete no la escribe (clave del botón + ".nota").
        /// </summary>
        public string? Note { get; }
    }
}
