namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una cosa que puedes hacer en tu banco (rediseño del banco por dentro, opción 2A aprobada por
    /// Isaias el 26-12-2026): un verbo ("Pedir plata prestada") con un dato de hoy. Si todavía no
    /// puedes, va apagada con lo que de verdad te falta, para saber cómo llegar.
    /// </summary>
    public sealed class BankActionView
    {
        public BankActionView(string door, string icon, string title, string fact, bool bad = false, bool locked = false)
        {
            Door = door;
            Icon = icon;
            Title = title;
            Fact = fact;
            Bad = bad;
            Locked = locked;
        }

        /// <summary>Qué parte del banco abre: una de las constantes de <see cref="BankDoorView"/>.</summary>
        public string Door { get; }

        /// <summary>El nombre de su ícono ("pedir", "tarjeta", "puntaje", "gastos", "guardar", "casa").</summary>
        public string Icon { get; }

        /// <summary>"Subir tu puntaje".</summary>
        public string Title { get; }

        /// <summary>"614 · Buen pagador" o, si está apagada, lo que te falta.</summary>
        public string Fact { get; }

        /// <summary>Si el dato es malo (cuotas atrasadas, registro de morosos): va en rojo y con su palabra.</summary>
        public bool Bad { get; }

        /// <summary>Si hoy no te lo darían: se ve apagada, con candado y su requisito real.</summary>
        public bool Locked { get; }
    }
}
