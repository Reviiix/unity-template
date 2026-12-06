namespace UnityTemplate.Progression
{
    /// <summary>How a stage was finished. Each map path opens from one exit, so a stage with a secret exit can open a path the normal finish doesn't. Saved by number: add new exits at the end.</summary>
    public enum StageExit
    {
        Normal = 0,
        Secret = 1,
    }
}
