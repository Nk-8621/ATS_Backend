using Ats.Api.Logic.CustomExceptions;

namespace Ats.Api.Logic.Helpers
{
    /// <summary>Collects field errors (camelCase keys, as the frontend expects).</summary>
    public class ValidationErrors
    {
        private readonly Dictionary<string, List<string>> _errors = new();

        public void Add(string field, string message)
        {
            if (!_errors.TryGetValue(field, out var list))
            {
                list = new List<string>();
                _errors[field] = list;
            }
            list.Add(message);
        }

        public bool HasErrors => _errors.Count > 0;

        public void ThrowIfAny()
        {
            if (HasErrors)
            {
                throw new ValidationFailedException(_errors.ToDictionary(e => e.Key, e => e.Value.ToArray()));
            }
        }
    }
}
