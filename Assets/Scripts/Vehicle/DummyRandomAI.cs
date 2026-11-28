using UnityEngine;


public class DummyRandomAI : MonoBehaviour, IRacingAIModel
{
    public int StateSize => 11;

    public (MoveAction move, SkillAction skill) Predict(float[] state, bool isTraining)
    {
        return (MoveAction.StraightThrottle, SkillAction.None);
    }

    public void StepFeedback(
        float[] state,
        MoveAction move, SkillAction skill,
        float reward, float[] nextState, bool done)
    {
    }

    public void LoadWeights(string jsonContent)
    {
    }

    public string ExportWeights()
    {
        return string.Empty;
    }

    public void ResetRandomWeights()
    {
    }
}
