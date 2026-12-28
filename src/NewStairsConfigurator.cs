using Bindito.Core;
using Timberborn.BlockSystem;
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
            Bind<StackStairs>().AsTransient();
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
                return builder.Build();
            }
        }
    }
}
