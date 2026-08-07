using FeedbackETL.Data.Shared.Interfaces.Helpers;

namespace FeedbackETL.Data.Shared.Helpers
{
    /// <summary>Normalizes raw identifiers by extracting numeric portions and trimming source strings.</summary>
    public class IdNormalizationHelper : IIdNormalizationHelper
    {
        /// <inheritdoc />
        public string CleanSourceString(string? rawSource)
        {
            return string.IsNullOrWhiteSpace(rawSource) ? string.Empty : rawSource.Trim();
        }

        /// <inheritdoc />
        public string ExtractNumericId(string? rawId)
        {
            if (string.IsNullOrWhiteSpace(rawId))
                return string.Empty;

            var digitsOnly = new string(rawId.Where(char.IsDigit).ToArray());

            return int.TryParse(digitsOnly, out int cleanId) ? cleanId.ToString() : string.Empty;
        }
    }
}
