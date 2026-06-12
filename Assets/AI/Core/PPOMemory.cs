using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Хранит опыт агента для обучения PPO.
/// </summary>
public class PPOMemory
{
    private List<float[]> states;
    private List<int> actions;
    private List<float> rewards;
    private List<float> done;
    private List<float> logProbs;
    private int currentIdx = 0;
    private readonly int capacity;

    public PPOMemory(int bufferSize)
    {
        capacity = bufferSize;
        states = new List<float[]>(capacity);
        actions = new List<int>(capacity);
        rewards = new List<float>(capacity);
        done = new List<float>(capacity);
        logProbs = new List<float>(capacity);
    }

    public void Add(float[] state, int action, float reward, float doneFlag, float logProb)
    {
        if (states.Count < capacity)
        {
            states.Add(state);
            actions.Add(action);
            rewards.Add(reward);
            done.Add(doneFlag);
            logProbs.Add(logProb);
        }
        else
        {
            states[currentIdx] = state;
            actions[currentIdx] = action;
            rewards[currentIdx] = reward;
            done[currentIdx] = doneFlag;
            logProbs[currentIdx] = logProb;
        }
        currentIdx = (currentIdx + 1) % capacity;
    }

    public List<float[]> GetStates() => states;
    public List<int> GetActions() => actions;
    public List<float> GetRewards() => rewards;
    public List<float> GetDone() => done;
    public List<float> GetLogProbs() => logProbs;

    public void Clear()
    {
        states.Clear();
        actions.Clear();
        rewards.Clear();
        done.Clear();
        logProbs.Clear();
        currentIdx = 0;
    }
}
