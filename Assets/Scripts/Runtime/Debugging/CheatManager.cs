using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using UnityTemplate.Achievements;
using UnityTemplate.Core;
using UnityTemplate.Economy;
using UnityTemplate.Localisation;
using UnityTemplate.Gameplay;
using UnityTemplate.Progression;

namespace UnityTemplate.Debugging
{
    /// <summary>Development-only cheat menu for adding experience, score and currency and unlocking achievements; release builds destroy it on load.</summary>
    [RequireComponent(typeof(Canvas))]
    public class CheatManager : MonoBehaviour
    {
        [FormerlySerializedAs("showCheatMenuButton")] [SerializeField] private Button openCheatMenuButton;
        [SerializeField] private Button closeCheatMenuButton;
        [Header("Experience")]
        [SerializeField] private Button addExperienceButton;
        [SerializeField] private TMP_InputField experienceInputField;
        [Header("Score")]
        [SerializeField] private Button addScoreButton;
        [SerializeField] private TMP_InputField scoreInputField;
        [Header("Credit")]
        [SerializeField] private Button addCreditsButton;
        [SerializeField] private TMP_InputField creditInputField;
        [Header("Premium Credit")]
        [SerializeField] private Button addPremiumCreditsButton;
        [SerializeField] private TMP_InputField premiumCreditInputField;
        [Header("Achievement")]
        [Tooltip("Unlocks the achievement chosen in the dropdown.")]
        [SerializeField] private Button unlockAchievementButton;
        [Tooltip("Lists every locked achievement, permanent ones first, then this week's.")]
        [SerializeField] private TMP_Dropdown achievementDropdown;
        [Header("Reset")]
        [SerializeField] private Button resetPlayerButton;
        private readonly List<string> achievementOptions = new();
        private Canvas cheatMenu;
        private UnlockableAchievements unlockableAchievements;

        /// <summary>Removes the menu from release builds; otherwise wires the open and close buttons, each cheat button to its input field, the achievement unlock and the reset button.</summary>
        private void Awake()
        {
            if (!Debug.isDebugBuild)
            {
                Destroy(gameObject);
                return;
            }

            cheatMenu = GetComponent<Canvas>();
            openCheatMenuButton.onClick.AddListener(ToggleCheatMenu);
            closeCheatMenuButton.onClick.AddListener(() => cheatMenu.enabled = false);
            addExperienceButton.onClick.AddListener(() => Apply(experienceInputField, amount => ServiceLocator.Get<ExperienceService>().Add(amount)));
            addScoreButton.onClick.AddListener(() => Apply(scoreInputField, AddScore));
            addCreditsButton.onClick.AddListener(() => Apply(creditInputField, amount => ServiceLocator.Get<CreditsService>().Add(Currency.Credits, amount)));
            addPremiumCreditsButton.onClick.AddListener(() => Apply(premiumCreditInputField, amount => ServiceLocator.Get<CreditsService>().Add(Currency.PremiumCredits, amount)));
            unlockAchievementButton.onClick.AddListener(UnlockChosenAchievement);
            resetPlayerButton.onClick.AddListener(ResetPlayer);
            Debug.LogWarning("CHEATS ENABLED on " + name);
        }

        /// <summary>Parses the field's number and runs the cheat with it, ignoring empty or invalid input.</summary>
        private static void Apply(TMP_InputField inputField, Action<int> cheat)
        {
            if (!int.TryParse(inputField.text, out var amount)) return;

            Debug.LogWarning($"CHEATING! Adding {amount} via {inputField.name}.");
            cheat(amount);
        }

        /// <summary>Opens or closes the cheat page, listing the locked achievements afresh when it opens.</summary>
        private void ToggleCheatMenu()
        {
            cheatMenu.enabled = !cheatMenu.enabled;
            if (cheatMenu.enabled)
            {
                ShowLockedAchievements();
            }
        }

        /// <summary>Fills the dropdown with the locked achievements; with none to unlock it says why and the dropdown and button are greyed out.</summary>
        private void ShowLockedAchievements()
        {
            unlockableAchievements ??= new UnlockableAchievements(ServiceLocator.Get<AchievementService>(), ServiceLocator.Get<WeeklyAchievementService>(), ServiceLocator.Get<LocalisationService>());
            unlockableAchievements.Refresh();
            achievementOptions.Clear();
            achievementOptions.AddRange(unlockableAchievements.Labels);
            achievementDropdown.ClearOptions();
            achievementDropdown.AddOptions(achievementOptions);
            achievementDropdown.SetValueWithoutNotify(0);
            achievementDropdown.interactable = unlockableAchievements.CanUnlock;
            unlockAchievementButton.interactable = unlockableAchievements.CanUnlock;
        }

        /// <summary>Unlocks the achievement chosen in the dropdown, paying its reward, and takes it off the list.</summary>
        private void UnlockChosenAchievement()
        {
            var label = unlockableAchievements.Unlock(achievementDropdown.value);
            if (label != null)
            {
                Debug.LogWarning($"CHEATING! Unlocking the achievement {label}.");
            }
            ShowLockedAchievements();
        }

        /// <summary>Deletes the save and starts a new game, like RESET ALL but without the confirmation, then lists every achievement as locked again.</summary>
        private void ResetPlayer()
        {
            Debug.LogWarning("CHEATING! Resetting the player.");
            ServiceLocator.Get<SaveService>().DeleteAll();
            ShowLockedAchievements();
        }

        /// <summary>Adds score to the running stage, if a stage is loaded.</summary>
        private static void AddScore(int amount)
        {
            if (ServiceLocator.TryGet<GameManager>(out var gameManager)) gameManager.IncrementScore(amount);
            else Debug.LogWarning("No GameManager is loaded, so score cannot be added outside a stage.");
        }
    }
}
