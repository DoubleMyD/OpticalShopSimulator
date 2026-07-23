using System;
using System.Collections.Generic;
using Blocks.Gameplay.Core;
using UnityEngine;

public class ReputationManager
{
    public int CurrentLevel { get; private set; } = 1;
    public float CurrentXP { get; private set; }
    public event Action<int> OnLevelUp;

    /// <summary>Emitted on every XP change and level load. Payload: currentLevel, currentXP, xpToNextLevel.</summary>
    public event Action<RepData> OnRepChanged;

    private SReputationTable _table;
    private HashSet<UnlockType> _unlockedFeatures = new HashSet<UnlockType>();

    public void Initialize(SReputationTable table)
    {
        _table = table;
        CurrentLevel = 1;
        CurrentXP = 0f;

        OnRepChanged?.Invoke(GetRepData());
    }

    public void AddXP(float amount)
    {
        CurrentXP += amount;

        for (int i = 0; i < _table.levels.Length; i++)
        {
            var level = _table.levels[i];
            if (CurrentXP >= level.xpRequired && level.level == CurrentLevel + 1)
            {
                CurrentLevel = level.level;
                OnLevelUp?.Invoke(level.level);

                for (int u = 0; u < level.unlocks.Count; u++)
                    _unlockedFeatures.Add(level.unlocks[u]);
            }
            else if (CurrentXP < level.xpRequired)
            {
                break; // levels are ordered by XP requirement — no more can be reached
            }
        }

        OnRepChanged?.Invoke(GetRepData());
    }

    private RepData GetRepData()
    {
        float xpToNextLevel = GetXPForNextLevel();
        float progress = xpToNextLevel <= 0f ? 1f : Mathf.InverseLerp(0f, xpToNextLevel, CurrentXP);
        return new RepData(CurrentLevel, CurrentXP, xpToNextLevel, progress);
    }

    public void LoadXP(float xp)
    {
        CurrentXP = xp;

        for (int i = _table.levels.Length - 1; i >= 0; i--)
        {
            if (CurrentXP >= _table.levels[i].xpRequired)
            {
                CurrentLevel = _table.levels[i].level;
                break;
            }
        }

        // Must rebuild unlocked set after loading — XP alone doesn't track what's unlocked
        _unlockedFeatures.Clear();
        for (int i = 0; i < _table.levels.Length; i++)
        {
            if (_table.levels[i].level <= CurrentLevel)
            {
                foreach (var unlock in _table.levels[i].unlocks)
                    _unlockedFeatures.Add(unlock);
            }
        }

        OnRepChanged?.Invoke(GetRepData());
    }

    public bool IsUnlocked(UnlockType type) => _unlockedFeatures.Contains(type);

    public float GetXPForNextLevel()
    {
        int maxLevelIndex = _table.levels.Length - 1;
        if (CurrentLevel >= _table.levels[maxLevelIndex].level)
            return 0f;

        for (int i = 0; i < _table.levels.Length; i++)
            if (_table.levels[i].level == CurrentLevel + 1)
                return _table.levels[i].xpRequired - CurrentXP;

        return 0f;
    }

    public float GetProgressToNextLevel()
    {
        float needed = GetXPForNextLevel();
        if (needed <= 0f) return 1f;

        for (int i = 0; i < _table.levels.Length; i++)
        {
            var level = _table.levels[i];
            if (level.level == CurrentLevel + 1)
                return Mathf.InverseLerp(level.xpRequired - needed, level.xpRequired, CurrentXP);
        }

        return 0f;
    }

    public int GetMaxLevel() => _table.levels[_table.levels.Length - 1].level;

    public SReputationTable Table => _table;
}
