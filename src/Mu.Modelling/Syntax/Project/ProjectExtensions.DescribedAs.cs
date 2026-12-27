namespace Mu.Modelling.Components.Syntax.Project
{
    using Ardalis.GuardClauses;
    using MooVC;
    using MooVC.Syntax.Project;
    using static Mu.Modelling.Syntax.Project.ProjectExtensions_Resources;

    /// <summary>
    /// Applies model metadata to a project definition.
    /// </summary>
    public static partial class ProjectExtensions
    {
        /// <summary>
        /// Adds a description property to the project when descriptive text is available.
        /// </summary>
        /// <param name="project">The project to describe.</param>
        /// <param name="description">The description from the model.</param>
        /// <returns>The updated project, or the original project for an empty description.</returns>
        public static Project DescribedAs(this Project project, Description description)
        {
            _ = Guard.Against.Null(project, message: DescribedAsProjectRequired);
            _ = Guard.Against.Null(description, message: DescribedAsDescriptionRequired);

            return project.ForkOn(
                _ => description.IsUndescribed,
                @true: _ => _,
                @false: subject => subject.WithPropertyGroups(group => group
                    .WithProperty(nameof(Description), description)));
        }
    }
}