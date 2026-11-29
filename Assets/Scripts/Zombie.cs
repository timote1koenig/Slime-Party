using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class Zombie : MonoBehaviour
{
    private const float NavMeshSampleRadius = 2f;
    private const float NavMeshRetryInterval = 0.25f;

    [Header("Targets")]
    [Tooltip("Leave empty to automatically use every object tagged with the tag below.")]
    public List<Transform> targets = new();
    [SerializeField] private string targetTag = "Player";

    [Header("Behaviour")]
    [SerializeField] private float repathInterval = 0.25f;
    [Tooltip("true = closest by walking distance (best for mazes), false = closest in a straight line (cheaper).")]
    [SerializeField] private bool useWalkingDistance = true;

    [Header("Attack")]
    [SerializeField] private float attackRange = 1.5f;
    [Tooltip("Offset of the attack sphere center from the zombie's pivot.")]
    [SerializeField] private Vector3 attackCenterOffset = new(0f, 0.5f, 0f);
    [SerializeField] private float attackCooldown = 1f;
    [Tooltip("Zombie spawned in place of an attacked target.")]
    [SerializeField] private Zombie zombiePrefab;

    private NavMeshAgent agent;
    private NavMeshPath path;
    private float nextAttackTime;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        path = new NavMeshPath();
    }

    private IEnumerator Start()
    {
        agent.stoppingDistance = attackRange;

        yield return WaitUntilOnNavMesh();

        var wait = new WaitForSeconds(repathInterval);

        while (true)
        {
            ChaseClosestTarget();
            yield return wait;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + attackCenterOffset, attackRange);
    }

    private IEnumerator WaitUntilOnNavMesh()
    {
        var wait = new WaitForSeconds(NavMeshRetryInterval);

        while (!agent.isOnNavMesh)
        {
            if (TryGetNavMeshPosition(transform.position, out Vector3 position))
                agent.Warp(position);

            yield return wait;
        }
    }

    private void ChaseClosestTarget()
    {
        Transform target = GetClosestTarget();

        if (target == null)
            return;

        agent.SetDestination(target.position);

        if (Time.time >= nextAttackTime && IsInAttackRange(target.position))
            Attack(target);
    }

    private bool IsInAttackRange(Vector3 position)
    {
        Vector3 offset = position - transform.position;
        offset.y = 0f;

        return offset.sqrMagnitude <= attackRange * attackRange;
    }

    private void Attack(Transform target)
    {
        nextAttackTime = Time.time + attackCooldown;

        Debug.Log($"Zombie hit {target.name}", this);

        Infect(target);
    }

    private void Infect(Transform target)
    {
        if (zombiePrefab == null)
        {
            Debug.LogError("Zombie: no zombie prefab assigned.", this);
            return;
        }

        Vector3 spawnPosition = target.position;

        if (TryGetNavMeshPosition(target.position, out Vector3 navMeshPosition))
            spawnPosition = navMeshPosition;

        Quaternion spawnRotation = Quaternion.Euler(0f, target.eulerAngles.y, 0f);

        targets.Remove(target);
        target.gameObject.SetActive(false);
        Destroy(target.gameObject);

        Instantiate(zombiePrefab, spawnPosition, spawnRotation);
    }

    private Transform GetClosestTarget()
    {
        RefreshTargets();

        if (targets.Count == 0)
        {
            Debug.LogWarning($"Zombie: no targets found. Is the player tagged '{targetTag}'?", this);
            return null;
        }

        if (useWalkingDistance)
        {
            Transform reachable = FindClosest(PathLength);

            if (reachable != null)
                return reachable;

            Debug.LogWarning("Zombie: no walkable path to any target, using straight-line distance.", this);
        }

        return FindClosest(StraightLineDistance);
    }

    private void RefreshTargets()
    {
        targets.RemoveAll(target => target == null || !target.gameObject.activeInHierarchy);

        if (targets.Count > 0 || string.IsNullOrEmpty(targetTag))
            return;

        foreach (GameObject taggedObject in GameObject.FindGameObjectsWithTag(targetTag))
            targets.Add(taggedObject.transform);
    }

    private Transform FindClosest(Func<Vector3, float> getDistance)
    {
        Transform closest = null;
        float closestDistance = float.MaxValue;

        foreach (Transform target in targets)
        {
            float distance = getDistance(target.position);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = target;
            }
        }

        return closest;
    }

    private float StraightLineDistance(Vector3 destination)
    {
        return Vector3.Distance(transform.position, destination);
    }

    private float PathLength(Vector3 destination)
    {
        if (TryGetNavMeshPosition(destination, out Vector3 navMeshPosition))
            destination = navMeshPosition;

        if (!agent.CalculatePath(destination, path) || path.status == NavMeshPathStatus.PathInvalid)
            return float.MaxValue;

        Vector3[] corners = path.corners;
        float length = 0f;

        for (int i = 1; i < corners.Length; i++)
            length += Vector3.Distance(corners[i - 1], corners[i]);

        return length;
    }

    private static bool TryGetNavMeshPosition(Vector3 source, out Vector3 position)
    {
        bool found = NavMesh.SamplePosition(source, out NavMeshHit hit, NavMeshSampleRadius, NavMesh.AllAreas);
        position = hit.position;

        return found;
    }
}