using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityTemplate.Core;
using UnityTemplate.Localisation;
using UnityTemplate.Progression;

namespace UnityTemplate.UserInterface.MainMenus
{
    /// <summary>The main menu: START/CONTINUE plus the buttons that open the other menus.</summary>
    public class MainMenu : MenuBase
    {
        [SerializeField] private Button startGame;
        [SerializeField] private Button openStageSelectionMenuButton;
        [SerializeField] private Button openStatisticsMenuButton;
        [SerializeField] private Button openSettingsMenuButton;
        [SerializeField] private Button openStoreMenuButton;
        private TMP_Text startGameText;
        private ProgressService progress;
        private LocalisationService localisation;

        /// <summary>Wires the buttons to the callbacks that open each menu.</summary>
        public void Initialise(Action openStageSelectionMenu, Action openStatisticsMenu, Action openSettingsMenu, Action openStoreMenu)
        {
            progress = ServiceLocator.Get<ProgressService>();
            localisation = ServiceLocator.Get<LocalisationService>();
            localisation.Changed += ShowStartGameText;
            startGameText = startGame.GetComponentInChildren<TMP_Text>(true);
            startGame.onClick.AddListener(StartGamePressed);
            openStageSelectionMenuButton.onClick.AddListener(() => openStageSelectionMenu());
            openStatisticsMenuButton.onClick.AddListener(() => openStatisticsMenu());
            openSettingsMenuButton.onClick.AddListener(() => openSettingsMenu());
            openStoreMenuButton.onClick.AddListener(() => openStoreMenu());
        }

        /// <summary>Shows the menu with START or CONTINUE depending on whether the player has made progress.</summary>
        public override void Show()
        {
            ShowStartGameText();
            base.Show();
        }

        /// <summary>Stops following language changes when the menu is destroyed.</summary>
        private void OnDestroy()
        {
            if (localisation != null)
            {
                localisation.Changed -= ShowStartGameText;
            }
        }

        /// <summary>Writes START for a new player or CONTINUE once they have progress, in the selected language.</summary>
        private void ShowStartGameText()
        {
            startGameText.text = localisation.Get(progress.HasProgress ? TextKeys.Continue : TextKeys.Start);
        }

        /// <summary>Hides the main menu at once, as the original did, and loads the stage CONTINUE points at (the first stage for a new player).</summary>
        private void StartGamePressed()
        {
            var (group, stage) = progress.GetContinueStage();
            var stageLoader = ServiceLocator.Get<StageLoader>();
            if (!stageLoader.CanLoadStage(group, stage)) return;

            Hide();
            stageLoader.LoadStage(group, stage);
        }
    }
}
