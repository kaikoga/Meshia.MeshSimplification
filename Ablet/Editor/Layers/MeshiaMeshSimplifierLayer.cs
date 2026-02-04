using System;
using System.Collections;
using Ablet.API;
using Ablet.API.V1;
using Ablet.API.V1.Attributes;
using Ablet.API.V1.Building;
using Ablet.API.V1.Extensions.Layer;
using Ablet.Builtin;
using Meshia.MeshSimplification.Ndmf;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

namespace Meshia.MeshSimplification.Ablet.Editor.Layers
{
    [AbletLayer]
    class MeshiaMeshSimplifierResolvingLayer : IAbletLayer
    {
        public string Id => "Meshia.MeshSimplification.Resolving";
        public string DisplayName => "Meshia Mesh Simplifier Resolving";
        public void Configure(IDependencyConfigurator config)
        {
            config.AddDependency<PopulatingPhase>();
        }
        public AbletProcedure ToProcedure(IBuildArgument argument)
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
    class MeshiaMeshSimplifierLayer : IAbletLayer
    {
        public string Id => "Meshia.MeshSimplification";
        public string DisplayName => "Meshia Mesh Simplifier";
        public void Configure(IDependencyConfigurator config)
        {
            config.AddDependency<ReducingPhase>();
        }
        public AbletProcedure ToProcedure(IBuildArgument argument) => AbletSymbols.PreferAblet ? new MeshiaMeshSimplifierProcedure() : null;
    }

    [AbletExtension]
    class MeshiaMeshSimplifierPreviewExtension : IInplacePreviewSupportExtension
    {
        public Type ForType => typeof(MeshiaMeshSimplifierLayer);
        public AbletObservableProcedure ToProcedure(IBuildArgument argument) => AbletSymbols.PreferAblet ? new MeshiaMeshSimplifierProcedure() : null;
    }

    class MeshiaMeshSimplifierProcedure : AbletObservableProcedure
    {
        public override void Observe(IObserveContext context)
        {
            context.RootObject.Observe(rootObject =>
            {
                var meshiaMeshSimplifiers = rootObject.GetComponentsInChildren<MeshiaMeshSimplifier>(true);
#if ENABLE_MODULAR_AVATAR || ENABLE_ABLET
                
                var meshiaCascadingMeshSimplifiers = rootObject.GetComponentsInChildren<MeshiaCascadingAvatarMeshSimplifier>(true);
#endif

                using (ListPool<(Mesh Mesh, MeshSimplificationTarget Target, MeshSimplifierOptions Options, BitArray preserveBorderEdgesBoneIndices, Mesh Destination)>.Get(out var parameters))
                {
                    foreach (var meshiaMeshSimplifier in meshiaMeshSimplifiers)
                    {
                        if(meshiaMeshSimplifier.enabled && meshiaMeshSimplifier.TryGetComponent<Renderer>(out var renderer))
                        {
                            var sourceMesh = RendererUtility.GetRequiredMesh(renderer);
                            Mesh simplifiedMesh = new();
                            parameters.Add((sourceMesh, meshiaMeshSimplifier.target, meshiaMeshSimplifier.options, null, simplifiedMesh));
                        }
                    }
#if ENABLE_MODULAR_AVATAR || ENABLE_ABLET

                    foreach (var meshiaCascadingMeshSimplifier in meshiaCascadingMeshSimplifiers)
                    {
                        foreach (var entry in meshiaCascadingMeshSimplifier.Entries)
                        {
                            if (!entry.IsValid(meshiaCascadingMeshSimplifier) || !entry.Enabled) continue;
                            var mesh = RendererUtility.GetRequiredMesh(entry.GetTargetRenderer(meshiaCascadingMeshSimplifier)!);
                            var target = new MeshSimplificationTarget() { Kind = MeshSimplificationTargetKind.AbsoluteTriangleCount, Value = entry.TargetTriangleCount };
                            Mesh simplifiedMesh = new();

                            var preserveBorderEdgesBoneIndices = MeshiaCascadingAvatarMeshSimplifier.GetPreserveBorderEdgesBoneIndices(rootObject, meshiaCascadingMeshSimplifier, entry);

                            parameters.Add((mesh, target, entry.Options, preserveBorderEdgesBoneIndices, simplifiedMesh));
                        }
                    }

#endif

                    MeshSimplifier.SimplifyBatch(parameters);
                    {
                        var i = 0;

                        foreach (var meshiaMeshSimplifier in meshiaMeshSimplifiers)
                        {
                            if(meshiaMeshSimplifier.enabled && meshiaMeshSimplifier.TryGetComponent<Renderer>(out var renderer))
                            {
                                var (mesh, target, options, _, simplifiedMesh) = parameters[i++];
                                // AssetDatabase.AddObjectToAsset(simplifiedMesh, context.AssetContainer);
                                RendererUtility.SetMesh(renderer, simplifiedMesh);
                            }
                        }
                        foreach (var meshiaMeshSimplifier in meshiaMeshSimplifiers)
                        {
                            UnityEngine.Object.DestroyImmediate(meshiaMeshSimplifier);
                        }

#if ENABLE_MODULAR_AVATAR || ENABLE_ABLET

                        foreach (var meshiaCascadingMeshSimplifier in meshiaCascadingMeshSimplifiers)
                        {
                            foreach (var cascadingTarget in meshiaCascadingMeshSimplifier.Entries)
                            {
                                if (!cascadingTarget.IsValid(meshiaCascadingMeshSimplifier) || !cascadingTarget.Enabled) continue;
                                var renderer = cascadingTarget.GetTargetRenderer(meshiaCascadingMeshSimplifier)!;
                                var (mesh, target, options, _, simplifiedMesh) = parameters[i++];
                                // AssetDatabase.AddObjectToAsset(simplifiedMesh, context.AssetContainer);
                                RendererUtility.SetMesh(renderer, simplifiedMesh);

                            }
                        }

                        foreach (var meshiaCascadingMeshSimplifier in meshiaCascadingMeshSimplifiers)
                        {
                            UnityEngine.Object.DestroyImmediate(meshiaCascadingMeshSimplifier);
                        }
#endif
                    }
                }
            });
        }
    }
}
