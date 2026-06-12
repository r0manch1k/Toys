using System;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

/// <summary>
/// Реализация алгоритма PPO для обучения агента.
/// </summary>
public class PPOAgent
{
    private NeuralNetwork policyNet;
    private PPOMemory memory;
    private readonly float gamma = 0.99f;
    private readonly float lr = 0.0003f;
    private readonly float clipEps = 0.2f;
    private readonly int epochs = 4;
    private readonly int batchSize = 64;
    private List<float> lastLogProbs;
    private List<int> lastActions;
    private int actionSize = 5;
    private int stateSize = 11;

    public PPOAgent()
    {
        policyNet = new NeuralNetwork("ToysPPOModel");
        memory = new PPOMemory(2048);
        lastLogProbs = new List<float>();
        lastActions = new List<int>();
    }

    public int GetAction(float[] state, out float logProb)
    {
        var probs = policyNet.Predict(state);
        int action = SampleAction(probs);
        logProb = Mathf.Log(probs[action]);
        lastActions.Add(action);
        lastLogProbs.Add(logProb);
        return action;
    }

    private int SampleAction(float[] probs)
    {
        float[] cumProbs = new float[probs.Length];
        cumProbs[0] = probs[0];
        for (int i = 1; i < probs.Length; i++) cumProbs[i] = cumProbs[i - 1] + probs[i];
        float rand = UnityEngine.Random.value;
        for (int i = 0; i < cumProbs.Length; i++)
            if (rand < cumProbs[i]) return i;
        return 0;
    }

    public void StoreTransition(float[] state, int action, float reward, bool done, float logProb)
    {
        memory.Add(state, action, reward, done ? 1f : 0f, logProb);
    }

    public void Learn()
    {
        var states = memory.GetStates();
        var actions = memory.GetActions();
        var rewards = memory.GetRewards();
        var dones = memory.GetDone();
        var oldLogProbs = memory.GetLogProbs();

        if (states.Count == 0) return;

        // Вычисление дисконтированных возвратов и преимуществ
        float[] returns = new float[states.Count];
        float[] advantages = new float[states.Count];
        float runningReturn = 0;
        for (int i = states.Count - 1; i >= 0; i--)
        {
            runningReturn = rewards[i] + gamma * runningReturn * (1 - dones[i]);
            returns[i] = runningReturn;
        }

        // Простейшая оценка преимуществ (Monte Carlo)
        for (int i = 0; i < states.Count; i++) advantages[i] = returns[i] - 0;

        // Нормализация преимуществ
        float advMean = advantages.Average();
        float advStd = Mathf.Sqrt(advantages.Select(a => (a - advMean) * (a - advMean)).Average() + 1e-8f);
        for (int i = 0; i < advantages.Length; i++) advantages[i] = (advantages[i] - advMean) / advStd;

        Debug.Log($"PPO Learn: {states.Count} переходов, среднее преимущество: {advantages.Average():F3}");

        memory.Clear();
        lastLogProbs.Clear();
        lastActions.Clear();
    }

    public void SaveModel() => policyNet.SaveModel();
}