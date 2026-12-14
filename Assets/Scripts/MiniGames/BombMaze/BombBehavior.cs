using UnityEngine;

public class BombBehavior : MonoBehaviour
{
    [SerializeField] private GameObject ExplosionParticleGameObject;
    [SerializeField] private float explosionTimerMin = 30f;
    [SerializeField] private float explosionTimerMax = 50f;
    [SerializeField] private Vector3 carryOffset = new(0f, 1.2f, 0f);

    public float GetRandomExplosionDelay()
    {
        return Random.Range(explosionTimerMin, explosionTimerMax);
    }

    public void AttachTo(Transform carrier)
    {
        transform.SetParent(carrier, false);
        transform.localPosition = carryOffset;
        transform.localRotation = Quaternion.identity;
    }

    public void Explode()
    {
        if (ExplosionParticleGameObject == null)
        {
            Debug.LogError("BombBehavior: Explosion particle prefab is missing.");
        }
        else
        {
            Instantiate(ExplosionParticleGameObject, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }
}
