
using System;
using GameLingo.Models;
using GameLingo.Services;
using Xunit;

namespace GameLingo.Tests.Unit
{
    public class RecognitionQualityServiceTests
    {
        [Theory]
        [InlineData("TC-QUA-001", 0.7499, 0.70, RecognitionQuality.Rejected)]
        [InlineData("TC-QUA-002", 0.7500, 0.40, RecognitionQuality.Temporary)]
        [InlineData("TC-QUA-003", 0.7501, 0.40, RecognitionQuality.Temporary)]
        [InlineData("TC-QUA-004", 0.85, 0.3999, RecognitionQuality.Rejected)]
        [InlineData("TC-QUA-005", 0.85, 0.4000, RecognitionQuality.Temporary)]
        [InlineData("TC-QUA-006", 0.85, 0.4001, RecognitionQuality.Temporary)]
        [InlineData("TC-QUA-007", 0.8999, 0.70, RecognitionQuality.Temporary)]
        [InlineData("TC-QUA-008", 0.9000, 0.70, RecognitionQuality.Persistent)]
        [InlineData("TC-QUA-009", 0.9001, 0.70, RecognitionQuality.Persistent)]
        [InlineData("TC-QUA-010", 0.95, 0.6999, RecognitionQuality.Temporary)]
        [InlineData("TC-QUA-011", 0.95, 0.7000, RecognitionQuality.Persistent)]
        [InlineData("TC-QUA-012", 0.95, 0.7001, RecognitionQuality.Persistent)]
        [InlineData("TC-QUA-013", 0.00, 0.00, RecognitionQuality.Rejected)]
        [InlineData("TC-QUA-014", 1.00, 1.00, RecognitionQuality.Persistent)]
        public void Evaluate_BoundaryValues_ReturnsExpectedQuality(
            string testCaseId,
            double average,
            double minimum,
            RecognitionQuality expected)
        {
            // Arrange
            var result = CreateResult(average, minimum);

            // Act
            var actual = RecognitionQualityService.Evaluate(result);

            // Assert
            Assert.True(
                expected == actual,
                $"{testCaseId}: Expected {expected}, but received {actual}.");
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData("\t")]
        [InlineData("\n")]
        public void Evaluate_EmptyText_ReturnsRejected(string text)
        {
            // Arrange
            var result = new RecognitionResult(
                text,
                0.99,
                0.99,
                Array.Empty<CharacterConfidence>());

            // Act
            var actual = RecognitionQualityService.Evaluate(result);

            // Assert
            Assert.Equal(RecognitionQuality.Rejected, actual);
        }

        [Theory]
        [InlineData(double.NaN, 0.90)]
        [InlineData(0.90, double.NaN)]
        [InlineData(double.PositiveInfinity, 0.90)]
        [InlineData(0.90, double.PositiveInfinity)]
        [InlineData(double.NegativeInfinity, 0.90)]
        [InlineData(0.90, double.NegativeInfinity)]
        public void Evaluate_NonFiniteConfidence_ReturnsRejected(
            double average,
            double minimum)
        {
            // Arrange
            var result = CreateResult(average, minimum);

            // Act
            var actual = RecognitionQualityService.Evaluate(result);

            // Assert
            Assert.Equal(RecognitionQuality.Rejected, actual);
        }

        private static RecognitionResult CreateResult(
            double average,
            double minimum)
        {
            return new RecognitionResult(
                "日本語",
                average,
                minimum,
                Array.Empty<CharacterConfidence>());
        }
    }
}
