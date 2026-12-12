namespace MistakesLife.Core.Presentation
{
    /// <summary>Una app del celular, lista para dibujar su ícono en la pantalla del celular.</summary>
    public sealed class AppView
    {
        public AppView(string appId, string name, int unread, string brand = "")
        {
            AppId = appId;
            Name = name;
            Unread = unread;
            Brand = brand;
        }

        /// <summary>Id de la app ("app.correo"): con él la pantalla elige el ícono y qué abrir.</summary>
        public string AppId { get; }

        /// <summary>El nombre de la app, ya traducido.</summary>
        public string Name { get; }

        /// <summary>
        /// La marca de la app en tu país, que elige su logo (07-12-2026): "laburo" o "vacante" para el
        /// portal de empleo, "mudate" o "mitecho" para la de casas y el id de tu banco
        /// ("banco.chile.tapp") para la del banco. Vacío en las apps que son iguales en todos los países.
        /// </summary>
        public string Brand { get; }

        /// <summary>Si tienes una cuota atrasada (solo la app del banco): su ícono lleva el timbre ATRASADA.</summary>
        public bool Late { get; set; }

        /// <summary>
        /// Descargar apps (idea 7 de los logos): la app llegó después de que miraste tu celular y todavía
        /// no la abres. Unity la muestra descargándose (un anillo que se llena) y con el timbre "Nueva".
        /// </summary>
        public bool IsNew { get; set; }

        /// <summary>Cuántas cosas nuevas tiene (en el correo, los correos sin leer). 0 si nada.</summary>
        public int Unread { get; }

        /// <summary>Si es el correo, que abre la bandeja.</summary>
        public bool IsMail => AppId == MailAppId;

        /// <summary>Id de la app del correo.</summary>
        public const string MailAppId = "app.correo";

        /// <summary>Id de la app del banco: viene con la cuenta (D6-1d) y guarda sus avisos.</summary>
        public const string BankAppId = "app.banco";

        /// <summary>Si es la app del banco, que abre los avisos de tu banco.</summary>
        public bool IsBank => AppId == BankAppId;
    }
}
