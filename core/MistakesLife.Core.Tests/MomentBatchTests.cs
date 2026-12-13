using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Pedido de Isaias del 10-12-2026: al apretar semana, mes o año el tiempo avanza el período
    /// COMPLETO. Los momentos que pasan se juntan y salen seguidos al final (3, 4, 5, 6 juntos, como
    /// With Life y BitLife), el momento clave primero. Antes se detenía a mitad (apretabas año y
    /// paraba a los 3 meses) y eso confundía.
    /// </summary>
    public class MomentBatchTests
    {
        /// <summary>Una vida desde los 20 años, con la pantalla, sin máquina del tiempo.</summary>
        private static LifePresenter AdultLife(ulong seed)
        {
            var session = new LifeSession(RepoPacks.Content, seed, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (20 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            while (session.Pending != null)
            {
                session.Choose(session.Pending.AvailableOptions[0]);
            }

            return new LifePresenter(session);
        }

        /// <summary>Responde todos los momentos de la tanda con la primera opción, sin avanzar el tiempo.</summary>
        private static void AnswerAll(LifePresenter presenter)
        {
            for (int i = 0; i < 40 && presenter.Session.Pending != null; i++)
            {
                presenter.Choose(0);
            }
        }

        /// <summary>Si espera algo que el jugador agendó: eso termina el período en su fecha.</summary>
        private static bool AppointmentWaiting(LifePresenter presenter) =>
            presenter.Session.World.PendingEvents.Any(p => presenter.Session.Content.GetEvent(p.EventId).OnPlayerDate);

        [Fact]
        public void LoQueAgendaste_TerminaElPeriodoEnSuFecha()
        {
            // La visita a una casa que pediste en Mi Techo se vive en su semana, aunque apretes "Un año".
            for (ulong seed = 1; seed <= 12; seed++)
            {
                LifePresenter presenter = AdultLife(seed);
                HomeSaleRowView? first = presenter.HomeMarket()?.Listings.FirstOrDefault();
                HomeSaleDetailView? sale = first == null ? null : presenter.HomeSale(first.Id);
                if (sale == null || !sale.CanSchedule)
                {
                    continue;
                }

                presenter.ScheduleHomeVisit(sale.Id);
                for (int step = 0; step < 20 && presenter.Session.World.Player.IsAlive; step++)
                {
                    if (presenter.Session.Pending == null)
                    {
                        int weeks = presenter.AdvanceYear();
                        if (AppointmentWaiting(presenter))
                        {
                            Assert.True(weeks < GameDate.WeeksPerYear);
                            while (presenter.Session.Pending != null)
                            {
                                presenter.Choose(presenter.Session.Pending.AvailableOptions.Count - 1);
                            }

                            return;
                        }

                        continue;
                    }

                    presenter.Choose(0);
                }
            }
        }

        [Fact]
        public void UnAno_AvanzaElAnoCompleto_AunqueHayaMomentos()
        {
            int withMoments = 0;
            for (ulong seed = 1; seed <= 6; seed++)
            {
                LifePresenter presenter = AdultLife(seed);
                for (int year = 0; year < 3 && presenter.Session.World.Player.IsAlive; year++)
                {
                    int weeks = presenter.AdvanceYear();
                    if (presenter.Session.World.Player.IsAlive && !AppointmentWaiting(presenter))
                    {
                        Assert.Equal(GameDate.WeeksPerYear, weeks);
                    }

                    withMoments += presenter.Session.MomentsWaiting > 0 ? 1 : 0;
                    AnswerAll(presenter);
                }
            }

            // En 18 años de vidas adultas tiene que haber años con momentos: si no, la prueba no prueba nada.
            Assert.True(withMoments > 0);
        }

        [Fact]
        public void UnMes_AvanzaElMesCompleto_AunqueHayaMomentos()
        {
            for (ulong seed = 1; seed <= 4; seed++)
            {
                LifePresenter presenter = AdultLife(seed);
                for (int month = 0; month < 12 && presenter.Session.World.Player.IsAlive; month++)
                {
                    int expected = presenter.Session.World.Date.WeeksToNextMonth;
                    int weeks = presenter.AdvanceMonth();
                    if (presenter.Session.World.Player.IsAlive && !AppointmentWaiting(presenter))
                    {
                        Assert.Equal(expected, weeks);
                        Assert.True(presenter.Session.World.Date.IsFirstWeekOfMonth);
                    }

                    AnswerAll(presenter);
                }
            }
        }

        [Fact]
        public void LosMomentosDelAno_SalenJuntos_ElClavePrimero_SinRepetirse()
        {
            int batches = 0;
            int withImportant = 0;
            for (ulong seed = 1; seed <= 8; seed++)
            {
                LifePresenter presenter = AdultLife(seed);
                for (int year = 0; year < 4 && presenter.Session.World.Player.IsAlive; year++)
                {
                    presenter.AdvanceYear();
                    LifeSession session = presenter.Session;
                    List<PendingEvent> batch = session.World.PendingEvents.Where(p => p.CharacterId == session.World.PlayerId).ToList();
                    Assert.True(batch.Count <= EventSystem.MaxHeldMoments);
                    Assert.Equal(batch.Count, session.MomentsInBatch);
                    if (batch.Count > 1)
                    {
                        batches++;

                        // Los momentos clave van primero, luego los "importante" y después el resto.
                        List<int> ranks = batch.Select(session.MomentRank).ToList();
                        Assert.Equal(ranks.OrderBy(r => r).ToList(), ranks);
                        if (ranks.Contains(1))
                        {
                            withImportant++;
                        }

                        // El mismo momento no se junta dos veces.
                        Assert.Equal(batch.Count, batch.Select(p => p.EventId).Distinct().Count());
                    }

                    AnswerAll(presenter);
                }
            }

            Assert.True(batches > 0);
            Assert.True(withImportant > 0);
        }

        [Fact]
        public void AlResponderUnMomentoDeLaTanda_SaleElSiguiente_SinQuePaseElTiempo()
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                LifePresenter presenter = AdultLife(seed);
                for (int year = 0; year < 4 && presenter.Session.World.Player.IsAlive; year++)
                {
                    presenter.AdvanceYear();
                    if (presenter.Session.MomentsWaiting < 2)
                    {
                        AnswerAll(presenter);
                        continue;
                    }

                    GameDate date = presenter.Session.World.Date;
                    EventView first = presenter.Snapshot().PendingEvent!;
                    Assert.Equal(1, first.BatchPosition);
                    Assert.Equal(presenter.Session.MomentsInBatch, first.BatchSize);
                    Assert.False(string.IsNullOrEmpty(first.When));

                    presenter.Choose(0);

                    Assert.Equal(date, presenter.Session.World.Date);
                    Assert.NotNull(presenter.Snapshot().PendingEvent);
                    Assert.True(presenter.Snapshot().PendingEvent!.BatchPosition >= 2);
                    return;
                }
            }

            Assert.Fail("Ninguna vida juntó dos momentos en un año: la prueba no prueba nada.");
        }

        [Fact]
        public void LaMismaVida_JuntandoMomentos_SeRepiteExacta()
        {
            string Play()
            {
                LifePresenter presenter = AdultLife(7);
                for (int year = 0; year < 3 && presenter.Session.World.Player.IsAlive; year++)
                {
                    presenter.AdvanceYear();
                    AnswerAll(presenter);
                }

                return string.Join("|", presenter.Session.World.EventHistory.Select(r => r.EventId + "@" + r.Date.TotalWeeks));
            }

            Assert.Equal(Play(), Play());
        }

        [Fact]
        public void AvanzarSinJuntar_SigueDeteniendoseEnElMomento()
        {
            // Las herramientas (simulador, consola, pruebas) siguen pudiendo avanzar como antes.
            for (ulong seed = 1; seed <= 4; seed++)
            {
                LifePresenter presenter = AdultLife(seed);
                LifeSession session = presenter.Session;
                int weeks = session.Advance(GameDate.WeeksPerYear);
                if (session.Pending != null && weeks < GameDate.WeeksPerYear)
                {
                    Assert.Equal(1, session.MomentsWaiting);
                    return;
                }
            }
        }
    
        /// <summary>
        /// Lo que eliges en un momento de la tanda puede cerrar las opciones de otro (dejaste la U y el
        /// grupo de estudio ya no va; terminaste con tu pareja y el viaje tampoco). Al cierre y tras cada
        /// elección se vuelven a mirar: la vida entera se juega sin errores, eligiendo opciones variadas.
        /// </summary>
        [Theory]
        [InlineData(14UL)]
        [InlineData(16UL)]
        public void LaTanda_VuelveAMirarLasOpciones_YLaVidaSeJuegaSinErrores(ulong seed)
        {
            var life = new LifePresenter(new LifeSession(RepoPacks.Content, seed));
            life.Session.TimeMachine.Enabled = false;
            for (int step = 0; step < 2000 && life.Phase != LifePhase.Over && life.Session.PlayerAgeInYears < 30; step++)
            {
                if (life.Phase == LifePhase.Living)
                {
                    life.AdvanceUntilSomething();
                    continue;
                }

                int options = life.Session.Pending!.AvailableOptions.Count;
                life.Choose((int)((seed + (ulong)step) % (ulong)options));
            }

            Assert.True(life.Session.PlayerAgeInYears >= 30 || life.Phase == LifePhase.Over);
        }

        /// <summary>
        /// P4g-2 (boceto 1A, ideas 1 y 5): antes de vivir la tanda, la hoja "Tu año en N momentos" con
        /// todos, el clave primero; al empezar a responder la hoja ya no sale.
        /// </summary>
        [Fact]
        public void LaHojaDeLaTanda_MuestraTodosLosMomentos_ElClavePrimero()
        {
            int sheets = 0;
            for (ulong seed = 1; seed <= 8 && sheets < 3; seed++)
            {
                LifePresenter presenter = AdultLife(seed);
                for (int year = 0; year < 4 && presenter.Session.World.Player.IsAlive; year++)
                {
                    presenter.AdvanceYear();
                    LifeSession session = presenter.Session;
                    MomentBatchView? sheet = presenter.MomentBatch();
                    if (session.MomentsInBatch < 2)
                    {
                        Assert.Null(sheet);
                        AnswerAll(presenter);
                        continue;
                    }

                    sheets++;
                    Assert.NotNull(sheet);
                    Assert.Equal(session.MomentsInBatch, sheet!.Moments.Count);
                    Assert.Equal(sheet.Moments.OrderByDescending(m => m.IsKey).Select(m => m.Text), sheet.Moments.Select(m => m.Text));
                    Assert.All(sheet.Moments, m => Assert.False(string.IsNullOrWhiteSpace(m.Month)));
                    Assert.Contains(session.MomentsInBatch.ToString(), sheet.Title);

                    // Cada momento dice cuál va de la tanda.
                    EventView first = presenter.Snapshot().PendingEvent!;
                    Assert.Equal(1, first.BatchPosition);
                    Assert.Equal(session.MomentsInBatch, first.BatchSize);

                    // La carta del momento dice cuándo pasó, no la fecha del cierre.
                    MomentCardView? card = presenter.MomentCard();
                    if (card != null && first.HappenedEarlier)
                    {
                        Assert.StartsWith(presenter.HappenedIn(first), card.Kicker);
                    }

                    presenter.Choose(0);
                    Assert.Null(presenter.MomentBatch());
                    AnswerAll(presenter);
                }
            }

            Assert.True(sheets > 0);
        }

        /// <summary>
        /// P4g-2 (idea 8): al vivir el último momento de la tanda llega la cartola del cierre con lo que
        /// decidiste tú (con el mes en que pasó cada momento); antes no sale.
        /// </summary>
        [Fact]
        public void AlTerminarLaTanda_LaCartolaTraeLoQueDecidiste()
        {
            int closings = 0;
            for (ulong seed = 1; seed <= 8 && closings < 3; seed++)
            {
                LifePresenter presenter = AdultLife(seed);
                for (int year = 0; year < 4 && presenter.Session.World.Player.IsAlive; year++)
                {
                    presenter.AdvanceYear();
                    LifeSession session = presenter.Session;
                    if (session.MomentsInBatch < 2)
                    {
                        AnswerAll(presenter);
                        continue;
                    }

                    Assert.Null(presenter.BatchClosing());
                    AnswerAll(presenter);
                    if (!session.World.Player.IsAlive)
                    {
                        continue;
                    }

                    BatchClosingView? closing = presenter.BatchClosing();
                    Assert.NotNull(closing);
                    closings++;
                    Assert.Equal(session.ChosenInBatch.Count, closing!.Decided.Count);
                    Assert.True(closing.Decided.Count + closing.Expired.Count >= 2);
                    Assert.All(closing.Decided, line => Assert.False(string.IsNullOrWhiteSpace(line.Text)));

                    // Al avanzar de nuevo, la tanda anterior ya no cuenta.
                    presenter.AdvanceYear();
                    Assert.DoesNotContain(session.ChosenInBatch, c => c.Date.TotalWeeks < session.World.Date.TotalWeeks - session.PeriodWeeks);
                    AnswerAll(presenter);
                }
            }

            Assert.True(closings > 0);
        }
}
}
