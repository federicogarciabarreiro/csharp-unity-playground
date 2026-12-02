// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    internal static class CubeFactoryHelper
    {
        public static GameObject BuildPrimitiveCube(
            string cubeName,
            Transform parent,
            Vector3 groundPosition,
            Vector3 scale,
            Color color,
            MaterialPropertyBlock propBlock)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = cubeName;
            go.transform.SetParent(parent, worldPositionStays: true);
            go.transform.localScale = scale;
            go.transform.position = new Vector3(groundPosition.x, scale.y * 0.5f, groundPosition.z);

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null && propBlock != null)
            {
                rend.GetPropertyBlock(propBlock);
                propBlock.SetColor("_BaseColor", color);
                propBlock.SetColor("_Color", color);
                rend.SetPropertyBlock(propBlock);
            }

            return go;
        }
    }

    public sealed class StandardCubeFactory : ICubeFactory
    {
        private readonly Vector3 _scale = Vector3.one;
        private readonly Color _color = Color.cyan;
        private int _index;

        public string FactoryName => "Estándar";

        public GameObject CreateCube(Transform parent, Vector3 groundPosition, MaterialPropertyBlock propBlock)
        {
            _index++;
            return CubeFactoryHelper.BuildPrimitiveCube(
                $"FactoryStandardCube_{_index}",
                parent,
                groundPosition,
                _scale,
                _color,
                propBlock
            );
        }
    }

    public sealed class TallCubeFactory : ICubeFactory
    {
        private readonly Vector3 _scale = new Vector3(0.85f, 1.8f, 0.85f);
        private readonly Color _color = Color.green;
        private int _index;

        public string FactoryName => "Alto";

        public GameObject CreateCube(Transform parent, Vector3 groundPosition, MaterialPropertyBlock propBlock)
        {
            _index++;
            return CubeFactoryHelper.BuildPrimitiveCube(
                $"FactoryTallCube_{_index}",
                parent,
                groundPosition,
                _scale,
                _color,
                propBlock
            );
        }
    }

    public sealed class WideCubeFactory : ICubeFactory
    {
        private readonly Vector3 _scale = new Vector3(1.75f, 0.65f, 1.75f);
        private readonly Color _color = Color.yellow;
        private int _index;

        public string FactoryName => "Ancho";

        public GameObject CreateCube(Transform parent, Vector3 groundPosition, MaterialPropertyBlock propBlock)
        {
            _index++;
            return CubeFactoryHelper.BuildPrimitiveCube(
                $"FactoryWideCube_{_index}",
                parent,
                groundPosition,
                _scale,
                _color,
                propBlock
            );
        }
    }
}