using System;
using System.Collections.Generic;
using UnityEngine;

public static class RunJournal
{
    private const string SaveKey = "GraveStalker.RunJournal";

    [Serializable]
    public sealed class Entry
    {
        public string date;
        public int seconds;
        public long coins;
        public int gravesOpened;
        public int enemiesKilled;
    }

    [Serializable]
    private sealed class History
    {
        public List<Entry> runs = new List<Entry>();
    }

    public static IReadOnlyList<Entry> Read() => Load().runs;

    public static void Reset() => PlayerPrefs.DeleteKey(SaveKey);

    public static void Record(Entry entry)
    {
        History history = Load();
        history.runs.Insert(0, entry);
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(history));
        PlayerPrefs.Save();
    }

    private static History Load()
    {
        string json = PlayerPrefs.GetString(SaveKey);
        if (string.IsNullOrEmpty(json))
            return new History();

        try
        {
            History history = JsonUtility.FromJson<History>(json);
            return history?.runs != null ? history : new History();
        }
        catch (ArgumentException)
        {
            return new History();
        }
    }
}
