using System;
using System.Collections.Generic;
using System.Linq;
using SimorghDominion.Game.Data;

namespace SimorghDominion.Game.UI
{
    /// <summary>One mission/achievement's display state.</summary>
    public class ObjectiveViewModel
    {
        public string Id;
        public string Kind;
        public string NameFa;
        public string NameEn;
        public string Description;
        public int Threshold;
        public long Current;
        public bool IsComplete;
        public bool IsClaimed;
        public bool Claimable;
        public string ProgressLabel;
        public string RewardLabel;
        public ResourceAmount Reward;
    }

    /// <summary>
    /// Pure logic for the Missions / Achievements screens. Single controller,
    /// two views — mission mode reads the mission catalogue, achievement mode
    /// the achievement catalogue, both share the same claim machinery via
    /// <see cref="GameState.ClaimObjective"/>.
    /// </summary>
    public class ObjectivesScreen : IGameScreenController
    {
        private readonly GameRuntime _runtime;
        private readonly bool _achievements;

        public ObjectivesScreen(GameRuntime runtime, bool achievements = false)
        {
            _runtime = runtime;
            _achievements = achievements;
        }

        public GameScreen Screen => _achievements ? GameScreen.Achievements : GameScreen.Missions;

        /// <summary>Mission or achievement catalogue for this screen.</summary>
        public IList<ObjectiveDefinition> Catalogue =>
            _achievements ? _runtime?.Achievements?.achievements : _runtime?.Missions?.missions;

        /// <summary>Builds the full view-model list (all objectives, in content order).</summary>
        public IReadOnlyList<ObjectiveViewModel> BuildAll()
        {
            var list = new List<ObjectiveViewModel>();
            var catalogue = Catalogue;
            if (_runtime == null || catalogue == null) return list;
            var snapshot = GameState.BuildObjectiveSnapshot();
            foreach (var def in catalogue)
            {
                var current = ObjectiveSystem.Value(def.kind, snapshot);
                var isComplete = ObjectiveSystem.IsComplete(def, snapshot);
                var claimed = IsClaimed(def);
                list.Add(new ObjectiveViewModel
                {
                    Id = def.id,
                    Kind = def.kind,
                    NameFa = def.nameFa,
                    NameEn = def.nameEn,
                    Description = def.description,
                    Threshold = def.threshold,
                    Current = current,
                    IsComplete = isComplete,
                    IsClaimed = claimed,
                    Claimable = isComplete && !claimed,
                    ProgressLabel = ObjectiveSystem.ProgressLabel(def, snapshot),
                    RewardLabel = FormatReward(def.reward),
                    Reward = def.reward?.Copy()
                });
            }
            return list;
        }

        /// <summary>Only the claimable ones (complete + not claimed).</summary>
        public IReadOnlyList<ObjectiveViewModel> BuildClaimable()
        {
            return BuildAll().Where(v => v.Claimable).ToList();
        }

        /// <summary>Claims one objective by id. Returns false if it doesn't exist or isn't claimable.</summary>
        public bool Claim(string id)
        {
            if (string.IsNullOrEmpty(id) || _runtime == null) return false;
            var def = (_achievements ? _runtime.Achievements?.Get(id) : _runtime.Missions?.Get(id));
            if (def == null) return false;
            return GameState.ClaimObjective(def, _achievements, _runtime.Economy);
        }

        /// <summary>True when the objective id is in the claimed set (never claims twice).</summary>
        public bool IsClaimed(ObjectiveDefinition def)
        {
            if (def == null || GameState.Data == null) return false;
            var claimed = _achievements ? GameState.Data.claimedAchievements : GameState.Data.claimedMissions;
            return claimed != null && claimed.Contains(def.id);
        }

        public int TotalCount => Catalogue?.Count ?? 0;

        public int CompletedCount
        {
            get
            {
                var list = BuildAll();
                return list.Count(v => v.IsComplete);
            }
        }

        public int ClaimedCount => BuildAll().Count(v => v.IsClaimed);

        public int ClaimableCount => BuildAll().Count(v => v.Claimable);

        private static string FormatReward(ResourceAmount reward)
        {
            if (reward == null) return "-";
            var parts = new List<string>();
            if (reward.gold > 0) parts.Add($"{reward.gold:N0} طلا");
            if (reward.wood > 0) parts.Add($"{reward.wood:N0} چوب");
            if (reward.stone > 0) parts.Add($"{reward.stone:N0} سنگ");
            if (reward.crystal > 0) parts.Add($"{reward.crystal:N0} کریستال");
            return parts.Count == 0 ? "-" : string.Join(" • ", parts);
        }
    }
}
