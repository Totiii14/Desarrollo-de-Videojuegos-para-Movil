using UnityEngine;

public class EndlessDifficulty : MonoBehaviour
{
    [Header("Velocidad")]
    [SerializeField] private float initialSpeed = 5f;
    [SerializeField] private float maxSpeed = 12f;
    [Tooltip("Ganancia de velocidad lineal por segundo")]
    [SerializeField] private float acceleration = 0.05f;
    [SerializeField] private AnimationCurve difficultyCurve = AnimationCurve.Linear(0f, 1f, 180f, 1f);

    public float CurrentSpeed { get; private set; }
    public float ElapsedSeconds { get; private set; }
    public float DistanceTraveled { get; private set; }

    bool isRunning;

    public void ResetTracking()
    {
        ElapsedSeconds = 0f;
        DistanceTraveled = 0f;
        CurrentSpeed = initialSpeed;
        isRunning = false;
    }

    public void ResumeTracking()
    {
        isRunning = true;
    }

    public void StopTracking()
    {
        isRunning = false;
    }

    void Update()
    {
        if (!isRunning) return;

        ElapsedSeconds += Time.deltaTime;

        float linearRamp = initialSpeed + acceleration * ElapsedSeconds;
        float curveMultiplier = difficultyCurve.Evaluate(ElapsedSeconds);
        CurrentSpeed = Mathf.Clamp(linearRamp * curveMultiplier, initialSpeed, maxSpeed);

        DistanceTraveled += CurrentSpeed * Time.deltaTime;
    }
}
