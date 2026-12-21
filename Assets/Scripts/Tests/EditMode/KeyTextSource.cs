using UnityTemplate.Localisation;

namespace UnityTemplate.Tests
{
    /// <summary>Stands in for the Game string table in tests: returns each key itself, followed by its arguments in brackets.</summary>
    public sealed class KeyTextSource : ITextSource
    {
        public string Get(string key)
        {
            return key;
        }

        public string Get(string key, params object[] arguments)
        {
            return arguments.Length == 0 ? key : key + "(" + string.Join(",", arguments) + ")";
        }
    }
}
