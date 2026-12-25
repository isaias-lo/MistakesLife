using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Economy;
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
                T(count == 0 ? "ui.carpeta.vacia" : "ui.carpeta.vacia_pestana"))
            {
                ExpiringLabel = ExpiringLabel(),
            };
        }

        /// <summary>"1 papel vence pronto", "2 papeles vencen pronto" o vacío (idea 29).</summary>
        public string ExpiringLabel()
        {
            Character player = Session.World.Player;
            int expiring = Enumerable.Range(0, player.Papers.Count).Count(i => Expiry(player, i) != null);
            return expiring == 0 ? string.Empty : expiring == 1 ? T("ui.carpeta.vence_uno") : Text("ui.carpeta.vencen", expiring);
        }

        /// <summary>
        /// Cuándo vence ese papel si vence pronto (idea 29): el arriendo vigente al que le quedan dos
        /// meses o menos, o el contrato vigente con fecha de salida (renunciaste con aviso). Null si no.
        /// </summary>
        private GameDate? Expiry(Character player, int index)
        {
            Paper paper = player.Papers[index];
            if (player.Papers.FindLastIndex(p => p.Kind == paper.Kind) != index)
            {
                return null;
            }

            GameDate today = Session.World.Date;
            if (paper.Kind == PaperRules.Lease && player.Lease != null && player.Lease.TypeId == paper.Subject && player.Lease.CommuneId == paper.Issuer
                && player.Lease.MonthsLeft > 0 && player.Lease.MonthsLeft <= ExpiryWarningMonths)
            {
                // Con un mes que le queda, vence este mes; con dos, el que viene.
                return MonthsAhead(today, player.Lease.MonthsLeft - 1);
            }

            if (paper.Kind == PaperRules.Contract && player.PaperTrail?.ContractOpen == true && player.Job?.LeavingWeek is int leaving)
            {
                var end = new GameDate(leaving);
                int months = StatusRules.MonthsBetween(today, end);
                return end >= today && months < ExpiryWarningMonths ? end : (GameDate?)null;
            }

            return null;
        }

        /// <summary>Con cuántos meses la carpeta avisa que un papel vence: este mes y el que viene.</summary>
        public const int ExpiryWarningMonths = 2;

        /// <summary>Una semana del mes que está <paramref name="months"/> meses después del de hoy.</summary>
        private static GameDate MonthsAhead(GameDate today, int months)
        {
            int key = (today.Year * 12) + today.Month - 1 + months;
            GameDate date = today;
            while ((date.Year * 12) + date.Month - 1 < key)
            {
                date = date.AddWeeks(1);
            }

            return date;
        }

        /// <summary>Si ya tienes firma (dibujada o con tu nombre).</summary>
        public bool HasSignature => Session.World.Player.Signature != null;

        /// <summary>Los trazos de tu firma, de 0 a 1 dentro del recuadro; vacío si firmaste con tu nombre o no firmas.</summary>
        public IReadOnlyList<IReadOnlyList<(float X, float Y)>> SignatureStrokes() => SignatureRules.Decode(Session.World.Player.Signature);

        /// <summary>Tu nombre, como va en la firma "con tu nombre".</summary>
        public string SignatureName => FullName(Session.World.Player);

        /// <summary>Guarda la firma que dibujaste (idea 34). Devuelve false si fue solo un toque y no alcanza a ser firma.</summary>
        public bool SaveSignature(IReadOnlyList<IReadOnlyList<(float X, float Y)>> strokes)
        {
            string? encoded = SignatureRules.Encode(strokes);
            if (encoded == null)
            {
                return false;
            }

            Session.World.Player.Signature = encoded;
            return true;
        }

        /// <summary>Firma tocando "Firmar": tu nombre escrito a mano, la otra forma de firmar.</summary>
        public void SignWithName() => Session.World.Player.Signature = string.Empty;

        /// <summary>Cuántos papeles tienes, para la fila de "Más" ("5 papeles").</summary>
        public string FolderCount()
        {
            int count = Session.World.Player.Papers.Count;
            string papers = count == 1 ? T("ui.carpeta.un_papel") : Text("ui.carpeta.papeles", count);
            string expiring = ExpiringLabel();
            return expiring.Length == 0 ? papers : papers + " · " + expiring;
        }

        /// <summary>El número de un papel de la carpeta (en la herencia, cuál de tus herencias es).</summary>
        public int PaperNumber(int index) => Session.World.Player.Papers[index].Number;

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
                    if (latest && player.PaperTrail?.ContractOpen == true && player.Job?.Kind == JobKind.Employee)
                    {
                        // Paso 1b: el contrato vigente dice si es a plazo fijo o indefinido.
                        lines.Add((T("ui.carpeta.linea.tipo_contrato"), T(player.Job.IsFixedTerm ? "ui.carpeta.plazo_fijo" : "ui.carpeta.indefinido")));
                    }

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
                case PaperRules.Meeting:
                    // La credencial de la junta (Mercado 4b): la empresa, con cuántas acciones votaste y cuándo.
                    line = Name(paper.Subject);
                    lines.Add((T("ui.carpeta.linea.empresa"), line));
                    lines.Add((T("ui.carpeta.linea.acciones"), MercadoNumber(paper.Number, 0)));
                    lines.Add((T("ui.carpeta.linea.fecha"), when));
                    break;
                case PaperRules.RentDemand:
                    // El cobro por escrito (D7b-3b-2, idea 5): tu casa, cuántos meses te debía y cuándo, firmado por ti.
                    line = Name(paper.Issuer);
                    lines.Add((T("ui.carpeta.linea.vivienda"), HomeName(paper.Subject)));
                    lines.Add((T("ui.carpeta.linea.meses_debe"), paper.Number.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                    lines.Add((T("ui.carpeta.linea.fecha"), when));
                    break;
                case PaperRules.RentLawsuit:
                    // La demanda (D7b-3b-2): con qué ley, cuántos meses debía y si ya te devolvieron la casa.
                    line = Name(paper.Issuer);
                    lines.Add((T("ui.carpeta.linea.vivienda"), HomeName(paper.Subject)));
                    if (line.Length > 0)
                    {
                        lines.Add((T("ui.carpeta.linea.ley"), line));
                    }

                    lines.Add((T("ui.carpeta.linea.meses_debe"), paper.Number.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                    lines.Add((T("ui.carpeta.linea.fecha"), when));
                    bool open = latest && player.Home?.Rental?.Trouble == RentTroubleStage.Lawsuit;
                    stamp = T(open ? "papel.timbre.demanda_arriendo.en_curso" : "papel.timbre.demanda_arriendo.terminada");
                    break;
                case PaperRules.MortgageLawsuit:
                    // La demanda del banco (D7b-3d): con qué ley, cuántos dividendos debías y cómo terminó.
                    line = Name(paper.Issuer);
                    lines.Add((T("ui.carpeta.linea.vivienda"), HomeName(paper.Subject)));
                    if (line.Length > 0)
                    {
                        lines.Add((T("ui.carpeta.linea.ley"), line));
                    }

                    lines.Add((T("ui.carpeta.linea.dividendos_debe"), paper.Number.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                    lines.Add((T("ui.carpeta.linea.fecha"), when));
                    if (latest && player.Home?.Foreclosure is Economy.HomeForeclosure lawsuit && lawsuit.Sued && !lawsuit.Auctioned)
                    {
                        stamp = T("papel.timbre.demanda_hipotecaria.en_curso");
                    }
                    else if (latest && (player.ForeclosedHome != null || player.Home?.Foreclosure?.Auctioned == true))
                    {
                        stamp = T("papel.timbre.demanda_hipotecaria.rematada");
                        bad = true;
                    }
                    else
                    {
                        stamp = T("papel.timbre.demanda_hipotecaria.pagada");
                    }

                    break;
                case PaperRules.Inheritance:
                    // La ficha de la herencia (F2c-2): en la carpeta, quién murió y cuánto te tocó; se abre completa.
                    InheritanceView? inheritance = InheritanceSheet(paper.Number);
                    if (inheritance != null)
                    {
                        line = inheritance.DeceasedName;
                        lines.Add((T("ui.carpeta.linea.de"), inheritance.DeceasedName));
                        lines.Add((inheritance.YourLabel, inheritance.YourAmount));
                        lines.Add((T("ui.carpeta.linea.fecha"), when));
                        stamp = inheritance.Stamp;
                        bad = inheritance.StampBad;
                    }

                    break;
                case PaperRules.Disability:
                    line = Name(paper.Issuer);
                    lines.Add((T("ui.carpeta.linea.causa"), line));
                    lines.Add((T("ui.carpeta.linea.fecha"), when));
                    stamp = T("papel.timbre.invalidez." + (paper.Subject ?? string.Empty).ToLowerInvariant());
                    bad = paper.Subject != nameof(DisabilityStatus.Approved);
                    break;
            }

            GameDate? expires = Expiry(player, index);
            return new PaperView(index, paper.Kind, group, T("ui.carpeta.grupo." + group), title, line, when, stamp, bad, lines,
                HasText("papel.nota." + paper.Kind) ? T("papel.nota." + paper.Kind) : string.Empty)
            {
                Expires = expires is GameDate end ? Text("ui.carpeta.vence", MonthLabel(end)) : string.Empty,
                Signable = SignatureRules.SignedKinds.Contains(paper.Kind),
            };
        }

        /// <summary>El mes y la edad de un papel ("enero · 24 años"), siempre con la edad: un papel se lee años después.</summary>
        private string PaperDate(GameDate date) =>
            string.Format(System.Globalization.CultureInfo.InvariantCulture, T("ui.fecha.otro_ano"), T("ui.mes." + date.Month), AgeLabel(Session.World.Player, date));

        private string Name(string? id) => string.IsNullOrEmpty(id) ? string.Empty : T(id!);

        private string HomeName(string? typeId) =>
            string.IsNullOrEmpty(typeId) ? string.Empty : T(HasText(typeId + ".titulo") ? typeId + ".titulo" : typeId!);
    }
}
