using System.Collections.Generic;
using System.Linq;

namespace GridTwin.Domain.Import
{
    public readonly struct ValidationIssue
    {
        #region State

        public string Path { get; }
        public string Message { get; }

        #endregion

        #region Construction

        public ValidationIssue(string path, string message)
        {
            Path = path;
            Message = message;
        }

        #endregion

        #region Overrides

        public override string ToString()
        {
            return string.IsNullOrEmpty(Path) ? Message : $"{Path}: {Message}";
        }

        #endregion
    }

    public sealed class ValidationReport
    {
        #region Constants

        public const int MaxReportedIssues = 50;

        #endregion

        #region State

        private readonly List<ValidationIssue> errors = new List<ValidationIssue>();

        public IReadOnlyList<ValidationIssue> Errors => errors;
        public bool IsValid => errors.Count == 0;
        public bool IsTruncated { get; private set; }

        #endregion

        #region Public API

        public void AddError(string path, string message)
        {
            if (errors.Count >= MaxReportedIssues)
            {
                IsTruncated = true;
                return;
            }

            errors.Add(new ValidationIssue(path, message));
        }

        public bool HasErrorAt(string pathPrefix)
        {
            return errors.Any(issue => issue.Path != null && issue.Path.StartsWith(pathPrefix));
        }

        public override string ToString()
        {
            if (IsValid)
                return "Valid";

            var lines = string.Join("\n", errors.Select(issue => issue.ToString()));
            return IsTruncated ? $"{lines}\n(more issues not shown)" : lines;
        }

        #endregion
    }
}
