using System;
using System.IO;
using GridTwin.Domain.Import;
using UnityEngine;

namespace GridTwin.Runtime.Core
{
    public static class SubstationLoader
    {
        #region Constants

        public const string DataFolder = "Substations";

        #endregion

        #region Public API

        public static string DataDirectory => Path.Combine(Application.streamingAssetsPath, DataFolder);

        public static ImportResult LoadFromStreamingAssets(string fileName)
        {
            return LoadFromDirectory(DataDirectory, fileName);
        }

        public static ImportResult LoadFromDirectory(string directory, string fileName)
        {
            var report = new ValidationReport();
            if (!SubstationFilePolicy.TryResolve(directory, fileName, out var fullPath, out var error))
            {
                report.AddError("file", error);
                return new ImportResult(null, report);
            }

            try
            {
                var info = new FileInfo(fullPath);
                if (!info.Exists)
                {
                    report.AddError("file", $"File '{fileName}' was not found.");
                    return new ImportResult(null, report);
                }

                if (!SubstationFilePolicy.IsSizeAllowed(info.Length))
                {
                    report.AddError("file", $"File size {info.Length} bytes is outside the allowed range.");
                    return new ImportResult(null, report);
                }

                var json = File.ReadAllText(fullPath);
                return new SubstationImporter(new UnityJsonDeserializer()).Import(json);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                report.AddError("file", $"File could not be read: {exception.GetType().Name}.");
                return new ImportResult(null, report);
            }
        }

        #endregion
    }
}
