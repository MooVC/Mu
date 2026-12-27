namespace Muify.Service
{
    using System.Collections.Generic;
    using System.Text.RegularExpressions;
    using Light.GuardClauses;
    using MooVC;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using Muify.Syntax.CSharp;
    using static Muify.Service.GenerateBinderWhenFeatureReferenceVisited_Resources;
    using Attribute = Mu.Modelling.Attribute;
    using BinderStructExtensions = Muify.Syntax.CSharp.StructExtensions;
    using TimeSpan = System.TimeSpan;

    /// <summary>
    /// Generates protobuf binders for types referenced by feature requests or results.
    /// </summary>
    internal sealed class GenerateBinderWhenFeatureReferenceVisited
        : IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Features.Feature.Metadata.References.Poco, File>
    {
        /// <summary>
        /// Checks whether a referenced type needs and can accept a generated binder.
        /// </summary>
        /// <param name="poco">The declaration and existing bindings of the referenced type.</param>
        /// <returns>Whether the type is accessible, partial and missing both a local and a domain binder.</returns>
        public static bool CanGenerateBinder(Poco poco)
        {
            _ = poco.MustNotBeNull(message: CanGenerateBinderPocoRequired);

            return poco.IsAccessible
                && poco.IsPartial
                && !poco.HasBinder
                && !poco.HasDomainBinder
                && !poco.Qualification.IsUnnamed
                && !poco.Characteristics.IsUndefined
                && !poco.IsUndefined;
        }

        /// <summary>
        /// Builds a binder declaration inside any containing partial types.
        /// </summary>
        /// <param name="poco">The referenced type to bind.</param>
        /// <returns>The generated source, or no files if the type is ineligible.</returns>
        public static IEnumerable<File> Generate(Poco poco)
        {
            _ = poco.MustNotBeNull(message: GeneratePocoRequired);

            if (!CanGenerateBinder(poco))
            {
                yield break;
            }

            Snippet bindings = ApplyBindings(poco);
            Type declaration = CreateBinder(poco, bindings);

            foreach (Poco containingType in poco.ContainingTypes)
            {
                declaration = WrapInContainingType(declaration, containingType);
            }

            string content = Define(declaration)
                .From(poco.Qualification.Qualifier)
                .ToSnippet(Configuration.Options);

            content = NormalizeRecordStructDeclarations(content);

            yield return new File(content, $"{poco.Qualification.Qualifier}.{poco.Qualification.Moniker}.Binder");
        }

        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit.Features.Feature.Metadata.References.Poco poco)
        {
            _ = poco.MustNotBeNull(message: ObservePocoRequired);

            return Generate(poco._Value);
        }

        private static Snippet ApplyBindings(Poco poco)
        {
            var bindings = new List<string>
            {
                $"var meta = model.Add(typeof({poco.Qualification.Moniker}), false);",
                string.Empty,
                "meta.UseConstructor = false;",
                string.Empty,
            };

            int index = 4;

            foreach (Attribute property in poco.Attributes)
            {
                bindings.Add($"meta.Add({index++}, \"{property.Name}\");");
            }

            bindings.Add(string.Empty);
            bindings.Add("return model;");

            return bindings.ToSnippet(Configuration.Options);
        }

        private static Type CreateBinder(Poco poco, Snippet bindings)
        {
            Name name = GetName(poco);

            if (poco.Characteristics.IsStruct)
            {
                return Struct.Undefined.WithBinder(bindings, poco.Characteristics, name);
            }

            if (poco.Characteristics.IsRecord)
            {
                return Record.Undefined.WithBinder(bindings, name);
            }

            return Class.Undefined.WithBinder(bindings, name);
        }

        private static Definition Define(Type declaration)
        {
            if (declaration is Record record)
            {
                return Builder.New<Definition>().For<Record>(_ => record);
            }

            if (declaration is Struct @struct)
            {
                return Builder.New<Definition>().For<Struct>(_ => @struct);
            }

            return Builder.New<Definition>().For<Class>(_ => (Class)declaration);
        }

        private static Name GetName(Poco poco)
        {
            string moniker = poco.Qualification.Moniker.ToString();

            return moniker.Substring(moniker.LastIndexOf('.') + 1);
        }

        private static string NormalizeRecordStructDeclarations(string content)
        {
            // MooVC renders mutable record structs with the record keyword before the partial modifier.
            return Regex.Replace(
                content,
                @"^(?<Indentation>[ \t]*)record[ \t]+partial[ \t]+struct(?=[ \t])",
                "${Indentation}partial record struct",
                RegexOptions.Multiline,
                TimeSpan.FromSeconds(1));
        }

        private static Type WrapInContainingType(Type declaration, Poco containingType)
        {
            Name name = GetName(containingType);

            if (containingType.Characteristics.IsStruct)
            {
                return Struct.Undefined
                    .Containing(declaration)
                    .Named(name)
                    .WithBehavior(BinderStructExtensions.GetBehavior(containingType.Characteristics))
                    .WithScope(Scopes.Unspecified);
            }

            if (containingType.Characteristics.IsRecord)
            {
                return Record.Undefined
                    .Containing(declaration)
                    .Named(name)
                    .WithExtensibility(Modifiers.Implicit)
                    .WithScope(Scopes.Unspecified);
            }

            return Class.Undefined
                .Containing(declaration)
                .Named(name)
                .WithExtensibility(Modifiers.Implicit)
                .WithScope(Scopes.Unspecified);
        }
    }
}