using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Health;
using MistakesLife.Core.Life;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu carpeta de papeles (D15-5c, idea 19 aprobada por Isaias el 05-12-2026): los contratos,
    /// finiquitos, títulos, escrituras y licencias que tu vida dejó, cada uno con su mes y su
    /// timbre. Ver <see cref="PaperRules"/>.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>La carpeta, con los papeles de una pestaña (null: todos).</summary>
        public FolderView Folder(string? group)
        {
            Character player = Session.World.Player;
            var groups = new List<string> { string.Empty };
            groups.AddRange(PaperRules.Groups);
            var labels = groups.Select(g => T(g.Length == 0 ? "ui.carpeta.todo" : "ui.carpeta.grupo." + g)).ToList();
            List<PaperView> papers = PaperRules.Indexes(player.Papers, string.IsNullOrEmpty(group) ? null : group).Select(Paper).ToList();
            int count = player.Papers.Count;
            return new FolderView(Text("ui.carpeta.de", FullName(player)), T("ui.carpeta.titulo"), count == 1 ? T("ui.carpeta.un_papel") : Text("ui.carpeta.papeles", count), groups, labels, papers,
                T(count == 0 ? "ui.carpeta.vacia" : "ui.carpeta.vacia_pestana"));
        }

        /// <summary>Cuántos papeles tienes, para la fila de "Más" ("5 papeles").</summary>
        public string FolderCount()
        {
            int count = Session.World.Player.Papers.Count;
            return count == 1 ? T("ui.carpeta.un_papel") : Text("ui.carpeta.papeles", count);
        }

        /// <summary>Un papel de la carpeta, completo.</summary>
        public PaperView Paper(int index)
        {
            Character player = Session.World.Player;
            Paper paper = player.Papers[index];
            string group = PaperRules.GroupOf(paper.Kind);
            string when = paper.Week == null ? T("ui.carpeta.de_antes") : PaperDate(new GameDate(paper.Week.Value));
            var lines = new List<(string Label, string Value)>();
            string title = T("papel." + paper.Kind);
            string line = string.Empty;
            string stamp = T("papel.timbre." + paper.Kind);
            bool bad = false;
            bool latest = player.Papers.FindLastIndex(p => p.Kind == paper.Kind) == index;
            switch (paper.Kind)
            {
                case PaperRules.Contract:
                    line = Name(paper.Issuer);
                    lines.Add((T("ui.carpeta.linea.cargo"), Name(paper.Subject)));
                    lines.Add((T("ui.carpeta.linea.empresa"), line));
                    lines.Add((T("ui.carpeta.linea.firmado"), when));
                    lines.Add((T("ui.carpeta.linea.estado"), T(latest && player.PaperTrail?.ContractOpen == true ? "ui.carpeta.vigente" : "ui.carpeta.terminado")));
                    break;
                case PaperRules.Severance:
                    line = Name(paper.Issuer);
                    lines.Add((T("ui.carpeta.linea.empresa"), line));
                    lines.Add((T("ui.carpeta.linea.fecha"), when));
                    break;
                case PaperRules.Degree:
                    title = DegreeTitle(paper.Subject ?? string.Empty);
                    line = Name(paper.Issuer);
                    lines.Add((T("ui.carpeta.linea.titulo"), title));
                    if (line.Length > 0)
                    {
                        lines.Add((T("ui.carpeta.linea.institucion"), line));
                    }

                    lines.Add((T("ui.carpeta.linea.fecha"), when));
                    break;
                case PaperRules.School:
                    title = HasText("papel.licencia_escolar." + paper.Subject) ? T("papel.licencia_escolar." + paper.Subject) : title;
                    line = Name(paper.Subject);
                    lines.Add((T("ui.carpeta.linea.etapa"), line));
                    lines.Add((T("ui.carpeta.linea.fecha"), when));
                    break;
                case PaperRules.Lease:
                    line = Name(paper.Issuer);
                    lines.Add((T("ui.carpeta.linea.vivienda"), HomeName(paper.Subject)));
                    lines.Add((T("ui.carpeta.linea.comuna"), line));
                    lines.Add((T("ui.carpeta.linea.firmado"), when));
                    bool current = latest && player.Lease != null && player.Lease.TypeId == paper.Subject && player.Lease.CommuneId == paper.Issuer;
                    lines.Add((T("ui.carpeta.linea.estado"), T(current ? "ui.carpeta.vigente" : "ui.carpeta.terminado")));
                    break;
                case PaperRules.Deed:
                    line = Name(paper.Issuer);
                    lines.Add((T("ui.carpeta.linea.vivienda"), HomeName(paper.Subject)));
                    lines.Add((T("ui.carpeta.linea.comuna"), line));
                    lines.Add((T("ui.carpeta.linea.llaves"), when));
                    break;
                case PaperRules.SickLeave:
                    SickLeave? leave = player.SickLeaves.FirstOrDefault(l => l.Folio == paper.Number);
                    line = Name(paper.Subject);
                    lines.Add((T("ui.carpeta.linea.folio"), paper.Number.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                    lines.Add((T("ui.carpeta.linea.causa"), line));
                    lines.Add((T("ui.carpeta.linea.desde"), when));
                    SickLeaveStatus status = leave?.Status ?? SickLeaveStatus.Approved;
                    stamp = T("papel.timbre.licencia_medica." + status.ToString().ToLowerInvariant());
                    bad = status == SickLeaveStatus.Rejected || status == SickLeaveStatus.FinalRejected;
                    break;
                case PaperRules.Disability:
                    line = Name(paper.Issuer);
                    lines.Add((T("ui.carpeta.linea.causa"), line));
                    lines.Add((T("ui.carpeta.linea.fecha"), when));
                    stamp = T("papel.timbre.invalidez." + (paper.Subject ?? string.Empty).ToLowerInvariant());
                    bad = paper.Subject != nameof(DisabilityStatus.Approved);
                    break;
            }

            return new PaperView(index, paper.Kind, group, T("ui.carpeta.grupo." + group), title, line, when, stamp, bad, lines,
                HasText("papel.nota." + paper.Kind) ? T("papel.nota." + paper.Kind) : string.Empty);
        }

        /// <summary>El mes y la edad de un papel ("enero · 24 años"), siempre con la edad: un papel se lee años después.</summary>
        private string PaperDate(GameDate date) =>
            string.Format(System.Globalization.CultureInfo.InvariantCulture, T("ui.fecha.otro_ano"), T("ui.mes." + date.Month), AgeLabel(Session.World.Player, date));

        private string Name(string? id) => string.IsNullOrEmpty(id) ? string.Empty : T(id!);

        private string HomeName(string? typeId) =>
            string.IsNullOrEmpty(typeId) ? string.Empty : T(HasText(typeId + ".titulo") ? typeId + ".titulo" : typeId!);
    }
}
