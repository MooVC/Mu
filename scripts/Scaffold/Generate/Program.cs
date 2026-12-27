using Microsoft.Extensions.DependencyInjection;
using MooVC.Syntax.CSharp;
using Mu.Modelling;
using Mu.Modelling.Components;
using GeneratedFile = MooVC.Modelling.File;

const string PropertyName = "DisplayName";

Model model = Model.Undefined
    .For("Acme")
    .Named("Bank")
    .Defines(area => area
        .Named("Customers")
        .ResponsibleFor(unit => unit
            .Named("Account")
            .Owns(owner => owner
                .Named("Owner")
                .AttributedWith((Name: "FirstName", Type: typeof(string)))
                .AttributedWith(name => name.Named("MiddleName").OfType(typeof(string), type => type.IsNullable(true))))
            .AttributedWith((Name: PropertyName, Type: typeof(string)))
            .Featuring(feature => feature
                .Named("Open")
                .IsMutational(mutation => mutation.IsCreational().Raises("Opened"))
                .Using((Name: PropertyName, Type: typeof(string))))
            .Featuring(feature => feature
                .Named("Rename")
                .IsMutational(mutation => mutation.IsTransitional().Raises("Renamed"))
                .Using((Name: PropertyName, Type: typeof(string))))));

var services = new ServiceCollection();
_ = services.AddMuComponents();
using ServiceProvider provider = services.BuildServiceProvider();
IModelNavigator navigator = provider.GetRequiredService<IModelNavigator>();

await foreach (GeneratedFile file in navigator.Navigate<GeneratedFile>(model, CancellationToken.None))
{
    string path = Path.Combine(args[0], file.FullPath);
    _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    await File.WriteAllTextAsync(path, file.Content);
}