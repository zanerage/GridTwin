using System.Linq;
using GridTwin.Domain.Import;
using GridTwin.Runtime.Core;
using NUnit.Framework;

namespace GridTwin.Tests.EditMode
{
    public sealed class ImportValidationTests
    {
        #region Helpers

        private static SubstationDocument ValidDocument()
        {
            return new SubstationDocument
            {
                schemaVersion = 1,
                name = "Test",
                equipment = new[]
                {
                    new EquipmentRecord { id = "IN", type = "Infeed", voltageKv = 110f },
                    new EquipmentRecord { id = "CB", type = "CircuitBreaker", voltageKv = 110f, state = "open" },
                    new EquipmentRecord { id = "BB", type = "Busbar", voltageKv = 110f, length = 12f }
                },
                connections = new[]
                {
                    new ConnectionRecord { from = "IN", to = "CB" },
                    new ConnectionRecord { from = "CB", to = "BB" }
                }
            };
        }

        private static ValidationReport Validate(SubstationDocument document)
        {
            return new SubstationValidator().Validate(document);
        }

        #endregion

        #region Validator Tests

        [Test]
        public void ValidDocument_Passes_AndMaps()
        {
            var report = Validate(ValidDocument());
            var model = SubstationMapper.ToModel(ValidDocument());

            Assert.That(report.IsValid, Is.True, report.ToString());
            Assert.That(model.Count, Is.EqualTo(3));
            Assert.That(model.Get("CB").SwitchState, Is.EqualTo(Domain.Model.SwitchState.Open));
        }

        [Test]
        public void DemoSubstation_IsValid()
        {
            var result = SubstationLoader.LoadFromStreamingAssets("demo_110_20kv.json");

            Assert.That(result.Succeeded, Is.True, result.Report.ToString());
            Assert.That(result.Model.Count, Is.EqualTo(51));
        }

        [Test]
        public void NullDocument_IsInvalid()
        {
            Assert.That(Validate(null).IsValid, Is.False);
        }

        [Test]
        public void UnsupportedSchema_IsRejected()
        {
            var document = ValidDocument();
            document.schemaVersion = 99;

            Assert.That(Validate(document).HasErrorAt("schemaVersion"), Is.True);
        }

        [TestCase("../evil")]
        [TestCase("has space")]
        [TestCase("")]
        [TestCase("<script>")]
        public void UnsafeIds_AreRejected(string id)
        {
            var document = ValidDocument();
            document.equipment[1].id = id;

            Assert.That(Validate(document).HasErrorAt("equipment[1].id"), Is.True);
        }

        [Test]
        public void OverlongId_IsRejected()
        {
            var document = ValidDocument();
            document.equipment[1].id = new string('a', ImportLimits.MaxIdLength + 1);

            Assert.That(Validate(document).HasErrorAt("equipment[1].id"), Is.True);
        }

        [Test]
        public void DuplicateIds_AreRejected()
        {
            var document = ValidDocument();
            document.equipment[2].id = "CB";

            Assert.That(Validate(document).HasErrorAt("equipment[2].id"), Is.True);
        }

        [TestCase("Reactor")]
        [TestCase("3")]
        [TestCase((string)null)]
        public void UnknownTypes_AreRejected(string type)
        {
            var document = ValidDocument();
            document.equipment[1].type = type;

            Assert.That(Validate(document).HasErrorAt("equipment[1].type"), Is.True);
        }

        [Test]
        public void TypeNames_AreCaseInsensitive()
        {
            var document = ValidDocument();
            document.equipment[1].type = "circuitbreaker";

            Assert.That(Validate(document).IsValid, Is.True);
        }

        [Test]
        public void InvalidState_IsRejected()
        {
            var document = ValidDocument();
            document.equipment[1].state = "half";

            Assert.That(Validate(document).HasErrorAt("equipment[1].state"), Is.True);
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(1e9f)]
        public void OutOfRangeCoordinates_AreRejected(float value)
        {
            var document = ValidDocument();
            document.equipment[0].x = value;

            Assert.That(Validate(document).HasErrorAt("equipment[0].x"), Is.True);
        }

        [Test]
        public void VoltageOutsideRange_IsRejected()
        {
            var document = ValidDocument();
            document.equipment[0].voltageKv = 5000f;

            Assert.That(Validate(document).HasErrorAt("equipment[0].voltageKv"), Is.True);
        }

        [Test]
        public void ControlCharactersInNames_AreRejected()
        {
            var document = ValidDocument();
            document.equipment[0].name = "Line\u0007North";

            Assert.That(Validate(document).HasErrorAt("equipment[0].name"), Is.True);
        }

        [Test]
        public void DanglingConnection_IsRejected()
        {
            var document = ValidDocument();
            document.connections[1].to = "GHOST";

            Assert.That(Validate(document).HasErrorAt("connections[1].to"), Is.True);
        }

        [Test]
        public void SelfConnection_IsRejected()
        {
            var document = ValidDocument();
            document.connections[0].to = "IN";

            Assert.That(Validate(document).HasErrorAt("connections[0]"), Is.True);
        }

        [Test]
        public void MissingInfeed_IsRejected()
        {
            var document = ValidDocument();
            document.equipment[0].type = "Busbar";

            Assert.That(Validate(document).Errors.Any(issue => issue.Message.Contains("Infeed")), Is.True);
        }

        [Test]
        public void TransformerWithoutRating_IsRejected()
        {
            var document = ValidDocument();
            document.equipment[2].type = "PowerTransformer";

            Assert.That(Validate(document).HasErrorAt("equipment[2].ratedPowerMva"), Is.True);
        }

        [Test]
        public void TooManyEquipmentItems_AreRejected()
        {
            var document = ValidDocument();
            document.equipment = Enumerable.Range(0, ImportLimits.MaxEquipment + 1)
                .Select(index => new EquipmentRecord { id = $"E{index}", type = "Busbar", voltageKv = 20f })
                .ToArray();

            Assert.That(Validate(document).Errors.Any(issue => issue.Message.Contains("Too many")), Is.True);
        }

        [Test]
        public void Report_IsTruncated_ForHugeErrorCounts()
        {
            var document = ValidDocument();
            document.equipment = Enumerable.Range(0, 200)
                .Select(index => new EquipmentRecord { id = "bad id", type = "Nope", voltageKv = -1f })
                .ToArray();

            var report = Validate(document);

            Assert.That(report.Errors, Has.Count.EqualTo(ValidationReport.MaxReportedIssues));
            Assert.That(report.IsTruncated, Is.True);
        }

        #endregion

        #region Importer Tests

        [Test]
        public void Importer_RejectsInvalidJson()
        {
            var result = new SubstationImporter(new UnityJsonDeserializer()).Import("{ this is not json");

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Model, Is.Null);
        }

        [Test]
        public void Importer_RejectsEmptyInput()
        {
            Assert.That(new SubstationImporter(new UnityJsonDeserializer()).Import("   ").Succeeded, Is.False);
        }

        [Test]
        public void Importer_RejectsOversizedInput()
        {
            var json = new string('a', (int)ImportLimits.MaxFileBytes + 1);

            var result = new SubstationImporter(new UnityJsonDeserializer()).Import(json);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Report.Errors[0].Message, Does.Contain("larger"));
        }

        #endregion
    }
}
