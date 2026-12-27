namespace Muify.Syntax.CSharp
{
    using System.ComponentModel;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using static Muify.Syntax.CSharp.StructExtensions_Resources;
    using Characteristics = Mu.Modelling.Characteristics;

    /// <summary>
    /// Builds serialization binders for structs while preserving their modifiers.
    /// </summary>
    internal static partial class StructExtensions
    {
        /// <summary>
        /// Implements <c>IBinder</c> on a struct declaration.
        /// </summary>
        /// <param name="struct">The struct to extend.</param>
        /// <param name="body">The statements that configure the protobuf model.</param>
        /// <param name="characteristics">The modifiers of the original struct.</param>
        /// <param name="name">The name of the struct.</param>
        /// <returns>The declaration with a static <c>Bind</c> method.</returns>
        public static Struct WithBinder(this Struct @struct, Snippet body, Characteristics characteristics, Name name)
        {
            _ = @struct.MustNotBeNull(message: WithBinderStructRequired);
            _ = body.MustNotBeNull(message: WithBinderBodyRequired);
            _ = characteristics.MustNotBeNull(message: WithBinderCharacteristicsRequired);
            _ = name.MustNotBeNull(message: WithBinderNameRequired);

            Symbol model = (Name: "RuntimeTypeModel", Qualifier: "ProtoBuf.Meta");

            Struct.Kinds behaviors = GetBehavior(characteristics);

            body = body.IsEmpty
                ? Snippet.From(Configuration.Options, "// There are no properties to map")
                : body;

            return @struct.Implements((Name: "IBinder", Qualifier: "Mu.Serialization"))
                .Named(name)
                .WithMethods(register => register
                    .Accepts((Name: "Model", Type: model))
                    .Named("Bind")
                    .Returns(result => result
                        .OfType(model)
                        .WithMode(Result.Modes.Synchronous))
                    .WithBody(body.Prepend(Configuration.Options, GuardClause.NotNull("model", WithBinderModelRequired), Snippet.Blank))
                    .WithExtensibility(Modifiers.Static))
                .WithBehavior(behaviors)
                .WithScope(Scopes.Unspecified);
        }

        /// <summary>
        /// Translates struct modifiers into syntax flags.
        /// </summary>
        /// <param name="characteristics">The characteristics of the source type.</param>
        /// <returns>The applicable record, ref and readonly flags.</returns>
        internal static Struct.Kinds GetBehavior(Characteristics characteristics)
        {
            Struct.Kinds behavior = Struct.Kinds.Default;

            if (characteristics.IsRecord)
            {
                behavior = Struct.Kinds.Record;
            }
            else if (characteristics.IsRef)
            {
                behavior = Struct.Kinds.Ref;
            }

            if (characteristics.IsReadOnly)
            {
                behavior = behavior.IsDefault
                    ? Struct.Kinds.ReadOnly
                    : Struct.Kinds.ReadOnly + behavior;
            }

            return behavior;
        }
    }
}