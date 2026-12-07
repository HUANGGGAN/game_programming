using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "TutorialData", menuName = "Game/Tutorial Progress")]
public class TutorialSO : ScriptableObject
{
    [SerializeField] private List<string> readTutorials = new List<string>();
    [SerializeField] private List<int> finishedStages = new List<int>();
    public bool HasFinishedStage(int id) => id > 0 && finishedStages.Contains(id);
    public void FinishStage(int id)
    {
        if (id > 0 && !finishedStages.Contains(id)) finishedStages.Add(id);
    }
    public void ResetStages() => finishedStages.Clear();
    [SerializeField] private List<int> enabledDialogs = new List<int>();
    [SerializeField] private List<int> readDialogs = new List<int>();
    public void EnableDialog(int id) { if (id > 0 && !enabledDialogs.Contains(id)) enabledDialogs.Add(id); }
    public bool IsDialogPending(int id) => id > 0 && enabledDialogs.Contains(id) && !readDialogs.Contains(id);
    public void MarkDialogRead(int id) { if (id > 0 && !readDialogs.Contains(id)) readDialogs.Add(id); }
    public bool tutorialsSkipped;
    public bool HasRead(string id) => readTutorials.Contains(id);
    public void MarkRead(string id)
    {
        if (!string.IsNullOrWhiteSpace(id) && !readTutorials.Contains(id)) readTutorials.Add(id);
    }
    public void ResetProgress()
    {
        enabledDialogs.Clear();
        readDialogs.Clear();
        readTutorials.Clear();
        ResetStages();
        tutorialsSkipped = false;
    }
}
