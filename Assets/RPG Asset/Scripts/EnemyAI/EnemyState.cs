// abstract class รูปแบบเดียวกับ TrafficLightState/DoorState: Enter() ทำครั้งเดียวตอนเข้าสถานะ, Tick() ทำทุกเฟรม
// Exit() ทำครั้งเดียวตอนออกจากสถานะ (ไม่บังคับ override) ใช้สำหรับ cleanup เช่น หยุดเสียง/ปิด VFX
public abstract class EnemyState
{
    protected Enemy enemy;

    public EnemyState(Enemy enemy)
    {
        this.enemy = enemy;
    }

    public abstract void Enter();
    public abstract void Tick(float deltaTime);
    public virtual void Exit() { }
}