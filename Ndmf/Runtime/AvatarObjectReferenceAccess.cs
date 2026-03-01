using System;
using System.Diagnostics.CodeAnalysis;
using Ablet.DataObjects;
using nadena.dev.modular_avatar.core;
using UnityEngine;

namespace Meshia.MeshSimplification.Ndmf
{
    public class AvatarObjectReferenceAccess
    {
#if ENABLE_MODULAR_AVATAR
        readonly Func<AvatarObjectReference> GetAor;
#endif
#if ENABLE_ABLET
        readonly Func<SerializedTransformPath> GetStp;
#endif

        public AvatarObjectReferenceAccess(
#if ENABLE_MODULAR_AVATAR
            Func<AvatarObjectReference> getAor,
#else
            bool _getAor,
#endif
#if ENABLE_ABLET
            Func<SerializedTransformPath> getStp
#else
            bool _getStp
#endif
            )
        {
#if ENABLE_MODULAR_AVATAR
            GetAor = getAor;
#endif
#if ENABLE_ABLET
            GetStp = getStp;
#endif
        }

        public void Resolve(Component container)
        {
#if ENABLE_MODULAR_AVATAR
            GetAor().Get(container);
#endif
        }

        [SuppressMessage("ReSharper", "JoinDeclarationAndInitializer")]
        public GameObject Get(Component container)
        {
            GameObject value;
#if ENABLE_MODULAR_AVATAR
            value = GetAor().Get(container);
#endif
#if ENABLE_ABLET
            value ??= GetStp().ResolveNow(container.transform)?.gameObject;
#endif
            return value;
        }

        public string ReferencePath()
        {
#if ENABLE_MODULAR_AVATAR
            return GetAor().referencePath;
#elif ENABLE_ABLET 
            return _getStp().RelativePath;
#else
            return "";
#endif
        }
    }
}