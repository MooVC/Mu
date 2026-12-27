namespace Muify.Syntax.CSharp
{
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using static Muify.Configuration;
    using static Muify.Syntax.CSharp.SymbolExtensions_Resources;

    /// <summary>
    /// Renders calls to generated serialization binders.
    /// </summary>
    internal static partial class SymbolExtensions
    {
        /// <summary>
        /// Builds a call to apply the binder once across hosts sharing the default protobuf model.
        /// </summary>
        /// <param name="symbol">The type that implements the binder.</param>
        /// <param name="whenUndefined">Whether to skip the call if the model already has a binding for the type.</param>
        /// <returns>The C# statement, including the binding check when requested.</returns>
        public static string ToBinding(this Symbol symbol, bool whenUndefined = false)
        {
            _ = symbol.MustNotBeNull(message: ToBindingSymbolRequired);

            Symbol model = (Name: "RuntimeTypeModel.Default", Qualifier: "ProtoBuf.Meta");
            Symbol extensions = (Name: "RuntimeTypeModelExtensions", Qualifier: "Mu.Serialization");
            string binding = $"_ = {Render(extensions)}.BindOnce<{Render(symbol)}>({Render(model)});";

            if (!whenUndefined)
            {
                return binding;
            }

            return Snippet.From(Configuration.Options, binding)
                .Block(Configuration.Options, $"if (!{Render(extensions)}.HasBinding<{Render(symbol)}>({Render(model)}))");
        }
    }
}