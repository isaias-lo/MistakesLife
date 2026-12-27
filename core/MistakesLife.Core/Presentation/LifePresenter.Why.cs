using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Los números te cuentan qué pasó (punto 4 aprobado por Isaias el 27-12-2026): por qué subió o bajó cada barra y en
    /// qué se fue la plata desde la última vez que avanzaste. Todo sale de lo que de verdad pasó (<see cref="LifeLedger"/>).
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántas causas se muestran; lo demás se junta en una línea para que la suma calce.</summary>
        public const int WhyLines = 3;

        /// <summary>Desde cuántos puntos algo es "lo que más pesó" del mes.</summary>
        public const int WeighsFrom = 4;

        /// <summary>Cuántas semanas atrás se mira para saber si un gasto es de los de siempre.</summary>
        private const int UsualWeeks = 13;

        /// <summary>El trozo de texto según cuánto avanzaste: "semana", "mes" o "ano".</summary>
        private string LedgerSpan(LifeLedger ledger)
        {
            int weeks = Session.World.Date.WeeksSince(ledger.Since);
            return weeks <= 2 ? "semana" : weeks <= 8 ? "mes" : "ano";
        }

        /// <summary>Por qué cambió esa barra desde la última vez que avanzaste, de lo que más la movió a lo que menos.</summary>
        public IReadOnlyList<WhyLineView> WhyOf(string bar)
        {
            LifeLedger? ledger = Session.World.Player.Ledger;
            if (ledger == null)
            {
                return new List<WhyLineView>();
            }

            var causes = ledger.Causes
                .Select(c => (Cause: c, Points: c.Points.TryGetValue(bar, out int p) ? p : 0))
                .Where(c => c.Points != 0)
                .OrderBy(c => c.Cause.Kind == StatCause.Other ? 1 : 0)
                .ThenByDescending(c => Math.Abs(c.Points))
                .ToList();
            int shown = causes.Count <= WhyLines + 1 ? causes.Count : WhyLines;
            List<WhyLineView> lines = causes.Take(shown).Select(c => WhyLine(c.Cause, c.Points)).ToList();
            int rest = causes.Skip(shown).Sum(c => c.Points);
            if (rest != 0)
            {
                lines.Add(new WhyLineView(T("ui.porque.varias"), string.Empty, PointsLabel(rest), rest > 0));
            }

            return lines;
        }

        /// <summary>"▲ 4" o "▼ 6".</summary>
        public static string PointsLabel(int points) => (points > 0 ? "▲ " : "▼ ") + Math.Abs(points);

        private WhyLineView WhyLine(StatCause cause, int points)
        {
            Character? person = cause.PersonId.HasValue ? Find(cause.PersonId.Value) : null;
            string side = points > 0 ? ".sube" : ".baja";
            string text = T("ui.porque." + StatCause.Other + side);
            string detail = string.Empty;
            switch (cause.Kind)
            {
                case StatCause.Moment when Session.Content.TryGetEvent(cause.Subject, out EventDefinition? definition) && definition != null:
                    string? name = person == null ? null : PersonName(definition, person);
                    text = FirstSentence(WithTest(WithPerson(T(definition.ResolvedTextKey), name)));
                    detail = cause.Choice.Length == 0 ? string.Empty
                        : Text("ui.origen.elegiste", FirstSentence(WithTest(WithPerson(T(cause.Choice), name))));
                    break;
                case StatCause.Action when HasText(cause.Subject):
                    text = FirstSentence(WithPerson(T(cause.Subject), person));
                    break;
                case StatCause.News when Session.Content.TryGetNews(cause.Subject, out NewsDefinition? news) && news != null:
                    text = FirstSentence(T(news.TextKeyFor(0)));
                    break;
                case StatCause.Message:
                    text = person == null ? T("ui.porque.mensaje.grupo") : Text("ui.porque.mensaje", person.FirstName);
                    break;
                case StatCause.Wish when Session.Content.Wish(cause.Subject) != null:
                    text = T("ui.porque.deseo" + side);
                    break;
                case StatCause.Routine:
                case StatCause.Rest:
                case StatCause.Age:
                case StatCause.Looks:
                    text = T("ui.porque." + cause.Kind + side);
                    break;
                case StatCause.Grief:
                case StatCause.InRed:
                case StatCause.Study:
                case StatCause.Failed:
                case StatCause.Therapy:
                case StatCause.Medicine:
                case StatCause.Videos:
                case StatCause.Home:
                case StatCause.Untreated:
                    text = T("ui.porque." + cause.Kind);
                    break;
            }

            return new WhyLineView(text, detail, PointsLabel(points), points > 0, person != null && person.IsAlive ? person.Id : (int?)null);
        }

        /// <summary>La primera frase de un texto, sin el punto: basta para saber de qué se habla.</summary>
        internal static string FirstSentence(string text)
        {
            int end = -1;
            foreach (string mark in new[] { ". ", "? ", "! ", ": " })
            {
                int at = text.IndexOf(mark, StringComparison.Ordinal);
                if (at > 0 && (end < 0 || at < end))
                {
                    end = mark[0] == '.' || mark[0] == ':' ? at : at + 1;
                }
            }

            return end > 0 ? text.Substring(0, end) : text.TrimEnd('.');
        }

        /// <summary>
        /// Tu mes en una línea (idea 26): lo que más movió una barra este período, si pesó de verdad y fue algo que
        /// hiciste o te pasó (no la rutina ni los años). Null si fue un período tranquilo.
        /// </summary>
        public LedgerNewsView? WhatWeighed()
        {
            LifeLedger? ledger = Session.World.Player.Ledger;
            if (ledger == null)
            {
                return null;
            }

            var top = ledger.Causes
                .Where(c => c.Kind == StatCause.Moment || c.Kind == StatCause.Action || c.Kind == StatCause.Wish || c.Kind == StatCause.InRed
                    || c.Kind == StatCause.Failed || c.Kind == StatCause.Untreated || c.Kind == StatCause.Therapy)
                .SelectMany(c => c.Points.Select(p => (Cause: c, Bar: p.Key, Points: p.Value)))
                .Where(x => Math.Abs(x.Points) >= WeighsFrom && x.Bar != "apariencia")
                .OrderByDescending(x => Math.Abs(x.Points))
                .FirstOrDefault();
            if (top.Cause == null)
            {
                return null;
            }

            WhyLineView line = WhyLine(top.Cause, top.Points);
            string bar = T("ui.barra." + top.Bar) + " " + line.Amount;
            return new LedgerNewsView(Text("ui.porque.pesaste." + LedgerSpan(ledger), line.Text, bar), top.Bar, line.PersonId);
        }

        /// <summary>En qué se fue tu plata desde la última vez que avanzaste; null si no entró ni salió nada.</summary>
        public MoneyWhyView? MoneyWhy()
        {
            Character player = Session.World.Player;
            LifeLedger? ledger = player.Ledger;
            if (ledger == null || ledger.Money.Count == 0)
            {
                return null;
            }

            decimal net = ledger.Money.Sum(m => m.Amount);
            string amount = MoneyLabel(Math.Abs(net));
            string span = LedgerSpan(ledger);
            string side = net > 0 ? "sube" : net < 0 ? "baja" : "igual";
            var lines = new List<WhyLineView>();
            AddMoney(lines, ledger.Money.Where(m => m.Amount > 0).Select(m => (MovementLine(m).Label, m.Amount)), 2, "ui.porque.plata.otros_ingresos");
            // Cada grupo de tu presupuesto es una línea; lo que no es de ninguno (un arreglo, una multa) va con su nombre.
            AddMoney(lines, ledger.Money.Where(m => m.Amount < 0)
                .GroupBy(m => StatementGroupOf(m) is string group && group != "otros" ? "ui.banco.grupo." + group : m.Id + "|" + m.Detail)
                .Select(g => (g.Key.StartsWith("ui.", StringComparison.Ordinal) ? T(g.Key) : MovementLine(g.First()).Label, g.Sum(m => m.Amount))),
                4, "ui.banco.grupo.otros");
            return new MoneyWhyView(
                net == 0 ? string.Empty : (net > 0 ? "▲ " : "▼ ") + amount,
                net >= 0,
                Text("ui.porque.plata.titulo." + side, amount),
                T("ui.porque.plata." + side + "." + span),
                lines,
                Unusual(player, ledger));
        }

        private void AddMoney(List<WhyLineView> lines, IEnumerable<(string Label, decimal Amount)> all, int most, string restKey)
        {
            List<(string Label, decimal Amount)> sorted = all.OrderByDescending(x => Math.Abs(x.Amount)).ToList();
            int shown = sorted.Count <= most ? sorted.Count : most - 1;
            foreach ((string label, decimal amount) in sorted.Take(shown))
            {
                lines.Add(new WhyLineView(FirstSentence(label), string.Empty, Signed(amount), amount > 0));
            }

            decimal rest = sorted.Skip(shown).Sum(x => x.Amount);
            if (rest != 0)
            {
                lines.Add(new WhyLineView(T(restKey), string.Empty, Signed(rest), rest > 0));
            }
        }

        /// <summary>El gasto más grande que no venías haciendo, si lo hay: es lo que explica por qué este período fue distinto.</summary>
        private string Unusual(Character player, LifeLedger ledger)
        {
            BankAccount? account = player.Account;
            if (account == null || ledger.Since.WeeksSince(account.Opened) < UsualWeeks)
            {
                // Con la cuenta recién abierta no se sabe qué es lo de siempre.
                return string.Empty;
            }

            var usual = new HashSet<string>(account.Movements
                .Where(m => m.Date.TotalWeeks < ledger.Since.TotalWeeks && ledger.Since.WeeksSince(m.Date) <= UsualWeeks)
                .Select(m => m.Id));
            BankMovement? biggest = ledger.Money.Where(m => m.Amount < 0 && !usual.Contains(m.Id)).OrderBy(m => m.Amount).FirstOrDefault();
            // Con un solo gasto, la línea de arriba ya lo dice.
            return biggest == null || ledger.Money.Count == 1 ? string.Empty : Text("ui.porque.plata.distinto", FirstSentence(MovementLine(biggest).Label));
        }
    }
}
