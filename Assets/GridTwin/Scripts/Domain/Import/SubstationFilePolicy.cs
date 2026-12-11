using System;
using System.IO;

namespace GridTwin.Domain.Import
{
    public static class SubstationFilePolicy
    {
        #region Public API

        public static bool TryResolve(string rootDirectory, string requestedFileName, out string fullPath, out string error)
        {
            fullPath = null;

            if (string.IsNullOrWhiteSpace(rootDirectory))
            {
                error = "Data directory is not configured.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(requestedFileName))
            {
                error = "No substation file was requested.";
                return false;
            }

            if (requestedFileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
                || requestedFileName.Contains("..")
                || Path.IsPathRooted(requestedFileName)
                || requestedFileName != Path.GetFileName(requestedFileName))
            {
                error = "File name must be a plain file name inside the data directory.";
                return false;
            }

            if (!string.Equals(Path.GetExtension(requestedFileName), ImportLimits.FileExtension, StringComparison.OrdinalIgnoreCase))
            {
                error = $"Only {ImportLimits.FileExtension} files can be imported.";
                return false;
            }

            var root = Path.GetFullPath(rootDirectory);
            var candidate = Path.GetFullPath(Path.Combine(root, requestedFileName));
            var rootWithSeparator = root.EndsWith(Path.DirectorySeparatorChar.ToString()) ? root : root + Path.DirectorySeparatorChar;

            if (!candidate.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
            {
                error = "Resolved path leaves the data directory.";
                return false;
            }

            fullPath = candidate;
            error = string.Empty;
            return true;
        }

        public static bool IsSizeAllowed(long byteCount)
        {
            return byteCount > 0 && byteCount <= ImportLimits.MaxFileBytes;
        }

        #endregion
    }
}
