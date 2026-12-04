using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UnityTemplate.Accessibility;
using UnityTemplate.Audio;
using UnityTemplate.Core;
using UnityTemplate.Economy;
using UnityTemplate.Theming;

namespace UnityTemplate.UserInterface
{
    /// <summary>Reward juice: pooled coins (credits) or stars (premium credits) burst out where a reward came from, then fly into the matching balance chip with a ding each and a bounce. Nothing spawns when no balance chip is showing or when effects or motion are off.</summary>
    [RequireComponent(typeof(Canvas))]
    public class CoinEffects : MonoBehaviour
    {
        private const int MinimumCoins = 6;
        private const int MaximumCoins = 16;
        private const int CreditsPerCoin = 25;
        private const float BurstSeconds = 0.35f;
        private const float FlySeconds = 0.55f;
        private const float StaggerSeconds = 0.05f;
        private const float BurstRadiusMinimum = 90f;
        private const float BurstRadiusMaximum = 200f;
        private const float ArcHeight = 220f;
        private const float LandedScale = 0.55f;
        private const float PitchStepPerCoin = 0.035f;
        [SerializeField] private Sprite creditsSprite;
        [SerializeField] private Sprite premiumCreditsSprite;
        [SerializeField] private float coinSize = 72f;
        private RectTransform area;
        private Canvas areaCanvas;
        private CreditsDisplay[] displays;
        private ObjectPooler pool;
        private AudioManager audioManager;
        private ThemeService theme;
        private AccessibilityService accessibility;

        /// <summary>Caches the services and every balance display; called once by UserInterfaceManager.</summary>
        public void Initialise()
        {
            area = (RectTransform)transform;
            areaCanvas = GetComponent<Canvas>();
            displays = FindObjectsByType<CreditsDisplay>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            pool = ServiceLocator.Get<ObjectPooler>();
            audioManager = ServiceLocator.Get<AudioManager>();
            theme = ServiceLocator.Get<ThemeService>();
            accessibility = ServiceLocator.Get<AccessibilityService>();
        }

        /// <summary>Plays the effect for a reward from the given source, if a balance chip for its currency is showing and effects and motion are on; returns whether it played.</summary>
        public bool Play(Currency currency, long amount, RectTransform source)
        {
            if (amount <= 0 || source == null || accessibility.IsMotionOff)
            {
                return false;
            }
            var display = ShownDisplay();
            if (display == null)
            {
                return false;
            }
            var start = ToAreaPoint(source);
            var target = ToAreaPoint(display.ChipFor(currency));
            var count = Mathf.Clamp((int)(amount / CreditsPerCoin), MinimumCoins, MaximumCoins);
            audioManager.PlayCoinBurstSound();
            for (var i = 0; i < count; i++)
            {
                Launch(currency, display, start, target, i);
            }
            return true;
        }

        /// <summary>Returns the balance display that is on screen, or null when none is.</summary>
        private CreditsDisplay ShownDisplay()
        {
            foreach (var display in displays)
            {
                if (display != null && display.IsShown)
                {
                    return display;
                }
            }
            return null;
        }

        /// <summary>Takes a coin from the pool and plays its burst, its curved flight to the chip and its landing.</summary>
        private void Launch(Currency currency, CreditsDisplay display, Vector2 start, Vector2 target, int index)
        {
            var coin = pool.Get(PoolKey.RewardCoin);
            var rect = (RectTransform)coin.transform;
            rect.SetParent(area, false);
            rect.sizeDelta = new Vector2(coinSize, coinSize);
            rect.anchoredPosition = start;
            rect.localScale = Vector3.zero;
            rect.localRotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            var image = coin.GetComponent<Image>();
            image.sprite = currency == Currency.Credits ? creditsSprite : premiumCreditsSprite;
            image.color = theme.Get(currency == Currency.Credits ? ThemeColour.Coin : ThemeColour.PremiumCoin);

            var burstPoint = start + Random.insideUnitCircle.normalized * Random.Range(BurstRadiusMinimum, BurstRadiusMaximum);
            var control = (burstPoint + target) * 0.5f + Vector2.up * ArcHeight + Vector2.right * Random.Range(-ArcHeight, ArcHeight) * 0.5f;
            var flight = 0f;
            DOTween.Sequence()
                .Append(DOTween.To(() => rect.anchoredPosition, position => rect.anchoredPosition = position, burstPoint, BurstSeconds).SetEase(Ease.OutCubic))
                .Join(DOTween.To(() => 0f, scale => rect.localScale = Vector3.one * scale, 1f, BurstSeconds).SetEase(Ease.OutBack))
                .AppendInterval(index * StaggerSeconds)
                .Append(DOTween.To(() => flight, progress =>
                {
                    flight = progress;
                    rect.anchoredPosition = QuadraticBezier(burstPoint, control, target, progress);
                    rect.localScale = Vector3.one * Mathf.Lerp(1f, LandedScale, progress);
                    rect.localRotation = Quaternion.Euler(0, 0, progress * 540f);
                }, 1f, FlySeconds).SetEase(Ease.InCubic))
                .SetLink(coin)
                .OnComplete(() =>
                {
                    audioManager.PlayCoinPickupSound(1f + index * PitchStepPerCoin);
                    display.Bounce(currency);
                    pool.Release(PoolKey.RewardCoin, coin);
                });
        }

        /// <summary>Converts the centre of any UI rect to a position in this effect's area.</summary>
        private Vector2 ToAreaPoint(RectTransform rect)
        {
            var canvas = rect.GetComponentInParent<Canvas>();
            var camera = canvas == null || canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
            var screenPoint = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
            var areaCamera = areaCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : areaCanvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screenPoint, areaCamera, out var point);
            return point;
        }

        /// <summary>Returns a point on the curve from start to end bending towards control.</summary>
        private static Vector2 QuadraticBezier(Vector2 start, Vector2 control, Vector2 end, float progress)
        {
            var inverse = 1f - progress;
            return inverse * inverse * start + 2f * inverse * progress * control + progress * progress * end;
        }
    }
}
