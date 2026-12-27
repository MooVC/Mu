namespace Mu.Modelling.NonMutationalTests;

using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

public sealed class WhenValidateIsCalled
{
    [Test]
    public async Task GivenNullContextThenRejectsItEvenForAnUndefinedNonMutational()
    {
        // Arrange
        ValidationContext validationContext = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => NonMutational.Undefined.Validate(validationContext));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(validationContext));
    }

    [Test]
    public async Task GivenUndefinedThenValidationIsSkipped()
    {
        // Arrange
        NonMutational subject = NonMutational.Undefined;
        var context = new ValidationContext(subject);
        var results = new List<ValidationResult>();

        // Act
        bool valid = await context.TryValidateAsync(results);

        // Assert
        _ = await Assert.That(valid).IsTrue();
        _ = await Assert.That(results).IsEmpty();
    }

    [Test]
    public async Task GivenUnnamedViewThenValidationErrorReturned()
    {
        // Arrange
        NonMutational subject = NonMutational.Undefined.From(NonMutational.Kinds.WriteStore);
        var context = new ValidationContext(subject);
        var results = new List<ValidationResult>();

        // Act
        bool valid = await context.TryValidateAsync(results);

        // Assert
        _ = await Assert.That(valid).IsFalse();
        _ = await Assert.That(results).HasSingleItem();
        _ = await Assert.That(results[0].MemberNames).Contains(nameof(NonMutational.View));
    }
}