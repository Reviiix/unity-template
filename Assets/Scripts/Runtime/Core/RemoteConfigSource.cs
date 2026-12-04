namespace UnityTemplate.Core
{
    /// <summary>Where the game configuration (experience levels, holiday, dynamic achievements) comes from; stored as a number on GameInitialiser, so add new sources at the end.</summary>
    public enum RemoteConfigSource
    {
        UnityRemoteConfig,
        Firebase,
    }
}
