using UnityEngine;

public class SlimeFollowCamera : MonoBehaviour
{
    public SlimeSlingshot slime;      // can stay empty: SlimeBody sets it when my slime spawns
    public float distance = 4f;
    public float height = 1.5f;
    public float followSmooth = 5f;

    Rigidbody slimeRb;
    Vector3 flyDir = Vector3.forward;
    Vector3 basePos;   // 흔들림 빼고 원래 카메라 위치

    static float shakeTime;
    static float shakeAmount;

    // 어디서든 CameraShake 부르기: SlimeFollowCamera.Shake(세기, 시간);
    public static void Shake(float amount, float duration)
    {
        shakeAmount = Mathf.Max(shakeAmount, amount);
        shakeTime = Mathf.Max(shakeTime, duration);
    }

    /// <summary>Called when my slime is spawned by the MiniGameManager.</summary>
    public void SetTarget(SlimeSlingshot newSlime)
    {
        slime = newSlime;
        slimeRb = slime != null ? slime.GetComponent<Rigidbody>() : null;

        if (slime != null)
        {
            Vector3 f = slime.transform.forward;
            f.y = 0f;
            flyDir = f.normalized;

            // Start right behind the slime instead of flying over from the old position.
            basePos = slime.transform.position - flyDir * distance + Vector3.up * height;
            transform.position = basePos;
        }
    }

    void Start()
    {
        basePos = transform.position;
        if (slime != null) SetTarget(slime);
    }

    void LateUpdate()
    {
        if (slime == null || slimeRb == null) return;
        Vector3 target = slime.transform.position;

        if (slime.CurrentState == SlimeSlingshot.State.Flying || slime.CurrentState == SlimeSlingshot.State.Done)
        {
            Vector3 v = slimeRb.linearVelocity;
            v.y = 0f;
            if (v.sqrMagnitude > 0.5f) flyDir = v.normalized;
        }
        else
        {
            Vector3 f = slime.transform.forward;
            f.y = 0f;
            flyDir = f.normalized;
        }

        Vector3 desired = target - flyDir * distance + Vector3.up * height;
        basePos = Vector3.Lerp(basePos, desired, followSmooth * Time.deltaTime);
        transform.position = basePos;
        transform.LookAt(target + flyDir * 3f + Vector3.up * 0.5f);

        // 흔들림
        if (shakeTime > 0f)
        {
            shakeTime -= Time.unscaledDeltaTime;
            transform.position += Random.insideUnitSphere * shakeAmount;
            if (shakeTime <= 0f) shakeAmount = 0f;
        }
    }
}