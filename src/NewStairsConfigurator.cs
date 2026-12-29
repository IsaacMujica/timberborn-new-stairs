using Bindito.Core;
using Timberborn.BlockSystem;
using Timberborn.GameDistricts;
using Timberborn.Navigation;
using Timberborn.TemplateInstantiation;

namespace NewStairs
{
    [Context("Game")]
    public sealed class NewStairsConfigurator : Configurator
    {
        protected override void Configure()
        {
            Bind<StairsMap>().AsSingleton();
            Bind<StairsFinder>().AsSingleton();
            Bind<PathRefresher>().AsSingleton();
            Bind<FloorModels.Factory>().AsSingleton();
            Bind<RailingRefresher>().AsSingleton();
            Bind<StackStairs>().AsTransient();
            Bind<OpenToStairs>().AsTransient();
            Bind<EdgeRailing>().AsTransient();
            Bind<RoadLine>().AsTransient();
            Bind<TrunkDecoration>().AsTransient();
            MultiBind<IPathTransformer>().To<StackStairsPath>().AsSingleton();
            MultiBind<IBlockObjectValidator>().To<OnlyStairsOnTop>().AsSingleton();
            MultiBind<TemplateModule>().ToProvider<Templates>().AsSingleton();
        }

        private sealed class Templates : IProvider<TemplateModule>
        {
            public TemplateModule Get()
            {
                var builder = new TemplateModule.Builder();
                builder.AddDecorator<StackStairsSpec, StackStairs>();
                builder.AddDecorator<PlaceableBlockObjectSpec, TrunkDecoration>();
                builder.AddDecorator<EdgeRailingSpec, EdgeRailing>();
                builder.AddDecorator<DistrictCenter, RoadLine>();
                builder.AddDecorator<NewStairsOpenPathSpec, OpenToStairs>();
                return builder.Build();
            }
        }
    }
}
