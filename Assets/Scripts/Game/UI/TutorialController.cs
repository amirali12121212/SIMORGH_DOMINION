using System;
using System.Collections.Generic;
using System.Linq;
using SimorghDominion.Game.Data;

namespace SimorghDominion.Game.UI
{
    /// <summary>One tutorial step derived from live game state (never stored).</summary>
    public class TutorialViewModel
    {
        public int Index;
        public string Id;
        public string NameFa;
        public string NameEn;
        public string Description;
        public bool Done;
        public bool Current;
    }

    /// <summary>
    /// Pure-logic tutorial: a short ordered list of steps that derive their status
    /// from the live GameState — no saved tutorial progress, so re-opening the game
    /// never resurrects a completed step. Steps are never "undone"; a step only
    /// moves to Done once. The first step is never auto-completed by the game.
    /// </summary>
    public class TutorialController
    {

        public const string FirstBuild = "build_first_building";
        public const string RecruitUnit = "recruit_unit";
        public const string RecruitHero = "recruit_hero";
        public const string ClearFirstStage = "clear_first_stage";
        public const string ClaimFirstMission = "claim_first_mission";

        /// <summary>Ordered step ids; completion is derived in the same order.</summary>
        public static readonly string[] StepIds =
        {
            FirstBuild, RecruitUnit, RecruitHero, ClearFirstStage, ClaimFirstMission
        };

        /// <summary>Step ids that are checked before Iron-mine style exploration; extend carefully.</summary>
        public IReadOnlyList<TutorialViewModel> BuildAll()
        {
            var snapshot = GameState.BuildObjectiveSnapshot();
            var claimed = GameState.Data != null ? (GameState.Data.claimedMissions?.Count ?? 0) : 0;

            var steps = new List<(string id, string nameFa, string nameEn, string desc, bool done)>
            {
                (FirstBuild, "ساخت نخستین ساختمان", "Build your first building",
                    "از قلمرو، یک ساختمان می‌سازد (به‌عنوان مثال چوب‌کُشان یا معدن سنگ).",
                    snapshot.BuildingsBuilt >= 1),
                (RecruitUnit, "آموزش یک سرباز", "Recruit your first soldier",
                    "ارتشت را در صفحه ارتش آموزش دهید.",
                    snapshot.UnitsTrained >= 1),
                (RecruitHero, "استخدام یک قهرمان", "Recruit your first hero",
                    "یک قهرمان از صفحه قهرمانان استخدام کنید.",
                    snapshot.HeroesRecruited >= 1),
                (ClearFirstStage, "تکمیل اولین مرحله", "Clear the first stage",
                    "مرحله اول نقشه را شکست دهید.",
                    snapshot.StagesWon >= 1),
                (ClaimFirstMission, "برداشت نخستین مأموریت", "Claim your first mission",
                    "مأموریت تکمیل‌شده را از صفحه مأموریت‌ها برداشت کنید.",
                    claimed >= 1),
            };

            var list = new List<TutorialViewModel>(steps.Count);
            bool firstOpen = false;
            for (int i = 0; i < steps.Count; i++)
            {
                var (id, nameFa, nameEn, desc, done) = steps[i];
                bool current = false;
                if (!done && !firstOpen)
                {
                    current = true;
                    firstOpen = true;
                }
                list.Add(new TutorialViewModel
                {
                    Index = i,
                    Id = id,
                    NameFa = nameFa,
                    NameEn = nameEn,
                    Description = desc,
                    Done = done,
                    Current = current
                });
            }

            // The tutorial only counts as current when it is not yet finished;
            // otherwise every step reads as done.
            return list;
        }

        /// <summary>Zero-based index of the first unfinished step, or -1 when complete.</summary>
        public int CurrentStepIndex()
        {
            foreach (var s in BuildAll())
                if (!s.Done) return s.Index;
            return -1;
        }

        public bool IsComplete() => CurrentStepIndex() < 0;

        /// <summary>How many of the tutorial steps are done (for progress display).</summary>
        public int CompletedCount() => BuildAll().Count(s => s.Done);

        /// <summary>Total number of tutorial steps.</summary>
        public int TotalCount() => StepIds.Length;
    }
}
