using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Un precio que puedes pedir por tu casa (D7b-3c): su paso, cuánto tarda y lo que te quedaría.</summary>
    public sealed class SellPriceView
    {
        public SellPriceView(int index, string tag, string wait, string big, string small, IReadOnlyList<SellLineView> lines, string netTitle, string net, bool netGood)
        {
            Index = index;
            Tag = tag;
            Wait = wait;
            Big = big;
            Small = small;
            Lines = lines;
            NetTitle = netTitle;
            Net = net;
            NetGood = netGood;
        }

        public int Index { get; }

        /// <summary>"−5 %", "Tasación", "+5 %".</summary>
        public string Tag { get; }

        /// <summary>"unos 3 meses".</summary>
        public string Wait { get; }

        /// <summary>El precio en grande (pesos en Chile, dólares en Argentina).</summary>
        public string Big { get; }

        /// <summary>El precio chico al lado (UF en Chile, pesos en Argentina).</summary>
        public string Small { get; }

        /// <summary>El papel "si se vende a ese precio": te pagan, debes al banco, prepago, corredor, gastos, impuesto.</summary>
        public IReadOnlyList<SellLineView> Lines { get; }

        public string NetTitle { get; }

        public string Net { get; }

        public bool NetGood { get; }
    }
}
