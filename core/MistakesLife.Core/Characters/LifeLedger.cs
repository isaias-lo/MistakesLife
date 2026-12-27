using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Characters
{
    /// <summary>
    /// "Los números te cuentan qué pasó" (punto 4 aprobado por Isaias el 27-12-2026): desde la última vez que
    /// avanzaste, cómo estaban tus estadísticas, qué las movió y qué plata entró y salió. Empieza de nuevo cada vez que
    /// vives otra semana, mes o año. Solo la lleva el jugador.
    /// </summary>
    public sealed class LifeLedger
    {
        private readonly List<StatCause> _causes = new List<StatCause>();
        private readonly List<BankMovement> _money = new List<BankMovement>();
        private StatCause? _current;

        public LifeLedger(GameDate since)
        {
            Since = since;
        }

        /// <summary>El día en que avanzaste por última vez: cuenta desde ahí.</summary>
        public GameDate Since { get; }

        /// <summary>Cómo estaba cada barra ese día.</summary>
        public SortedDictionary<string, int> Before { get; } = new SortedDictionary<string, int>(StringComparer.Ordinal);

        /// <summary>Lo que movió las barras, en el orden en que apareció.</summary>
        public IReadOnlyList<StatCause> Causes => _causes;

        /// <summary>Lo que entró y salió, sumado por cosa (cuatro cobros de lo mismo son una línea).</summary>
        public IReadOnlyList<BankMovement> Money => _money;

        /// <summary>
        /// Lo que cambie hasta cerrar el <c>using</c> es por esta causa. Si adentro empieza otra más precisa, manda esa.
        /// </summary>
        public IDisposable Because(StatCause cause) => new Scope(this, cause);

        internal void Record(string bar, int points)
        {
            if (points != 0)
            {
                StatCause cause = Entry(_current ?? new StatCause(StatCause.Other));
                cause.Points.TryGetValue(bar, out int had);
                cause.Points[bar] = had + points;
            }
        }

        internal void Record(BankMovement movement)
        {
            int at = _money.FindIndex(m => m.Id == movement.Id && m.Detail == movement.Detail && (m.Amount > 0) == (movement.Amount > 0));
            if (at < 0)
            {
                _money.Add(movement);
                return;
            }

            _money[at] = new BankMovement(movement.Date, movement.Id, _money[at].Amount + movement.Amount, movement.Detail);
        }

        /// <summary>Vuelve a poner una causa guardada.</summary>
        internal void Restore(StatCause cause) => _causes.Add(cause);

        private StatCause Entry(StatCause cause)
        {
            StatCause? known = _causes.FirstOrDefault(c => c.SameAs(cause));
            if (known == null)
            {
                // Una copia limpia: la causa que trae quien avisa no se toca.
                known = new StatCause(cause.Kind, cause.Subject, cause.Choice, cause.PersonId);
                _causes.Add(known);
            }

            return known;
        }

        private sealed class Scope : IDisposable
        {
            private readonly LifeLedger _ledger;
            private readonly StatCause? _outer;

            public Scope(LifeLedger ledger, StatCause cause)
            {
                _ledger = ledger;
                _outer = ledger._current;
                ledger._current = cause;
            }

            public void Dispose() => _ledger._current = _outer;
        }
    }
}
