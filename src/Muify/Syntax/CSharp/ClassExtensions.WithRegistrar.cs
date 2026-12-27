namespace Muify.Syntax.CSharp
{
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using static Muify.Syntax.CSharp.ClassExtensions_Resources;

    /// <content>
    /// Adds service registration support to classes.
    /// </content>
    internal static partial class ClassExtensions
    {
        /// <summary>
        /// Implements <c>IRegistrar</c> on a class declaration.
        /// </summary>
        /// <param name="class">The class to extend.</param>
        /// <param name="body">The statements that register services with the container.</param>
        /// <param name="name">The name of the class.</param>
        /// <returns>The declaration with a static <c>Register</c> method.</returns>
        public static Class WithRegistrar(this Class @class, Snippet body, Name name)
        {
            _ = @class.MustNotBeNull(message: WithRegistrarClassRequired);
            _ = body.MustNotBeNull(message: WithRegistrarBodyRequired);
            _ = name.MustNotBeNull(message: WithRegistrarNameRequired);

            Symbol configuration = (Name: "IConfiguration", Qualifier: "Microsoft.Extensions.Configuration");
            Symbol container = (Name: "Container", Qualifier: "SimpleInjector");

            body = body.IsEmpty
                ? Snippet.From(Configuration.Options, "// There are no registrars defines within the assembly")
                : body;

            return @class.Implements((Name: "IRegistrar", Qualifier: "Mu.Composition"))
                .Named(name)
                .WithExtensibility(Modifiers.Implicit)
                .WithMethods(register => register
                    .Accepts((Name: "Configuration", Type: configuration))
                    .Accepts((Name: "Container", Type: container))
                    .Named("Register")
                    .Returns(Result.Void)
                    .WithBody(body.Prepend(
                        Configuration.Options,
                        GuardClause.NotNull("configuration", WithRegistrarConfigurationRequired),
                        GuardClause.NotNull("container", WithRegistrarContainerRequired),
                        Snippet.Blank))
                    .WithExtensibility(Modifiers.Static))
                .WithScope(Scopes.Unspecified);
        }
    }
}