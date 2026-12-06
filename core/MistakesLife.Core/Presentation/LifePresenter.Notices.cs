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

                notices.Add(new NoticeView(AppView.BankAppId, bank.BankName, T("ui.banco.ahora"), text, money.Count, -1));
            }

            return notices;
        }

        private NoticeView? Notice(AppView app, int fresh)
        {
            Character player = Session.World.Player;
            if (app.IsMail)
            {
                MailView? mail = Mail(1).FirstOrDefault(m => !m.Read);
                return mail == null ? null
                    : new NoticeView(app.AppId, app.Name, mail.Sender, fresh > 1 ? Text("ui.aviso.y_mas", mail.Subject, fresh - 1) : mail.Subject, fresh, -1);
            }

            if (app.AppId == Devices.ChatSystem.AppId)
            {
                ChatSummaryView? chat = Chats().FirstOrDefault(c => c.Unread > 0 && !c.LastFromPlayer);
                return chat == null ? null
                    : new NoticeView(app.AppId, app.Name, chat.Name, fresh > 1 ? Text("ui.aviso.y_mas", chat.LastMessage, fresh - 1) : chat.LastMessage, fresh, chat.OtherId);
            }

            if (app.AppId == JobCallRules.AppId)
            {
                return new NoticeView(app.AppId, app.Name, T("ui.aviso.llamada"), T("ui.aviso.llamada.texto"), fresh, -1);
            }

            if (app.AppId == Devices.InstanteSystem.AppId)
            {
                return new NoticeView(app.AppId, app.Name, string.Empty, fresh == 1 ? T("ui.aviso.instante.uno") : Text("ui.aviso.instante", fresh), fresh, -1);
            }

            if (app.AppId == Devices.FlechazoRules.AppId)
            {
                return new NoticeView(app.AppId, app.Name, string.Empty, fresh == 1 ? T("ui.aviso.flechazo.uno") : Text("ui.aviso.flechazo", fresh), fresh, -1);
            }

            return new NoticeView(app.AppId, app.Name, string.Empty, fresh == 1 ? T("ui.aviso.algo_nuevo.uno") : Text("ui.aviso.algo_nuevo", fresh), fresh, -1);
        }
    }
}
