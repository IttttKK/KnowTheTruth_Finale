using UnityEngine;

// เดินวนตาม enemy.PatrolPoints ไปเรื่อยๆ จนกว่าจะเจอ Player เข้าระยะมองเห็น
public class PatrolState : EnemyState
{
    private int currentPointIndex;

    public PatrolState(Enemy enemy) : base(enemy) { }

    public override void Enter()
    {
        if (!enemy.HasPatrolPoints)
        {
            // ไม่ได้ตั้งจุด patrol ไว้ กันพังด้วยการกลับไปยืนเฉยๆ ที่จุดเกิดแทน
            Debug.LogWarning($"{enemy.name} is set to Patrol but has no PatrolPoints assigned.");
            enemy.TransitionTo(new ReturnState(enemy));
            return;
        }

        enemy.Agent.isStopped = false;
        enemy.SetMovementState(1);
        currentPointIndex = FindClosestPointIndex();
        enemy.Agent.SetDestination(enemy.PatrolPoints[currentPointIndex].position);
    }

    public override void Tick(float deltaTime)
    {
        if (enemy.CanSeePlayer())
        {
            enemy.TransitionTo(new ChaseState(enemy));
            return;
        }

        if (enemy.HasReachedDestination())
        {
            currentPointIndex = NextValidIndex();
            enemy.Agent.SetDestination(enemy.PatrolPoints[currentPointIndex].position);
        }
    }

    private int FindClosestPointIndex()
    {
        int closestIndex = 0;
        float closestDistance = float.MaxValue;

        for (int i = 0; i < enemy.PatrolPoints.Length; i++)
        {
            if (enemy.PatrolPoints[i] == null) continue; // ข้ามช่องที่ลืมลาก Transform ใส่

            float distance = Vector3.Distance(enemy.transform.position, enemy.PatrolPoints[i].position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestIndex = i;
            }
        }

        return closestIndex;
    }

    // หาจุดถัดไปที่ไม่ใช่ null (Enter() เช็คแล้วว่ามีอย่างน้อย 1 จุด)
    private int NextValidIndex()
    {
        int length = enemy.PatrolPoints.Length;
        for (int step = 1; step <= length; step++)
        {
            int index = (currentPointIndex + step) % length;
            if (enemy.PatrolPoints[index] != null) return index;
        }
        return currentPointIndex;
    }
}