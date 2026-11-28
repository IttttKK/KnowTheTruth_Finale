public class AttackState : EnemyState
{
    public AttackState(Enemy enemy) : base(enemy) { }

    public override void Enter()
    {
        enemy.Agent.isStopped = true;
        enemy.SetMovementState(0);
        // ตี "ทันที" ได้เฉพาะเมื่อ cooldown พร้อม (cooldown เก็บไว้ใน Enemy จึงไม่ถูกรีเซ็ตเวลาเปลี่ยน state)
        enemy.TryAttack();
    }

    public override void Tick(float deltaTime)
    {
        if (!enemy.IsPlayerTargetable)
        {
            enemy.TransitionTo(enemy.CreateLostSightState());
            return;
        }

        // ใช้ระยะ "เลิกโจมตี" ที่ใหญ่กว่าระยะเริ่มโจมตีเล็กน้อย กันสลับ Attack/Chase ถี่ๆ ที่ขอบระยะ
        if (enemy.DistanceToPlayer() > enemy.AttackExitRange)
        {
            enemy.TransitionTo(new ChaseState(enemy));
            return;
        }

        enemy.FacePlayer(deltaTime);
        enemy.TryAttack();
    }
}