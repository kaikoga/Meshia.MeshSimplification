#nullable enable
using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Pool;

namespace Meshia.MeshSimplification.Ndmf.Editor
{
    public static class NdmfPluginCore
    {
        public static void Run(GameObject avatarRootObject, UnityEngine.Object? assetContainer)
        {

            var meshiaMeshSimplifiers = avatarRootObject.GetComponentsInChildren<MeshiaMeshSimplifier>(true);
#if ENABLE_MODULAR_AVATAR || ENABLE_ABLET
                    
            var meshiaCascadingMeshSimplifiers = avatarRootObject.GetComponentsInChildren<MeshiaCascadingAvatarMeshSimplifier>(true);
#endif

            using (ListPool<(Mesh Mesh, MeshSimplificationTarget Target, MeshSimplifierOptions Options, BitArray? preserveBorderEdgesBoneIndices, Mesh Destination)>.Get(out var parameters))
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

                        var preserveBorderEdgesBoneIndices = MeshiaCascadingAvatarMeshSimplifier.GetPreserveBorderEdgesBoneIndices(avatarRootObject, meshiaCascadingMeshSimplifier, entry);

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
                            if (assetContainer) AssetDatabase.AddObjectToAsset(simplifiedMesh, assetContainer);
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
                            if (assetContainer) AssetDatabase.AddObjectToAsset(simplifiedMesh, assetContainer);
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
        }
    }
}