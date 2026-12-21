namespace UnityTemplate.Localisation
{
    /// <summary>Looks up Game string table texts in the selected language; LocalisationService is the real one, and tests can stand in their own.</summary>
    public interface ITextSource
    {
        /// <summary>Returns the text for a key.</summary>
        string Get(string key);

        /// <summary>Returns the text for a key with its {0}, {1}... placeholders filled in.</summary>
        string Get(string key, params object[] arguments);
    }
}
