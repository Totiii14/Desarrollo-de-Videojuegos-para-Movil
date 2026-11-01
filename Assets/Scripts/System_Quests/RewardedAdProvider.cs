using System;
using UnityEngine;

public abstract class RewardedAdProvider : MonoBehaviour
{
    public abstract bool IsReady { get; }

    protected abstract void ShowInternal(Action<bool> onFinished);

    public void Show(Action<bool> onFinished)
    {
        ShowInternal(success =>
        {
            if (success) 
                QuestEvents.Report(QuestEventType.WatchAd);
            onFinished?.Invoke(success);
        });
    }
}
