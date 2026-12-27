namespace Mu.Modelling.ParameterTests;

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using MooVC.Syntax;

public sealed class WhenValidateIsCalled
{
    [Test]
    public async Task GivenNullContextThenRejectsItEvenForAnUndefinedParameter()
    {
        // Arrange
        ValidationContext validationContext = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => Parameter.Undefined.Validate(validationContext));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(validationContext));
    }

    [Test]
    public async Task GivenMultiLineDefaultThenValidationErrorReturned()
    {
        // Arrange
        var defaultValue = Snippet.From($"Alpha{Environment.NewLine}Beta");
        Parameter subject = ModellingTestData.CreateParameter(defaultValue: defaultValue);
        var context = new ValidationContext(subject);
        var results = new List<ValidationResult>();

        // Act
        bool valid = await context.TryValidateAsync(results);

        // Assert
        _ = await Assert.That(valid).IsFalse();
        _ = await Assert.That(results).HasSingleItem();
        _ = await Assert.That(results[0].MemberNames).Contains(nameof(Parameter.Default));
    }

    [Test]
    public async Task GivenUndefinedThenValidationIsSkipped()
    {
        // Arrange
        Parameter subject = Parameter.Undefined;
        var context = new ValidationContext(subject);
        var results = new List<ValidationResult>();

        // Act
        bool valid = await context.TryValidateAsync(results);

        // Assert
        _ = await Assert.That(valid).IsTrue();
        _ = await Assert.That(results).IsEmpty();
    }
}