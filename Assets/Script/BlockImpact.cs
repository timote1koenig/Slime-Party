using UnityEngine;
using UnityEngine.Audio;

public class BlockImpact : MonoBehaviour
{
    public AudioClip[] hitSounds;        // 랜덤으로 하나씩 재생
    public GameObject dustPrefab;
    public AudioMixerGroup sfxGroup;     // 효과음 믹서 그룹 (STEP 2에서 연결)

    [Range(0f, 1f)] public float volume = 1f;
    [Range(0f, 1f)] public float spatialBlend = 0.2f; // 0 = 거리 상관없이 크게
    public float minImpactSpeed = 2f;
    public float maxImpactSpeed = 10f;
    public float cooldown = 0.15f;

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
            PlaySound(clip, point, volume * Mathf.Lerp(0.6f, 1f, strength));
        }

        if (dustPrefab != null)
            Instantiate(dustPrefab, point, Quaternion.identity);
    }

    void PlaySound(AudioClip clip, Vector3 pos, float vol)
    {
        GameObject go = new GameObject("HitSound");
        go.transform.position = pos;

        AudioSource src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.volume = vol;
        src.spatialBlend = spatialBlend;
        src.minDistance = 10f;                    // 이 거리까지는 최대 크기
        src.pitch = Random.Range(0.9f, 1.1f);     // 음높이 살짝 랜덤 → 덜 반복적
        src.outputAudioMixerGroup = sfxGroup;
        src.Play();

        Destroy(go, clip.length + 0.2f);
    }
}