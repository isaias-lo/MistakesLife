using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>Lo que movió los números del jugador desde que avanzó por última vez (ver LifeLedger).</summary>
    internal sealed class LifeLedgerData
    {
        public int Since { get; set; }

        public Dictionary<string, int> Before { get; set; } = new Dictionary<string, int>();

        public List<StatCauseData> Causes { get; set; } = new List<StatCauseData>();

        public List<BankMovementData> Money { get; set; } = new List<BankMovementData>();
    }
}
