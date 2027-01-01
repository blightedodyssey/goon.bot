using System;
using UnityEngine;

namespace Gutrot
{
    /// <summary>A game nobody is playing makes no sound.</summary>
    static class Quiet
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hush()
        {
            if (Application.isBatchMode || Array.IndexOf(Environment.GetCommandLineArgs(), "-pilot") >= 0) AudioListener.volume = 0f;
        }
    }
}
