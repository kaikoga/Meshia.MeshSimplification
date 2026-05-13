#if ENABLE_ABLET

#nullable enable

using System;
using Ablet.API;
using Ablet.API.V1;
using Ablet.API.V1.Attributes;
using Ablet.API.V1.Building;
using Ablet.API.V1.Extensions.Layer;
using Ablet.Builtin;

namespace Meshia.MeshSimplification.Ndmf.Editor
{
    [AbletLayer]
    class AbletMeshiaMeshSimplifierResolvingLayer : IAbletLayer
    {
        public string Id => "Meshia.MeshSimplification.Resolving";
        public string DisplayName => "Meshia Mesh Simplifier Resolving";
        public void Configure(IDependencyConfigurator config)
        {
            config.AddDependency<PopulatingPhase>();
        }
        public AbletProcedure? ToProcedure(IBuildArgument argument)
        {
            if (!AbletSymbols.PreferAblet) return null;
            return AbletBuildProcedure.Create(context =>
            {
                var meshiaCascadingMeshSimplifiers = context.CurrentRootObject.GetComponentsInChildren<MeshiaCascadingAvatarMeshSimplifier>(true);
                foreach (var cascadingMeshSimplifier in meshiaCascadingMeshSimplifiers)
                {
                    cascadingMeshSimplifier.ResolveReferences();
                }

            });
        }
    }

    [AbletLayer]
    class AbletMeshiaMeshSimplifierLayer : IAbletLayer
    {
        public string Id => "Meshia.MeshSimplification";
        public string DisplayName => "Meshia Mesh Simplifier";
        public void Configure(IDependencyConfigurator config)
        {
            config.AddDependency<ReducingPhase>();
        }
        public AbletProcedure? ToProcedure(IBuildArgument argument) => AbletSymbols.PreferAblet ? new AbletMeshiaMeshSimplifierProcedure() : null;
    }

    [AbletExtension]
    class AbletMeshiaMeshSimplifierPreviewExtension : IInplacePreviewSupportExtension
    {
        public Type ForType => typeof(AbletMeshiaMeshSimplifierLayer);
        public AbletObservableProcedure? ToProcedure(IBuildArgument argument) => AbletSymbols.PreferAblet ? new AbletMeshiaMeshSimplifierProcedure() : null;
    }

    class AbletMeshiaMeshSimplifierProcedure : AbletObservableProcedure
    {
        public override void Observe(IObserveContext context)
        {
            context.RootObject.Observe(rootObject =>
            {
                NdmfPluginCore.Run(rootObject, null);
            });
        }
    }
}

#endif