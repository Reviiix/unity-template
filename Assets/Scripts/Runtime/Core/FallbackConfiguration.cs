using UnityEngine;

namespace UnityTemplate.Core
{
    /// <summary>The game configuration used when no remote configuration has been fetched yet (first launch offline, Remote Config unreachable or not set up). In the Editor it follows the live Remote Config: each fetch that differs updates this asset (FallbackConfigurationSync), so commit it when it changes.</summary>
    [CreateAssetMenu(fileName = "FallbackConfiguration", menuName = "Game/Fallback Configuration")]
    public sealed class FallbackConfiguration : ScriptableObject
    {
        [SerializeField] private GameConfiguration configuration = new();

        /// <summary>The fallback values; GameConfiguration's own defaults when the asset holds invalid values.</summary>
        public GameConfiguration Configuration => configuration != null && configuration.IsValid ? configuration : new GameConfiguration();

        /// <summary>Replaces the fallback values (Editor sync and tests).</summary>
        public void SetConfiguration(GameConfiguration newConfiguration)
        {
            configuration = newConfiguration;
        }
    }
}
