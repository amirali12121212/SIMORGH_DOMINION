using System;
using System.Collections.Generic;
using System.Linq;
using SimorghDominion.Game.Data;

namespace SimorghDominion.Game.UI
{
    /// <summary>Persian-RTL display strings for each game screen.</summary>
    public enum GameScreen
    {
        MainMenu,
        Kingdom,
        Army,
        Heroes,
        LevelMap,
        RewardWindow,
        Settings,
        Store
    }

    /// <summary>
    /// Pure C# screen logic for the game UI. Each controller reads game state and
    /// returns view-models; actual rendering (UGUI) is the responsibility of the
    /// views that bind to these classes.
    /// </summary>
    public interface IGameScreenController
    {
        GameScreen Screen { get; }
    }

    /// <summary>Single hub of all screen controllers; provided to the GameManager.</summary>
    public class GameScreenHub
    {
        public KingdomScreen Kingdom { get; }
        public ArmyScreen Army { get; }
        public HeroesScreen Heroes { get; }
        public LevelMapScreen LevelMap { get; }
        public SettingsScreen Settings { get; }
        public RewardWindowViewModel RewardWindow { get; }
        public MainMenuController MainMenu { get; }

        public GameScreenHub(GameRuntime runtime)
        {
            Kingdom = new KingdomScreen(runtime);
            Army = new ArmyScreen(runtime);
            Heroes = new HeroesScreen(runtime);
            LevelMap = new LevelMapScreen(runtime);
            Settings = new SettingsScreen();
            RewardWindow = new RewardWindowViewModel();
            MainMenu = new MainMenuController();
        }
    }
}
