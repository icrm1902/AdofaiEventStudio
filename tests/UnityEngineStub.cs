using System;

namespace UnityEngine
{
    internal static class Random
    {
        private static readonly System.Random Generator = new System.Random(0);

        public static float Range(float minimum, float maximum)
        {
            return minimum + (float)Generator.NextDouble() * (maximum - minimum);
        }
    }
}
