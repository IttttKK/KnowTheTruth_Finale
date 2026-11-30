// (ไม่บังคับ) สิ่งที่กด E ได้ และอยากให้มีข้อความบอกผู้เล่นตอนเดินเข้าใกล้
// ใส่คู่กับ IInteractable แล้วคืนข้อความที่จะโชว์ (คืน null หรือ "" = ไม่โชว์ เช่น ใช้ไปแล้ว)
public interface IInteractPrompt
{
    string InteractPrompt { get; }
}
