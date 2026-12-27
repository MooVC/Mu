namespace Mu.Modelling.MutationalTests;

using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

public sealed class WhenValidateIsCalled
{
    [Test]
    public async Task GivenNullContextThenRejectsItEvenForAnUndefinedMutational()
    {
        // Arrange
        ValidationContext validationContext = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => Mutational.Undefined.Validate(validationContext));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(validationContext));
    }

    [Test]
    public async Task GivenUndefinedThenValidationIsSkipped()
    {
        // Arrange
        Mutational subject = Mutational.Undefined;
        var context = new ValidationContext(subject);
        var results = new List<ValidationResult>();

        // Act
        bool valid = await context.TryValidateAsync(results);

        // Assert
        _ = await Assert.That(valid).IsTrue();
        _ = await Assert.That(results).IsEmpty();
    }

    [Test]
    public async Task GivenUnnamedFactThenValidationErrorReturned()
    {
        // Arrange
        Mutational subject = Mutational.Undefined.OfType(Mutational.Kinds.Creational);
        var context = new ValidationContext(subject);
        var results = new List<ValidationResult>();

        // Act
        bool valid = await context.TryValidateAsync(results);

        // Assert
        _ = await Assert.That(valid).IsFalse();
        _ = await Assert.That(results).HasSingleItem();
        _ = await Assert.That(results[0].MemberNames).Contains(nameof(Mutational.Fact));
    }
}