using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;

namespace Gutrot.EditorTools
{
    /// <summary>URP always pulls in its big default shaders. Nothing in the game uses them, and they took minutes per build.</summary>
    sealed class DropUnusedShaders : IPreprocessShaders
    {
        static readonly HashSet<string> Unused = new HashSet<string>
        {
            "Universal Render Pipeline/Lit", "Universal Render Pipeline/Simple Lit", "Universal Render Pipeline/Complex Lit",
            "Universal Render Pipeline/Baked Lit", "Universal Render Pipeline/Terrain/Lit"
        };

        public int callbackOrder => 0;
        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (Unused.Contains(shader.name)) data.Clear();
        }
    }
}
