using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Health;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu pieza" de la invalidez (D8-3b parte 3, bocetos aprobados por Isaias el 05-12-2026): las
    /// ayudas técnicas, cómo conseguirlas y lo que puedes y no puedes hacer.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>"Tu pieza" (boceto A), o null si no tiene una invalidez aprobada con ayudas en su país.</summary>
        public DisabilityHomeView? DisabilityHome()
        {
            Character player = Session.World.Player;
            IReadOnlyList<DisabilityAidDefinition> options = DisabilityAidRules.Options(Session.Content, player);
            DisabilitySequelDefinition? sequel = DisabilityAidRules.Sequel(Session.Content, player);
            if (sequel == null || options.Count == 0)
            {
                return null;
            }

            var aids = options.Select(a =>
            {
                DisabilityAid? entry = DisabilityAidRules.Find(player, a.Id);
                bool have = entry?.Status == DisabilityAidStatus.Have;
                string stamp = entry == null ? string.Empty : T("ui.ayuda.estado." + StatusKey(entry));
                bool canChoose = !have && entry?.Status != DisabilityAidStatus.Applied;
                return new DisabilityAidRowView(a.Id, T(a.Id), T(a.Id + ".detalle"), stamp, have, canChoose, AidSceneId(a.Id));
            }).ToList();

            IReadOnlyList<string> restored = DisabilityAidRules.Restored(Session.Content, player);
            var chips = sequel.Can.Select(c => new DisabilityChipView(T(c), DisabilityChipView.Can))
                .Concat(sequel.Cannot.Where(restored.Contains).Select(c => new DisabilityChipView(T(c), DisabilityChipView.Restored)))
                .Concat(sequel.Cannot.Where(c => !restored.Contains(c)).Select(c => new DisabilityChipView(T(c), DisabilityChipView.Cannot)))
                .ToList();
            return new DisabilityHomeView(T("ui.ayuda.tu_pieza"), T(sequel.Id), aids, chips,
                restored.Count > 0 ? T("ui.ayuda.volviste.nota") : string.Empty, aids.Any(a => a.Have));
        }

        /// <summary>El objeto de la escena de una ayuda: "ayuda.silla_ruedas" se ve como "escena.casa.silla_ruedas".</summary>
        public static string AidSceneId(string aidId) => "escena.casa." + aidId.Substring(aidId.IndexOf('.') + 1);

        private static string StatusKey(DisabilityAid entry) => entry.Status switch
        {
            DisabilityAidStatus.Have => entry.Way,
            DisabilityAidStatus.WaitingCall => "espera",
            DisabilityAidStatus.Applied => "postulaste",
            _ => "rechazada",
        };

        /// <summary>La hoja de una ayuda (boceto B): pagar o esperar. Null si no sirve para su secuela.</summary>
        public DisabilityAidSheetView? DisabilityAidSheet(string aidId)
        {
            Character player = Session.World.Player;
            DisabilityAidDefinition? aid = DisabilityAidRules.Options(Session.Content, player).FirstOrDefault(a => a.Id == aidId);
            if (aid == null)
            {
                return null;
            }

            var world = Session.World;
            var ways = new List<DisabilityAidWayView>();
            decimal price = DisabilityAidRules.PriceToday(world, player, aid, used: false);
            ways.Add(BuyWay(aid, DisabilityAid.New, price, DisabilityAidRules.CanBuy(world, Session.Content, player, aid.Id, used: false)));
            if (aid.UsedPrice > 0)
            {
                decimal used = DisabilityAidRules.PriceToday(world, player, aid, used: true);
                ways.Add(BuyWay(aid, DisabilityAid.Used, used, DisabilityAidRules.CanBuy(world, Session.Content, player, aid.Id, used: true)));
            }

            StateAidProgramDefinition? program = DisabilityAidRules.StateAid(Session.Content, player);
            var requirements = new List<string>();
            if (aid.StateFunded && program != null)
            {
                bool open = DisabilityAidRules.CallOpen(world, program);
                string months = string.Join(" y ", program.ApplicationMonths.Select(m => T("ui.mes." + m)));
                bool canApply = DisabilityAidRules.CanApply(Session.Content, player, aid.Id);
                ways.Add(new DisabilityAidWayView(DisabilityAid.State, Text("ui.ayuda.via.estado", T(program.Id)),
                    Text("ui.ayuda.via.estado.detalle", months, T("ui.mes." + program.AnswerMonth)), T("ui.ayuda.via.estado.precio"),
                    canApply, canApply ? string.Empty : T("ui.ayuda.ya_postulaste")));
                bool registered = DisabilityRules.DegreeOf(player) != DisabilityDegree.None;
                bool lowIncome = DisabilityAidRules.IncomeShare(Session.Content, player) <= program.IncomeShare;
                requirements.Add(Text(registered ? "ui.ayuda.requisito.cumple" : "ui.ayuda.requisito.falta", T("ui.ayuda.requisito.registro")));
                requirements.Add(Text(lowIncome ? "ui.ayuda.requisito.cumple" : "ui.ayuda.requisito.falta",
                    Text("ui.ayuda.requisito.ingresos", (int)Math.Round(program.IncomeShare * 100))));
                requirements.Add(Text("ui.ayuda.requisito.cumple", T("ui.ayuda.requisito.medica")));
                requirements.Add(T(open ? "ui.ayuda.convocatoria.abierta" : "ui.ayuda.convocatoria.cerrada"));
            }

            decimal income = MonthlyIncomeToday(player);
            string weight = income > 0
                ? Text("ui.ayuda.peso", MoneyLabel(income), (int)Math.Round(price * 100 / income))
                : string.Empty;

            DisabilityAid? entry = DisabilityAidRules.Find(player, aid.Id);
            string status = entry == null ? string.Empty : entry.Status switch
            {
                DisabilityAidStatus.Have => Text("ui.ayuda.hoja.tienes." + entry.Way, MonthLabel(entry.Got ?? world.Date)),
                DisabilityAidStatus.WaitingCall => Text("ui.ayuda.hoja.espera", program == null ? string.Empty : T("ui.mes." + program.ApplicationMonths.Min())),
                DisabilityAidStatus.Applied => Text("ui.ayuda.hoja.postulaste", program == null ? string.Empty : T("ui.mes." + program.AnswerMonth)),
                _ => Text("ui.ayuda.hoja.rechazada", T(entry.RejectionReason)),
            };
            return new DisabilityAidSheetView(aid.Id, T(aid.Id), T(aid.Id + ".detalle"), ways, weight, status, requirements);
        }

        private DisabilityAidWayView BuyWay(DisabilityAidDefinition aid, string way, decimal price, bool enabled)
        {
            string note = string.Empty;
            if (!enabled)
            {
                DisabilityAid? entry = DisabilityAidRules.Find(Session.World.Player, aid.Id);
                note = T(entry?.Status == DisabilityAidStatus.Have ? "ui.ayuda.ya_tienes"
                    : entry?.Status == DisabilityAidStatus.Applied ? "ui.ayuda.ya_postulaste" : "ui.ayuda.no_alcanza");
            }

            return new DisabilityAidWayView(way, T("ui.ayuda.via." + way), T("ui.ayuda.via." + way + ".detalle"), MoneyLabel(price), enabled, note);
        }

        /// <summary>Lo que gana al mes hoy: su sueldo y su pensión de invalidez.</summary>
        private decimal MonthlyIncomeToday(Character player)
        {
            CountryEconomy? economy = player.Residence == null ? null : Session.World.EconomyOf(player.Residence.CountryId);
            decimal income = (player.Job?.BaseSalary ?? 0) + (player.Disability?.Status == DisabilityStatus.Approved ? player.Disability.Pension : 0);
            return economy == null ? income : PayrollCalculator.ToToday(income, economy.PriceIndex);
        }

        /// <summary>
        /// La ayuda de la que habla la resolución de Senadis que trae adjunta un correo (su
        /// <see cref="MailView.Index"/>), o null si ese correo no trae una (D8-3b parte 3, boceto C).
        /// </summary>
        public string? MailStateAid(int index)
        {
            Character player = Session.World.Player;
            if (player.Mail == null || player.Disability == null || index < 0 || index >= player.Mail.Messages.Count)
            {
                return null;
            }

            Devices.MailMessage message = player.Mail.Messages[index];
            if (Session.Content.Mail(message.MailId)?.Attachment != MailDefinition.StateAidAttachment)
            {
                return null;
            }

            // La última postulación que ya tenía respuesta cuando llegó el correo.
            return player.Disability.Aids
                .Where(a => a.Way == DisabilityAid.State && a.Applied != null && a.Applied.Value <= message.Date
                    && (a.Status == DisabilityAidStatus.Have || a.Status == DisabilityAidStatus.Rejected))
                .OrderByDescending(a => a.Applied!.Value)
                .Select(a => a.AidId)
                .FirstOrDefault();
        }

        /// <summary>Compra la ayuda, nueva o usada.</summary>
        public void BuyDisabilityAid(string aidId, bool used) => Session.BuyDisabilityAid(aidId, used);

        /// <summary>Postula la ayuda al Estado (o queda esperando que abra la convocatoria).</summary>
        public void ApplyDisabilityAid(string aidId) => Session.ApplyDisabilityAid(aidId);
    }
}
