namespace MistakesLife.Core.Presentation
{
    /// <summary>Un escudo contra el robo (D8-E2c, pantalla G): un seguro con su precio al mes, o tus cuidados.</summary>
    public sealed class ShieldView
    {
        public ShieldView(string icon, string name, string detail, string price, bool active)
        {
            Icon = icon;
            Name = name;
            Detail = detail;
            Price = price;
            Active = active;
        }

        /// <summary>El dibujo (el ícono del servicio: 🛡️, 🏦, 🔐).</summary>
        public string Icon { get; }

        public string Name { get; }

        /// <summary>Qué cubre y qué no.</summary>
        public string Detail { get; }

        /// <summary>"$13.590" al mes, o "Gratis".</summary>
        public string Price { get; }

        /// <summary>Si lo tienes (contratado o con todos los cuidados).</summary>
        public bool Active { get; }
    }
}
