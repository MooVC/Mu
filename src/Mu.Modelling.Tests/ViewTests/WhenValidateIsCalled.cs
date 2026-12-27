namespace Mu.Modelling.ViewTests;

using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using MooVC.Syntax;

public sealed class WhenValidateIsCalled
{
    private const string ViewNameValue = "View";

    [Test]
    public async Task GivenNullContextThenRejectsItEvenForAnUndefinedView()
    {
        // Arrange
        ValidationContext validationContext = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => View.Undefined.Validate(validationContext));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(validationContext));
    }

    [Test]
    public async Task GivenUndefinedThenValidationIsSkipped()
    {
        // Arrange
        View subject = View.Undefined;
        var context = new ValidationContext(subject);
        var results = new List<ValidationResult>();

        // Act
        bool valid = await context.TryValidateAsync(results);

        // Assert
        _ = await Assert.That(valid).IsTrue();
        _ = await Assert.That(results).IsEmpty();
    }

    [Test]
    public async Task GivenUnqualifiedFactThenValidationErrorReturned()
    {
        // Arrange
        View subject = View.Undefined
            .Named(ViewNameValue)
            .RenderedOn(Qualifier.Unqualified);

        var context = new ValidationContext(subject);
        var results = new List<ValidationResult>();

        // Act
        bool valid = await context.TryValidateAsync(results);

        // Assert
        _ = await Assert.That(valid).IsFalse();
        _ = await Assert.That(results).HasSingleItem();
        _ = await Assert.That(results[0].MemberNames).Contains(nameof(View.Facts));
    }
}