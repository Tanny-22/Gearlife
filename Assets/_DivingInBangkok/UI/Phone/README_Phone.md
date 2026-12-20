# มือถือ 2D (Phone 2D)

## ที่มาของรูปทุกชิ้น (ไม่มีรูปจาก AI สร้างภาพ)
| ไฟล์ | ทำด้วย |
|---|---|
| `Sprites/phone_*.png` (กรอบ, ปุ่ม, ไอคอนแอป, หมุด, ดาว, วอลเปเปอร์ ฯลฯ 20 ไฟล์) | วาดด้วยโค้ด `Editor/UI/PhoneArtGenerator.cs` (เมนู 1) เขียนโดย Claude |
| `Sprites/city_map_<ชื่อฉาก>.png` | ถ่ายจากกล้องมุมบนของฉากในเกมเอง ด้วย `Editor/UI/PhoneMapBaker.cs` (เมนู 4) |
| ฟอนต์ | ใช้ของเดิมในโปรเจกต์ (Kanit Bold, Mitr) |

## เมนู Tools > Gear Life > Phone
1. **Generate PNG + Skin** สร้างรูปที่ยังไม่มี + `PhoneSkin_Default.asset` (ไม่ทับไฟล์เดิม)
2. **Build Prefab** สร้าง `Prefabs/UI/Phone (2D).prefab` ใหม่ (ทับ prefab)
3. **Install In Open Scene** ใส่มือถือในฉากที่เปิดอยู่ + ปิดมือถือเก่า
4. **Bake City Map** ถ่ายรูปเมืองมุมบนเป็นพื้นแผนที่แอป Jaiyen (ทำใหม่เมื่อแก้เมือง แล้วเซฟฉาก)

## เปลี่ยนหน้าตาทั้งเครื่อง (ไม่ต้องแก้โค้ด)
1. เลือก `PhoneSkin_Default.asset` กด Ctrl+D
2. ลาก PNG ใหม่ใส่แต่ละช่อง (Frame, Card, Button, ไอคอน ...) ปรับสี/ฟอนต์ได้
3. ใน Scene เลือก `Phone (2D)` > `PhoneManager` > ช่อง Skin ใส่ไฟล์ใหม่ เห็นผลทันที

รูปที่ยืดได้ (การ์ด ปุ่ม) ให้ตั้ง Border ใน Sprite Editor แล้วใช้ Type = Sliced
