using UnityEngine;

public class BlockImpact : MonoBehaviour
{
    public AudioClip[] hitSounds;       // 랜덤으로 하나씩 재생
    public GameObject dustPrefab;
    public float minImpactSpeed = 2f;   // 이보다 약하면 무시 (살짝 닿는 건 조용히)
    public float maxImpactSpeed = 10f;  // 이 속도에서 최대 볼륨
    public float cooldown = 0.15f;      // 소리가 너무 연속으로 나지 않게

    float lastTime = -1f;

    void OnCollisionEnter(Collision collision)
    {
        float speed = collision.relativeVelocity.magnitude;
        if (speed < minImpactSpeed) return;
        if (Time.time - lastTime < cooldown) return;
        lastTime = Time.time;

        Vector3 point = collision.GetContact(0).point;
        float strength = Mathf.InverseLerp(minImpactSpeed, maxImpactSpeed, speed);

        if (hitSounds != null && hitSounds.Length > 0)
        {
            AudioClip clip = hitSounds[Random.Range(0, hitSounds.Length)];
            AudioSource.PlayClipAtPoint(clip, point, Mathf.Lerp(0.3f, 1f, strength));
        }

        if (dustPrefab != null)
        {
            Instantiate(dustPrefab, point, Quaternion.identity);
        }
    }
}