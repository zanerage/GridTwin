using System.Collections.Generic;
using UnityEngine;

namespace GridTwin.Runtime.View
{
    public static class PartBuilder
    {
        #region State

        private static readonly Dictionary<PrimitiveType, Mesh> MeshCache = new Dictionary<PrimitiveType, Mesh>();

        #endregion

        #region Public API

        public static Renderer Box(string name, Transform parent, Vector3 localCenter, Vector3 size, Material material)
        {
            return Create(name, PrimitiveType.Cube, parent, localCenter, Quaternion.identity, size, material);
        }

        public static Renderer Cylinder(string name, Transform parent, Vector3 localBottom, float radius, float height, Material material)
        {
            var center = localBottom + Vector3.up * (height * 0.5f);
            return Create(name, PrimitiveType.Cylinder, parent, center, Quaternion.identity, new Vector3(radius * 2f, height * 0.5f, radius * 2f), material);
        }

        public static Renderer Sphere(string name, Transform parent, Vector3 localCenter, float radius, Material material)
        {
            return Create(name, PrimitiveType.Sphere, parent, localCenter, Quaternion.identity, Vector3.one * radius * 2f, material);
        }

        public static Renderer Beam(string name, Transform parent, Vector3 localFrom, Vector3 localTo, float thickness, Material material)
        {
            var direction = localTo - localFrom;
            var length = direction.magnitude;
            var rotation = length > 0.0001f ? Quaternion.LookRotation(direction.normalized, Mathf.Abs(direction.normalized.y) > 0.99f ? Vector3.forward : Vector3.up) : Quaternion.identity;
            return Create(name, PrimitiveType.Cube, parent, (localFrom + localTo) * 0.5f, rotation, new Vector3(thickness, thickness, length), material);
        }

        public static Transform Pivot(string name, Transform parent, Vector3 localPosition)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPosition;
            return pivot;
        }

        public static Bounds LocalBounds(Transform root)
        {
            var renderers = root.GetComponentsInChildren<MeshFilter>();
            var hasBounds = false;
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            var toLocal = root.worldToLocalMatrix;

            foreach (var filter in renderers)
            {
                if (filter.sharedMesh == null)
                    continue;

                var meshBounds = filter.sharedMesh.bounds;
                var matrix = toLocal * filter.transform.localToWorldMatrix;
                for (var corner = 0; corner < 8; corner++)
                {
                    var point = meshBounds.center + Vector3.Scale(meshBounds.extents, new Vector3(
                        (corner & 1) == 0 ? -1f : 1f,
                        (corner & 2) == 0 ? -1f : 1f,
                        (corner & 4) == 0 ? -1f : 1f));
                    var local = matrix.MultiplyPoint3x4(point);
                    if (!hasBounds)
                    {
                        bounds = new Bounds(local, Vector3.zero);
                        hasBounds = true;
                    }
                    else
                    {
                        bounds.Encapsulate(local);
                    }
                }
            }

            return bounds;
        }

        public static BoxCollider FitCollider(GameObject root, float padding)
        {
            var bounds = LocalBounds(root.transform);
            var collider = root.GetComponent<BoxCollider>();
            if (collider == null)
                collider = root.AddComponent<BoxCollider>();

            collider.center = bounds.center;
            collider.size = bounds.size + Vector3.one * padding;
            return collider;
        }

        #endregion

        #region Private Methods

        private static Renderer Create(string name, PrimitiveType type, Transform parent, Vector3 localPosition, Quaternion localRotation, Vector3 localScale, Material material)
        {
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = localRotation;
            part.transform.localScale = localScale;

            part.AddComponent<MeshFilter>().sharedMesh = GetMesh(type);
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static Mesh GetMesh(PrimitiveType type)
        {
            if (MeshCache.TryGetValue(type, out var mesh) && mesh != null)
                return mesh;

            var temporary = GameObject.CreatePrimitive(type);
            temporary.SetActive(false);
            mesh = temporary.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying)
                Object.Destroy(temporary);
            else
                Object.DestroyImmediate(temporary);

            MeshCache[type] = mesh;
            return mesh;
        }

        #endregion
    }
}
