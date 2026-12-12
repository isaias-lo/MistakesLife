using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>La liquidación de la casa que vendiste (D7b-3c), en papel con timbre VENDIDA, y su última foto.</summary>
    public sealed class SoldHomeView
    {
        public SoldHomeView(string title, string heading, string stamp, IReadOnlyList<SellLineView> lines, string netTitle, string net, bool netGood,
            string gainTitle, string gain, string gainNote, string lastTitle, string typeId, string formId, string classId, string brand)
        {
            Title = title;
            Heading = heading;
            Stamp = stamp;
            Lines = lines;
            NetTitle = netTitle;
            Net = net;
            NetGood = netGood;
            GainTitle = gainTitle;
            Gain = gain;
            GainNote = gainNote;
            LastTitle = lastTitle;
            TypeId = typeId;
            FormId = formId;
            Class = classId;
            Brand = brand;
        }

        public string Title { get; }

        /// <summary>"NOVIEMBRE · CASA PAREADA · MAIPÚ".</summary>
        public string Heading { get; }

        public string Stamp { get; }

        public IReadOnlyList<SellLineView> Lines { get; }

        public string NetTitle { get; }

        public string Net { get; }

        public bool NetGood { get; }

        public string GainTitle { get; }

        public string Gain { get; }

        public string GainNote { get; }

        /// <summary>"La última vez · noviembre".</summary>
        public string LastTitle { get; }

        public string TypeId { get; }

        public string FormId { get; }

        public string Class { get; }

        public string Brand { get; }

        /// <summary>Si la vendiste hace menos de un año (se muestra en Dónde vives).</summary>
        public bool Recent { get; set; }
    }
}
