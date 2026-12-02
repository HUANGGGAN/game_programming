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
    public bool tutorialsSkipped;
    public bool HasRead(string id) => readTutorials.Contains(id);
    public void MarkRead(string id)
    {
        if (!string.IsNullOrWhiteSpace(id) && !readTutorials.Contains(id)) readTutorials.Add(id);
    }
    public void ResetProgress()
    {
        readTutorials.Clear();
        ResetStages();
        tutorialsSkipped = false;
    }
}
