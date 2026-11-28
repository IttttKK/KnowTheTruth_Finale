// หลุดระยะมองเห็นแล้วเดินกลับไปจุดเกิด (spawn position) แทนการ patrol
// อยากเปลี่ยนเป็น patrol ทีหลังก็แค่เขียน PatrolState ใหม่แล้วสลับใช้แทนตัวนี้ได้เลย โดยไม่กระทบ state อื่น
public class ReturnState : EnemyState
{
    public ReturnState(Enemy enemy) : base(enemy) { }

    public override void Enter()
    {
        enemy.Agent.isStopped = false;
        enemy.SetMovementState(1);
        enemy.Agent.SetDestination(enemy.SpawnPosition);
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
            enemy.TransitionTo(new IdleState(enemy));
        }
    }
}