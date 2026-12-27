using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Time;
using Xunit;
using Xunit.Abstractions;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Los números te cuentan qué pasó (punto 4 aprobado por Isaias el 27-12-2026): cada barra dice por qué cambió y la
    /// plata en qué se fue, desde la última vez que avanzaste. La suma de las causas es siempre el cambio que se ve.
    /// </summary>
    public class WhyTests
    {
        private static readonly string[] Bars = { "felicidad", "salud", "inteligencia", "apariencia", "energia" };

        private readonly ITestOutputHelper _output;

        public WhyTests(ITestOutputHelper output)
        {
            _output = output;
        }

        private static LifeSession LifeAt(int age, ulong seed, string country)
        {
            var session = new LifeSession(RepoPacks.Content, seed, country);
            session.TimeMachine.Enabled = false;
            while (session.PlayerAgeInYears < age && session.World.Player.IsAlive)
            {
                session.AdvancePeriod(session.World.Date.WeeksToNextMonth);
                Answer(session);
            }

            return session;
        }

        private static void Answer(LifeSession session)
        {
            while (session.Pending != null)
            {
                session.Choose(session.Pending.AvailableOptions[0]);
            }
        }

        private static int Now(Character player, string bar) => bar switch
        {
            "felicidad" => player.Stats.Happiness,
            "salud" => player.Stats.Health,
            "inteligencia" => player.Stats.Smarts,
            "apariencia" => player.Stats.Looks,
            _ => player.Stats.Energy,
        };

        [Theory]
        [InlineData("pais.chile", 3)]
        [InlineData("pais.argentina", 4)]
        public void CadaMes_LaSumaDeLasCausasEsElCambio_YLaPlataCalza(string country, ulong seed)
        {
            LifeSession session = LifeAt(18, seed, country);
            for (int month = 0; month < 48 && session.World.Player.IsAlive; month++)
            {
                decimal before = session.World.Player.Money;
                session.AdvancePeriod(session.World.Date.WeeksToNextMonth);
                Answer(session);
                Character player = session.World.Player;
                foreach (string bar in Bars)
                {
                    int causes = player.Ledger!.Causes.Sum(c => c.Points.TryGetValue(bar, out int p) ? p : 0);
                    Assert.Equal(Now(player, bar) - player.Ledger.Before[bar], causes);
                }

                Assert.Equal(player.Money - before, player.Ledger!.Money.Sum(m => m.Amount));
                var presenter = new LifePresenter(session);
                foreach (LifeBarView bar in presenter.LifeBars())
                {
                    IReadOnlyList<WhyLineView> why = presenter.WhyOf(bar.Id);
                    Assert.True(why.Count <= LifePresenter.WhyLines + 1);
                    Assert.True(bar.Change == 0 || why.Count > 0, bar.Id);
                    foreach (WhyLineView line in why)
                    {
                        Assert.DoesNotContain("ui.", line.Text);
                        Assert.DoesNotContain("{", line.Text + line.Detail);
                        _output.WriteLine($"{month} {bar.Id} {bar.ChangeLabel}: {line.Amount} {line.Text} | {line.Detail}");
                    }
                }

                MoneyWhyView? money = presenter.MoneyWhy();
                if (money != null)
                {
                    Assert.DoesNotContain("ui.", money.Title + money.Subtitle + money.Note);
                    _output.WriteLine($"{month} {money.Change} {money.Title} / {money.Subtitle} / {money.Note} :: " + string.Join("; ", money.Lines.Select(l => l.Text + " " + l.Amount)));
                }

                LedgerNewsView? news = presenter.WhatWeighed();
                if (news != null)
                {
                    _output.WriteLine($"{month} NOTICIA {news.Text}");
                }
            }
        }

        [Fact]
        public void LoQueEligesDespuesDeAvanzar_CuentaConSuMomentoYSuEleccion()
        {
            LifeSession session = LifeAt(20, 6, "pais.chile");
            session.AdvancePeriod(1);
            Answer(session);
            Character player = session.World.Player;
            player.Stats.Happiness = 50;
            using (player.Because(StatCause.Moment, "evento.discusion_plata_pareja", string.Empty, player.MotherId))
            {
                player.Stats.Happiness -= 9;
            }

            WhyLineView line = new LifePresenter(session).WhyOf("felicidad").Single(l => l.Amount == "▼ 9");

            Assert.StartsWith("Las cuentas no alcanzan", line.Text);
            Assert.False(line.Good);
        }

        [Fact]
        public void AlVivirOtroMes_LaCuentaEmpiezaDeNuevo()
        {
            LifeSession session = LifeAt(20, 6, "pais.chile");
            GameDate today = session.World.Date;

            session.AdvancePeriod(today.WeeksToNextMonth);

            Assert.Equal(today, session.World.Player.Ledger!.Since);
        }

        [Fact]
        public void Guardar_ConservaPorQueCambiaronTusNumeros()
        {
            LifeSession session = LifeAt(20, 6, "pais.chile");
            session.AdvancePeriod(session.World.Date.WeeksToNextMonth);
            LifeSession loaded = LifeSession.Load(RepoPacks.Content, session.SaveToText());
            var before = new LifePresenter(session);
            var after = new LifePresenter(loaded);

            foreach (string bar in Bars)
            {
                Assert.Equal(before.WhyOf(bar).Select(l => l.Text + l.Amount), after.WhyOf(bar).Select(l => l.Text + l.Amount));
            }

            Assert.Equal(before.MoneyWhy()?.Lines.Select(l => l.Text + l.Amount), after.MoneyWhy()?.Lines.Select(l => l.Text + l.Amount));
            Assert.Equal(before.LifeBars().Select(b => b.ChangeLabel), after.LifeBars().Select(b => b.ChangeLabel));
        }
    }
}
