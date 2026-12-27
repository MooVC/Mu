namespace Muify.Syntax.CSharp
{
    using System.ComponentModel;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;

    /// <content>
    /// Adds protobuf binding support to classes.
    /// </content>
    internal static partial class ClassExtensions
    {
        /// <summary>
        /// Implements <c>IBinder</c> on a class declaration.
        /// </summary>
        /// <param name="class">The class to extend.</param>
        /// <param name="body">The statements that configure the protobuf model.</param>
        /// <param name="name">The name of the class.</param>
        /// <returns>The declaration with a static <c>Bind</c> method.</returns>
        public static Class WithBinder(this Class @class, Snippet body, Name name)
        {
            Symbol model = (Name: "RuntimeTypeModel", Qualifier: "ProtoBuf.Meta");

            body = body.IsEmpty
                ? Snippet.From(Configuration.Options, "// There are no properties to map")
                : body;

            return @class.Implements((Name: "IBinder", Qualifier: "Mu.Serialization"))
                .Named(name)
                .WithExtensibility(Modifiers.Implicit)
                .WithMethods(register => register
                    .Accepts((Name: "Model", Type: model))
                    .Named("Bind")
                    .Returns(result => result
                        .OfType(model)
                        .WithMode(Result.Modes.Synchronous))
                    .WithBody(body)
                    .WithExtensibility(Modifiers.Static))
                .WithScope(Scopes.Unspecified);
        }
    }
}