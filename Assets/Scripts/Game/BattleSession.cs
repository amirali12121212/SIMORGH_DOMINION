using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using SimorghDominion.Game.Data;

namespace SimorghDominion.Game
{
    /// <summary>
    /// Offline, deterministic battle resolution. Enemy strength and player army
    /// power are compared and replayed through deterministic turn order.
    /// Original design — no copyrighted lore.
    /// </summary>
    public class BattleSession
    {
        private readonly GameRuntime _runtime;

        public BattleSession(GameRuntime runtime)
        {
            _runtime = runtime;
        }

        /// <summary>Player army power: sum of unit count * per-unit stats (at unlocked level).</summary>
        public float PlayerPower()
        {
            if (GameState.Data == null || _runtime == null) return 0f;
            float power = 0f;
            foreach (var inst in GameState.Data.army)
            {
                var unit = ContentLoader.GetUnit(_runtime.Units, inst.unitId);
                if (unit == null) continue;
                var lv = unit.Level(Mathf.Min(inst.level, unit.levels.Count));
                if (lv == null) continue;
                power += inst.count * (lv.health / 10f + lv.attack * 2f);
            }
            return power;
        }

        /// <summary>Total hero power from unlocked heroes.</summary>
        public float HeroPower()
        {
            if (GameState.Data == null || _runtime == null) return 0f;
            float power = 0f;
            foreach (var inst in GameState.Data.heroes)
            {
                if (!inst.unlocked) continue;
                var hero = ContentLoader.GetHero(_runtime.Heroes, inst.heroId);
                if (hero == null) continue;
                var lv = hero.Level(Mathf.Min(inst.level, hero.levels.Count));
                if (lv == null) continue;
                power += lv.health / 10f + lv.attack * 2.5f;
            }
            return power;
        }

        /// <summary>Outcome of a stage battle.</summary>
        public BattleOutcome ResolveStage(StageDefinition stage)
        {
            if (stage == null || _runtime == null) return BattleOutcome.Loss;

            float enemyPower = _runtime.EnemyPowerFor(stage.id);
            float playerPower = PlayerPower() + HeroPower();

            if (playerPower <= 0f) return BattleOutcome.Loss;
            if (playerPower >= enemyPower * 1.05f) return BattleOutcome.Win;
            if (playerPower >= enemyPower * 0.75f) return BattleOutcome.Draw;
            return BattleOutcome.Loss;
        }
    }

    public enum BattleOutcome
    {
        Win,
        Draw,
        Loss
    }
}
