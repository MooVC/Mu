namespace Muify.Syntax.CSharp
{
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using static Muify.Syntax.CSharp.RecordExtensions_Resources;

    /// <content>
    /// Adds service registration support to records.
    /// </content>
    internal static partial class RecordExtensions
    {
        /// <summary>
        /// Implements <c>IRegistrar</c> on a record declaration.
        /// </summary>
        /// <param name="record">The record to extend.</param>
        /// <param name="body">The statements that register services with the container.</param>
        /// <param name="name">The name of the record.</param>
        /// <returns>The declaration with a static <c>Register</c> method.</returns>
        public static Record WithRegistrar(this Record record, Snippet body, Name name)
        {
            _ = record.MustNotBeNull(message: WithRegistrarRecordRequired);
            _ = body.MustNotBeNull(message: WithRegistrarBodyRequired);
            _ = name.MustNotBeNull(message: WithRegistrarNameRequired);

            Symbol configuration = (Name: "IConfiguration", Qualifier: "Microsoft.Extensions.Configuration");
            Symbol container = (Name: "Container", Qualifier: "SimpleInjector");

            body = body.IsEmpty
                ? Snippet.From(Configuration.Options, "// There are no registrars defines within the assembly")
                : body;

            return record.Implements((Name: "IRegistrar", Qualifier: "Mu.Composition"))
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