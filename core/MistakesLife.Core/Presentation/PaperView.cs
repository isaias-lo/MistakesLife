using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un papel de tu carpeta (D15-5c): su nombre, quién lo dio, cuándo, su pestaña, su timbre y,
    /// al abrirlo, sus líneas ("Cargo · Vendedor").
    /// </summary>
    public sealed class PaperView
    {
        public PaperView(int index, string kind, string group, string groupLabel, string title, string line, string when, string stamp, bool bad,
            IReadOnlyList<(string Label, string Value)> lines, string note)
        {
            Index = index;
            Kind = kind;
            Group = group;
            GroupLabel = groupLabel;
            Title = title;
            Line = line;
            When = when;
            Stamp = stamp;
            Bad = bad;
            Lines = lines;
            Note = note;
        }

        /// <summary>Su lugar en la carpeta, para abrirlo con <see cref="LifePresenter.Paper"/>.</summary>
        public int Index { get; }

        /// <summary>Qué papel es ("contrato", "finiquito"...), para su ícono.</summary>
        public string Kind { get; }

        /// <summary>Su pestaña ("trabajo", "estudios", "casa", "salud").</summary>
        public string Group { get; }

        /// <summary>El nombre de su pestaña ("Trabajo").</summary>
        public string GroupLabel { get; }

        /// <summary>El nombre del papel ("Contrato de trabajo").</summary>
        public string Title { get; }

        /// <summary>Quién lo dio o de qué es ("Jumbo"), o vacío.</summary>
        public string Line { get; }

        /// <summary>Cuándo ("enero · 24 años"), o "De antes" si es de antes de la carpeta.</summary>
        public string When { get; }

        /// <summary>Su timbre, con la palabra escrita ("Firmado", "Rechazada").</summary>
        public string Stamp { get; }

        /// <summary>Si el timbre es malo (va en rojo y con su palabra).</summary>
        public bool Bad { get; }

        /// <summary>Lo que dice el papel, una línea por dato.</summary>
        public IReadOnlyList<(string Label, string Value)> Lines { get; }

        /// <summary>Para qué te sirve en la vida real ("Te lo piden al postular a un crédito"), o vacío.</summary>
        public string Note { get; }

        /// <summary>
        /// Cuándo vence (idea 29): "Vence en julio" si vence este mes o el que viene; vacío si no vence
        /// pronto. La carpeta avisa con un mes de anticipación.
        /// </summary>
        public string Expires { get; set; } = string.Empty;

        /// <summary>Si este papel lleva tu firma (contratos, finiquitos, arriendos, escrituras; idea 34).</summary>
        public bool Signable { get; set; }
    }
}
