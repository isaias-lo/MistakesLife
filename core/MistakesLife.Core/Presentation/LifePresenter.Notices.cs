using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Economy;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Los avisos que bajan (D15-5b, idea 13): después de que pasa el tiempo, cada app que tiene
    /// algo nuevo avisa arriba de la pantalla con su nombre y su color, como un celular de verdad.
    /// Así nada interactivo se pierde aunque el jugador no abra el celular. No se guarda: es solo
    /// para la pantalla, y lo que no se toca sigue sin leer en el celular.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántos avisos bajan a la vez; si hay más apps con algo, el último dice cuántas faltan.</summary>
        public const int MaxNotices = 3;

        /// <summary>
        /// Avisos agrupados (D15-6e, idea 31): cuántas líneas muestra un aviso que junta varias cosas
        /// de la misma app; el resto queda en "y N más".
        /// </summary>
        public const int NoticeLines = 3;

        // Cuántas cosas sin ver tenía cada app la última vez que se avisó (null: todavía no se preguntó).
        private Dictionary<string, int>? _noticed;

        /// <summary>
        /// Lo nuevo desde la última vez que se preguntó, una línea por app, en el orden del celular.
        /// La primera vez solo anota lo que hay (lo que ya estaba sin leer no vuelve a bajar),
        /// salvo la plata que llegó al banco, que avisa como siempre (<see cref="TakeBankNotices"/>).
        /// </summary>
        public IReadOnlyList<NoticeView> TakeNotices()
        {
            var notices = new List<NoticeView>();
            Character player = Session.World.Player;
            PhoneView phone = Phone();
            bool first = _noticed == null;
            Dictionary<string, int> before = _noticed ?? new Dictionary<string, int>();
            var now = new Dictionary<string, int>();
            foreach (AppView app in phone.Apps)
            {
                now[app.AppId] = app.Unread;
                if (app.IsBank)
                {
                    continue;
                }

                int had = before.TryGetValue(app.AppId, out int seen) ? seen : 0;
                if (first || app.Unread <= had)
                {
                    continue;
                }

                NoticeView? notice = Notice(app, app.Unread - had);
                if (notice != null)
                {
                    notice.Brand = app.Brand;
                    notices.Add(notice);
                }
            }

            _noticed = now;

            IReadOnlyList<MoneyLineView> money = TakeBankNotices();
            BankView? bank = money.Count == 0 ? null : Bank();
            if (bank != null)
            {
                MoneyLineView biggest = money.OrderByDescending(m => m.AmountLabel.Length).ThenByDescending(m => m.AmountLabel, System.StringComparer.Ordinal).First();
                string text = Text("ui.banco.aviso", biggest.AmountLabel.TrimStart('+'), biggest.Label);
                if (money.Count > 1)
                {
                    text = Text("ui.aviso.y_mas", text, money.Count - 1);
                }

                List<NoticeLineView> lines = money.Count < 2 ? new List<NoticeLineView>()
                    : money.Take(NoticeLines).Select(m => new NoticeLineView(m.Label, m.AmountLabel)).ToList();
                notices.Add(new NoticeView(AppView.BankAppId, bank.BankName, T("ui.banco.ahora"), text, money.Count, -1,
                    CountLabel("movimientos", money.Count), lines, MoreLabel(money.Count, lines.Count)) { Brand = bank.BankId });
            }

            // Lo que decidió tu costumbre llega al final, en un solo resumen (idea 44).
            NoticeView? habit = TakeHabitNotice();
            if (habit != null)
            {
                notices.Add(habit);
            }

            return notices;
        }

        private NoticeView? Notice(AppView app, int fresh)
        {
            Character player = Session.World.Player;
            if (app.IsMail)
            {
                List<MailView> unread = Mail().Where(m => !m.Read).Take(fresh).ToList();
                MailView? mail = unread.FirstOrDefault();
                if (mail == null)
                {
                    return null;
                }

                List<NoticeLineView> lines = Group(unread.Select(m => new NoticeLineView(m.Sender, m.Subject)));
                return new NoticeView(app.AppId, app.Name, mail.Sender, fresh > 1 ? Text("ui.aviso.y_mas", mail.Subject, fresh - 1) : mail.Subject, fresh, -1,
                    CountLabel("correos", fresh), lines, MoreLabel(fresh, lines.Count));
            }

            if (app.AppId == Devices.ChatSystem.AppId)
            {
                // Los chats más nuevos con algo sin leer, como mucho uno por mensaje nuevo: los que ya
                // estaban sin leer antes no vuelven a bajar.
                // El grupo de la familia va primero: es de varios a la vez.
                ChatSummaryView? family = FamilyGroupSummary();
                List<ChatSummaryView> waiting = (family == null ? new ChatSummaryView[0] : new[] { family }).Concat(Chats())
                    .Where(c => c.Unread > 0 && !c.LastFromPlayer).Take(fresh).ToList();
                ChatSummaryView? chat = waiting.FirstOrDefault();
                if (chat == null)
                {
                    return null;
                }

                // Una línea por persona (con cuántos mensajes trae, si son varios): si escribió una
                // sola persona, el aviso no se agrupa y abre su chat.
                List<NoticeLineView> lines = Group(waiting.Select(c => new NoticeLineView(c.Name,
                    c.Unread > 1 ? Text("ui.aviso.y_mas", c.LastMessage, c.Unread - 1) : c.LastMessage)));
                return new NoticeView(app.AppId, app.Name, chat.Name, fresh > 1 ? Text("ui.aviso.y_mas", chat.LastMessage, fresh - 1) : chat.LastMessage, fresh,
                    waiting.Count == 1 ? chat.OtherId : -1, CountLabel("mensajes", fresh), lines, MoreLabel(waiting.Count, lines.Count));
            }

            if (app.AppId == JobCallRules.AppId)
            {
                return new NoticeView(app.AppId, app.Name, T("ui.aviso.llamada"), fresh == 1 ? T("ui.aviso.llamada.texto") : Text("ui.aviso.llamadas.texto", fresh), fresh, -1,
                    CountLabel("llamadas", fresh), new NoticeLineView[0], string.Empty);
            }

            if (app.AppId == Devices.InstanteSystem.AppId)
            {
                return new NoticeView(app.AppId, app.Name, string.Empty, fresh == 1 ? T("ui.aviso.instante.uno") : Text("ui.aviso.instante", fresh), fresh, -1);
            }

            if (app.AppId == Devices.MiTuboRules.AppId && MiTuboNewsNotice() is string news)
            {
                return new NoticeView(app.AppId, app.Name, string.Empty, fresh == 1 ? news : Text("ui.aviso.y_mas", news, fresh - 1), fresh, -1);
            }

            if (app.AppId == Devices.FlechazoRules.AppId)
            {
                return new NoticeView(app.AppId, app.Name, string.Empty, fresh == 1 ? T("ui.aviso.flechazo.uno") : Text("ui.aviso.flechazo", fresh), fresh, -1);
            }

            return new NoticeView(app.AppId, app.Name, string.Empty, fresh == 1 ? T("ui.aviso.algo_nuevo.uno") : Text("ui.aviso.algo_nuevo", fresh), fresh, -1);
        }
    
        /// <summary>Las líneas de un grupo: como mucho <see cref="NoticeLines"/>; ninguna si es una sola cosa.</summary>
        private static List<NoticeLineView> Group(IEnumerable<NoticeLineView> lines)
        {
            List<NoticeLineView> all = lines.ToList();
            return all.Count < 2 ? new List<NoticeLineView>() : all.Take(NoticeLines).ToList();
        }

        /// <summary>"3 mensajes", "2 correos": junto al nombre de la app; vacío si es una sola cosa.</summary>
        private string CountLabel(string what, int count) =>
            count > 1 ? Text("ui.aviso.cuenta." + what, count) : string.Empty;

        /// <summary>"y 2 más" bajo las líneas del grupo, si quedaron cosas fuera.</summary>
        private string MoreLabel(int total, int shown) =>
            shown > 0 && total > shown ? Text("ui.aviso.mas_lineas", total - shown) : string.Empty;
    }
}
