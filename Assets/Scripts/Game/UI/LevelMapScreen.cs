using System;
using System.Collections.Generic;
using System.Linq;
using SimorghDominion.Game.Data;

namespace SimorghDominion.Game.UI
{
    /// <summary>
    /// Minimal battle resolver interface so tests can inject outcomes without
    /// constructing a full BattleSession.
    /// </summary>
    public interface IBattleResolver
    {
        BattleOutcome ResolveStage(StageDefinition stage);
    }

    /// <summary>Adapter from BattleSession (game runtime) to IBattleResolver.</summary>
    public class BattleSessionAdapter : IBattleResolver
    {
        private readonly BattleSession _session;

        public BattleSessionAdapter(BattleSession session)
        {
            _session = session;
        }

        public BattleOutcome ResolveStage(StageDefinition stage) => _session.ResolveStage(stage);
    }

    /// <summary>Pure logic for the campaign level map.</summary>
    public class LevelMapScreen : IGameScreenController
    {
        private readonly GameRuntime _runtime;

        public LevelMapScreen(GameRuntime runtime)
        {
            _runtime = runtime;
        }

        public GameScreen Screen => GameScreen.LevelMap;

        public StageDefinition GetDefinition(string id)
        {
            return _runtime?.Stages?.stages?.FirstOrDefault(s => s.id == id);
        }

        /// <summary>The first campaign stage is open; later stages require their immediate predecessor.</summary>
        public bool IsUnlocked(string stageId)
        {
            var stages = _runtime?.Stages?.stages;
            if (stages == null || stages.Count == 0) return false;

            int index = stages.FindIndex(s => s != null && s.id == stageId);
            if (index < 0) return false;
            if (index == 0) return true;
            return GameState.StageCompleted(stages[index - 1].id);
        }

        public IReadOnlyList<StageSnapshot> Snapshot()
        {
            if (_runtime == null || _runtime.Stages == null) return new List<StageSnapshot>();
            return _runtime.Stages.stages.Select(s => new StageSnapshot(
                s.id, s.nameFa, s.nameEn, s.difficulty, GameState.StageCompleted(s.id),
                s.rewards, _runtime.EnemyPowerFor(s.id))).ToList();
        }

        /// <summary>
        /// Resolves a stage via battle. Returns the outcome. On Win: marks the
        /// stage complete and grants rewards (one-time). Draw and Loss leave
        /// the stage uncompleted.
        /// </summary>
        public StageOutcomeResult TryCompleteStage(string stageId, IBattleResolver battle)
        {
            var stage = GetDefinition(stageId);
            if (stage == null) return StageOutcomeResult.WrongStage;
            if (!IsUnlocked(stageId)) return StageOutcomeResult.Locked;
            if (GameState.StageCompleted(stageId)) return StageOutcomeResult.AlreadyCompleted;

            var outcome = battle.ResolveStage(stage);
            if (outcome != BattleOutcome.Win) return StageOutcomeResult.Loss;

            var granted = GameState.CompleteStage(stage, _runtime?.Economy);
            return granted ? StageOutcomeResult.Win : StageOutcomeResult.Loss;
        }

        /// <summary>
        /// Convenience: one-shot battle for the next available (uncompleted) stage.
        /// </summary>
        public StageOutcomeResult TryCompleteNext(IBattleResolver battle)
        {
            if (_runtime == null || _runtime.Stages == null) return StageOutcomeResult.WrongStage;
            var next = _runtime.Stages.stages.FirstOrDefault(s => !GameState.StageCompleted(s.id));
            if (next == null) return StageOutcomeResult.AlreadyCompleted; // campaign complete
            return TryCompleteStage(next.id, battle);
        }
    }

    /// <summary>Immutable snapshot of one stage's campaign state.</summary>
    public class StageSnapshot
    {
        public string Id { get; }
        public string NameFa { get; }
        public string NameEn { get; }
        public int Difficulty { get; }
        public bool Completed { get; }
        public ResourceAmount Rewards { get; }
        public float EnemyPower { get; }

        public StageSnapshot(string id, string nameFa, string nameEn, int difficulty, bool completed, ResourceAmount rewards, float enemyPower)
        {
            Id = id; NameFa = nameFa; NameEn = nameEn; Difficulty = difficulty;
            Completed = completed; Rewards = rewards; EnemyPower = enemyPower;
        }
    }

    public enum StageOutcomeResult
    {
        /// <summary>The stage was resolved and rewards granted.</summary>
        Win,
        /// <summary>The stage was fought but not completed (Draw/Loss/insufficient army).</summary>
        Loss,
        /// <summary>The stage was already completed — rewards were NOT granted again.</summary>
        AlreadyCompleted,
        /// <summary>The stage id doesn't exist in the content pack.</summary>
        WrongStage,
        /// <summary>The previous campaign stage has not been completed.</summary>
        Locked
    }
}
