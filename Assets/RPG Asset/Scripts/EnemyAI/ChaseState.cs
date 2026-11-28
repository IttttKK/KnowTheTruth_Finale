public class ChaseState : EnemyState
{
    // คำนวณ path ใหม่ทุก 0.2 วินาทีแทนทุกเฟรม ลดภาระเมื่อมี Enemy หลายตัว
    private const float RepathInterval = 0.2f;
    private float repathTimer;

    public ChaseState(Enemy enemy) : base(enemy) { }

    public override void Enter()
    {
        enemy.Agent.isStopped = false;
        enemy.SetMovementState(1);
        repathTimer = 0f;
        UpdateDestination();
    }

    public override void Tick(float deltaTime)
    {
        // เลิกไล่เมื่อเกินระยะ "เลิกไล่" (ใหญ่กว่าระยะเริ่มไล่) หรือ Player ตาย/เกมจบ
        if (enemy.HasLostPlayer())
        {
            // ให้ Enemy เลือกเองว่าจะกลับไปยืนเฉยๆ หรือไป patrol ต่อ (ตั้งค่าได้ทีละตัวใน Inspector)
            enemy.TransitionTo(enemy.CreateLostSightState());
            return;
        }

        if (enemy.DistanceToPlayer() <= enemy.AttackRange)
        {
            enemy.TransitionTo(new AttackState(enemy));
            return;
        }

        repathTimer += deltaTime;
        if (repathTimer >= RepathInterval)
        {
            repathTimer = 0f;
            UpdateDestination();
        }
    }

    private void UpdateDestination()
    {
        if (enemy.Player != null)
        {
            enemy.Agent.SetDestination(enemy.Player.transform.position);
        }
    }
}