using System;
using GridTwin.Domain.Model;

namespace GridTwin.Domain.Import
{
    public interface IJsonDeserializer
    {
        T Deserialize<T>(string json) where T : class;
    }

    public sealed class ImportResult
    {
        #region State

        public SubstationModel Model { get; }
        public ValidationReport Report { get; }
        public bool Succeeded => Model != null && Report.IsValid;

        #endregion

        #region Construction

        public ImportResult(SubstationModel model, ValidationReport report)
        {
            Model = model;
            Report = report ?? new ValidationReport();
        }

        #endregion
    }

    public sealed class SubstationImporter
    {
        #region State

        private readonly IJsonDeserializer deserializer;
        private readonly SubstationValidator validator;

        #endregion

        #region Construction

        public SubstationImporter(IJsonDeserializer deserializer, SubstationValidator validator = null)
        {
            this.deserializer = deserializer ?? throw new ArgumentNullException(nameof(deserializer));
            this.validator = validator ?? new SubstationValidator();
        }

        #endregion

        #region Public API

        public ImportResult Import(string json)
        {
            var report = new ValidationReport();
            if (string.IsNullOrWhiteSpace(json))
            {
                report.AddError(string.Empty, "File is empty.");
                return new ImportResult(null, report);
            }

            if (json.Length > ImportLimits.MaxFileBytes)
            {
                report.AddError(string.Empty, $"File is larger than {ImportLimits.MaxFileBytes} bytes.");
                return new ImportResult(null, report);
            }

            SubstationDocument document;
            try
            {
                document = deserializer.Deserialize<SubstationDocument>(json);
            }
            catch (Exception exception) when (exception is ArgumentException || exception is FormatException || exception is InvalidOperationException)
            {
                report.AddError(string.Empty, "File is not valid JSON.");
                return new ImportResult(null, report);
            }

            report = validator.Validate(document);
            if (!report.IsValid)
                return new ImportResult(null, report);

            return new ImportResult(SubstationMapper.ToModel(document), report);
        }

        #endregion
    }
}
