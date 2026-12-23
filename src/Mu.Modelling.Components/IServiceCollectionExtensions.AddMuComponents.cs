namespace Mu.Modelling.Components;

using Graphify;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MooVC.Modelling;
using AreaGraph = Mu.Modelling.Model.Graph.Areas.Area;
using FeatureGraph = Mu.Modelling.Model.Graph.Areas.Area.Units.Unit.Features.Feature;
using UnitGraph = Mu.Modelling.Model.Graph.Areas.Area.Units.Unit;

public static partial class IServiceCollectionExtensions
{
    /// <summary>
    /// Registers the model navigator and visitors that generate a solution, its projects and their C# sources.
    /// </summary>
    public static IServiceCollection AddMuComponents(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        AddVisitor<Model.Graph.Areas, Solution>();
        AddVisitor<AreaGraph, Domain.Project>();
        AddVisitor<AreaGraph.Components.Component, Domain.Entity>();
        AddVisitor<AreaGraph.Components.Component, Domain.Value>();
        AddVisitor<AreaGraph.Lists.List, Domain.List>();
        AddVisitor<UnitGraph, Domain.Project>();
        AddVisitor<UnitGraph, Domain.Aggregate>();
        AddVisitor<UnitGraph, Domain.Allocator>();
        AddVisitor<UnitGraph.Components.Component, Domain.Entity>();
        AddVisitor<UnitGraph.Components.Component, Domain.Value>();
        AddVisitor<UnitGraph.Identity, Domain.Identity>();
        AddVisitor<UnitGraph.Lists.List, Domain.List>();
        AddVisitor<FeatureGraph, Feature.Project>();
        AddVisitor<FeatureGraph, Feature.Request>();
        AddVisitor<FeatureGraph, Feature.Result>();

        return services.AddModelNavigator();

        void AddVisitor<TNode, TVisitor>()
            where TNode : class, IGraph<Model>
            where TVisitor : class, IModelVisitor<TNode, File>
        {
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IModelVisitor<TNode, File>, TVisitor>());
        }
    }
}