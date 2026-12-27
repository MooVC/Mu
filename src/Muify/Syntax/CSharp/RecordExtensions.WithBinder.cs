namespace Muify.Syntax.CSharp
{
    using System.ComponentModel;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;

    /// <summary>
    /// Builds record declarations for generated serialization and registration code.
    /// </summary>
    internal static partial class RecordExtensions
    {
        /// <summary>
        /// Implements <c>IBinder</c> on a record declaration.
        /// </summary>
        /// <param name="record">The record to extend.</param>
        /// <param name="body">The statements that configure the protobuf model.</param>
        /// <param name="name">The name of the record.</param>
        /// <returns>The declaration with a static <c>Bind</c> method.</returns>
        public static Record WithBinder(this Record record, Snippet body, Name name)
        {
            Symbol model = (Name: "RuntimeTypeModel", Qualifier: "ProtoBuf.Meta");

            body = body.IsEmpty
                ? Snippet.From(Configuration.Options, "// There are no properties to map")
                : body;

            return record.Implements((Name: "IBinder", Qualifier: "Mu.Serialization"))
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