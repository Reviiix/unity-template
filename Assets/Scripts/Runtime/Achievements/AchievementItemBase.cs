using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;
using UnityTemplate.Core;
using UnityTemplate.Localisation;
using UnityTemplate.Utilities;

namespace UnityTemplate.Achievements
{
    /// <summary>Shared parts of an achievement row and an achievement popup: background, icon, title, description and reward texts.</summary>
    [RequireComponent(typeof(Image))]
    public abstract class AchievementItemBase : MonoBehaviour
    {
        [SerializeField] protected Image graphic;
        [SerializeField] protected TMP_Text title;
        [SerializeField] protected TMP_Text description;
        [SerializeField] protected TMP_Text reward;
        private Image background;
        private AsyncOperationHandle<Sprite> iconHandle;

        public Image Background => background != null ? background : background = GetComponent<Image>();

        /// <summary>Fills in the texts and loads the icon of an achievement.</summary>
        protected async void ShowTexts(AchievementInfo achievement)
        {
            WriteTexts(achievement);
            if (achievement.Icon == null || !achievement.Icon.RuntimeKeyIsValid()) return;

            ReleaseIcon();
            iconHandle = Addressables.LoadAssetAsync<Sprite>(achievement.Icon);
            var icon = await iconHandle.ToAwaitable();
            if (this == null) return;
            graphic.sprite = icon;
            graphic.color = Color.white;
        }

        /// <summary>Writes an achievement's title, description and reward in the selected language.</summary>
        public void WriteTexts(AchievementInfo achievement)
        {
            var texts = ServiceLocator.Get<LocalisationService>();
            title.text = achievement.GetTitle(texts);
            description.text = achievement.GetDescription(texts);
            reward.SetText("{0:0}", achievement.Reward);
        }

        /// <summary>Releases the loaded icon when the row or toast is destroyed.</summary>
        protected virtual void OnDestroy()
        {
            ReleaseIcon();
        }

        /// <summary>Releases the previously loaded icon handle, if any.</summary>
        private void ReleaseIcon()
        {
            if (iconHandle.IsValid()) Addressables.Release(iconHandle);
        }
    }
}
