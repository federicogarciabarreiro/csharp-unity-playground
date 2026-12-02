// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

namespace CSharpUnityPlayground.DesignPatterns
{
    /// <summary>
    /// Ejemplo concreto de servicio único envuelto con SingletonWrapper.
    /// </summary>
    public class ScoreServiceSingleton : SingletonWrapper<ScoreServiceSingleton>
    {
        public int Score { get; private set; }
        public int BlockedDuplicatesCount { get; private set; }

        protected override void OnDuplicateDetected()
        {
            BlockedDuplicatesCount++;
        }

        public int AddPoints(int amount = 1)
        {
            Score += amount;
            return Score;
        }

        public void ResetScore()
        {
            Score = 0;
        }
    }
}