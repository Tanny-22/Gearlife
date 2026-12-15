using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace DivingInBangkok
{
    /// <summary>English source text -> Thai. Keys are matched case-insensitively.</summary>
    public static class GearLifeStrings
    {
        public static readonly Dictionary<string, string> Thai = new Dictionary<string, string>
        {
            // ---- Main menu ----
            ["NEW GAME"] = "เริ่มเกมใหม่", ["PLAY"] = "เริ่มเกมใหม่", ["LOAD GAME"] = "โหลดเกม", ["TUTORIAL"] = "ฝึกขับรถ",
            ["CONFIG"] = "ตั้งค่า", ["SETTINGS"] = "ตั้งค่า", ["QUIT"] = "ออกจากเกม", ["QUIT GAME"] = "ออกจากเกม",
            ["Mouse or ↑ ↓ then Enter"] = "เมาส์ หรือ ↑ ↓ แล้วกด Enter", ["Coming soon"] = "เร็ว ๆ นี้",
            // ---- Pause ----
            ["PAUSED"] = "หยุดเกม", ["RESUME"] = "เล่นต่อ", ["RESTART"] = "เริ่มกะใหม่", ["MAIN MENU"] = "กลับเมนูหลัก",
            // ---- Options ----
            ["OPTIONS"] = "ตั้งค่า", ["VIDEO"] = "วิดีโอ", ["GRAPHICS"] = "กราฟิก", ["AUDIO"] = "เสียง", ["CONTROLS"] = "การควบคุม", ["GAMEPLAY"] = "การเล่น",
            ["DISPLAY"] = "การแสดงผล", ["Display resolution"] = "ความละเอียดหน้าจอ", ["System default"] = "ค่าเริ่มต้นของระบบ", ["Window mode"] = "โหมดหน้าต่าง",
            ["Vertical sync"] = "ซิงก์แนวตั้ง (V-Sync)", ["Enabled"] = "เปิด", ["Disabled"] = "ปิด", ["Frame rate limit"] = "จำกัดเฟรมเรต",
            ["With V-Sync enabled, frame pacing follows the display refresh rate."] = "เมื่อเปิด V-Sync เฟรมเรตจะตามรอบรีเฟรชของจอ", ["With V-Sync enabled, frame pacing follows the display."] = "เมื่อเปิด V-Sync เฟรมเรตจะตามรอบรีเฟรชของจอ", ["Unlimited"] = "ไม่จำกัด",
            ["RENDERING"] = "การเรนเดอร์", ["Quality preset"] = "ระดับคุณภาพ", ["Mobile"] = "มือถือ", ["Performance"] = "ประสิทธิภาพ", ["Standard"] = "มาตรฐาน", ["High"] = "สูง", ["Custom"] = "กำหนดเอง",
            ["Shadow distance"] = "ระยะเงา", ["Texture quality"] = "คุณภาพพื้นผิว", ["Full"] = "เต็ม", ["Half"] = "ครึ่ง", ["Quarter"] = "หนึ่งในสี่", ["Render scale"] = "สเกลการเรนเดอร์", ["Ambient occlusion"] = "แสงเงาบดบัง (AO)",
            ["VOLUME"] = "ระดับเสียง", ["Master volume"] = "เสียงหลัก", ["Music volume"] = "เพลง", ["Engine volume"] = "เสียงเครื่องยนต์", ["Environment / SFX"] = "เสียงรอบข้าง / เอฟเฟกต์", ["UI volume"] = "เสียงเมนู", ["Preview audio"] = "ทดลองฟังเสียง",
            ["DRIVING"] = "การขับรถ", ["Accelerate"] = "เร่ง", ["Throttle"] = "เร่ง", ["Brake"] = "เบรก", ["Steer Left"] = "เลี้ยวซ้าย", ["Steer Right"] = "เลี้ยวขวา", ["Parking Brake"] = "เบรกมือ",
            ["Engine start / stop"] = "สตาร์ท / ดับเครื่อง", ["Ignition"] = "สตาร์ท / ดับเครื่อง", ["Park"] = "เกียร์ P", ["Reverse"] = "เกียร์ R", ["Neutral"] = "เกียร์ N", ["Drive"] = "เกียร์ D",
            ["Left Signal"] = "ไฟเลี้ยวซ้าย", ["Right Signal"] = "ไฟเลี้ยวขวา", ["Hazard Lights"] = "ไฟฉุกเฉิน", ["Headlights"] = "ไฟหน้า", ["High Beam"] = "ไฟสูง", ["Steering sensitivity"] = "ความไวพวงมาลัย",
            ["CAMERA"] = "กล้อง", ["Mouse sensitivity"] = "ความไวเมาส์", ["Camera smoothing"] = "ความนุ่มนวลกล้อง", ["Forward camera lock"] = "ล็อกกล้องมองหน้า", ["Forward Lock"] = "ล็อกกล้องมองหน้า",
            ["Look Left mirror"] = "มองกระจกซ้าย", ["Look Right mirror"] = "มองกระจกขวา", ["Look Left"] = "มองกระจกซ้าย", ["Look Right"] = "มองกระจกขวา",
            ["COCKPIT AND INTERACTION"] = "ห้องโดยสารและการโต้ตอบ", ["Cockpit Cursor"] = "เคอร์เซอร์ในรถ", ["Service Interaction"] = "ใช้งาน / โต้ตอบ", ["Enter or Exit"] = "ขึ้น / ลงรถ",
            ["Smartphone"] = "โทรศัพท์คนขับ", ["ToggleDriverInfo"] = "โทรศัพท์คนขับ", ["Toggle HUD"] = "ซ่อน / แสดง HUD", ["Toggle GPS / Music"] = "สลับ GPS / เพลง", ["Horn"] = "บีบแตร", ["Toggle Wipers"] = "ที่ปัดน้ำฝน",
            ["Look at Dashboard"] = "ดูหน้าปัด", ["Pause"] = "หยุดเกม", ["RESTORE CONTROLS"] = "คืนค่าการควบคุม", ["Reset key bindings"] = "รีเซ็ตปุ่มทั้งหมด", ["Restore default sensitivity"] = "คืนค่าความไวเริ่มต้น",
            ["MOBILE CONTROLLER"] = "จอยมือถือ", ["BACK TO CONTROLS"] = "กลับไปหน้าการควบคุม", ["Enable Mobile Controller"] = "เปิดใช้จอยมือถือ", ["PC network address"] = "ที่อยู่เครือข่ายของ PC",
            ["Control mode"] = "รูปแบบการควบคุม", ["Connection"] = "การเชื่อมต่อ", ["Device"] = "อุปกรณ์", ["Latency"] = "ความหน่วง", ["Disconnected"] = "ยังไม่ได้เชื่อมต่อ", ["Disconnected."] = "ตัดการเชื่อมต่อแล้ว", ["Connected"] = "เชื่อมต่อแล้ว",
            ["START PAIRING"] = "เริ่มจับคู่", ["REGENERATE QR CODE"] = "สร้าง QR ใหม่", ["DISCONNECT"] = "ตัดการเชื่อมต่อ", ["APPROVE DEVICE"] = "อนุญาตอุปกรณ์", ["DENY"] = "ปฏิเสธ",
            ["SCAN QR · APPROVE ON PC"] = "สแกน QR · กดอนุญาตบน PC", ["PC CONNECTION SETUP"] = "ตั้งค่าการเชื่อมต่อ PC", ["BACK TO PAIRING"] = "กลับไปหน้าจับคู่",
            ["AUTHORIZE THIS PC"] = "อนุญาต PC เครื่องนี้", ["OWNER: CREATE SETUP CODE"] = "เจ้าของ: สร้างรหัสตั้งค่า", ["No active PC setup code"] = "ยังไม่มีรหัสตั้งค่า PC", ["COPY CODE"] = "คัดลอกรหัส",
            ["Load authorized PC list"] = "โหลดรายการ PC ที่อนุญาต", ["OWNER: LIST PCs"] = "เจ้าของ: ดูรายการ PC", ["REVOKE SELECTED PC"] = "ยกเลิกสิทธิ์ PC ที่เลือก", ["COPY DIAGNOSTICS"] = "คัดลอกข้อมูลวินิจฉัย",
            ["16-character PC setup code"] = "รหัสตั้งค่า PC 16 ตัว", ["Classic Touch"] = "สัมผัสแบบคลาสสิก", ["Motion Steering"] = "หมุนโทรศัพท์เลี้ยว", ["Phone + Keyboard"] = "มือถือ + คีย์บอร์ด",
            ["Ready to scan"] = "พร้อมให้สแกน", ["Waiting for controller"] = "รอจอยมือถือ", ["Not started"] = "ยังไม่เริ่ม", ["Not configured"] = "ยังไม่ได้ตั้งค่า", ["Not checked"] = "ยังไม่ได้ตรวจ",
            ["DRIVING ASSISTANCE"] = "ตัวช่วยการขับ", ["Gameplay HUD"] = "แสดง HUD ระหว่างเล่น", ["Navigation assistance"] = "การนำทาง", ["Minimal guidance"] = "บอกทางแบบย่อ", ["Full guidance"] = "บอกทางเต็มรูปแบบ",
            ["Driving hints"] = "คำแนะนำการขับ", ["Units"] = "หน่วย", ["Metric (km/h)"] = "เมตริก (กม./ชม.)", ["Imperial (mph)"] = "อิมพีเรียล (ไมล์/ชม.)", ["Language"] = "ภาษา",
            ["Apply"] = "บันทึก", ["Reset to Default"] = "คืนค่าเริ่มต้น", ["Reset"] = "รีเซ็ต", ["Back"] = "กลับ", ["Cancel binding"] = "ยกเลิกการตั้งปุ่ม", ["Discard"] = "ไม่บันทึก", ["Cancel"] = "ยกเลิก",
            ["On"] = "เปิด", ["Off"] = "ปิด", ["Fullscreen"] = "เต็มจอ", ["Windowed"] = "หน้าต่าง", ["Borderless"] = "ไร้ขอบ", ["Exclusive fullscreen"] = "เต็มจอเฉพาะ", ["Borderless window"] = "หน้าต่างไร้ขอบ",
            ["Settings applied."] = "บันทึกการตั้งค่าแล้ว", ["Changes take effect after Apply."] = "การเปลี่ยนแปลงจะมีผลหลังกดบันทึก", ["Apply your changes before going back?"] = "บันทึกการเปลี่ยนแปลงก่อนกลับไหม?",
            ["Reset key bindings?"] = "รีเซ็ตปุ่มทั้งหมดไหม?", ["Restore default sensitivity?"] = "คืนค่าความไวเริ่มต้นไหม?", ["Binding canceled."] = "ยกเลิกการตั้งปุ่มแล้ว", ["Choose a keyboard key."] = "เลือกปุ่มบนคีย์บอร์ด",
            ["Enter is reserved for menu navigation."] = "ปุ่ม Enter สงวนไว้สำหรับเมนู", ["Control defaults ready to apply."] = "พร้อมคืนค่าการควบคุม กดบันทึกเพื่อใช้",
            // ---- Cockpit / HUD ----
            ["IGN"] = "สตาร์ท", ["P"] = "P", ["R"] = "R", ["N"] = "N", ["D"] = "D", ["P-BRAKE"] = "เบรกมือ", ["LEFT"] = "ไฟเลี้ยวซ้าย", ["RIGHT"] = "ไฟเลี้ยวขวา", ["LIGHTS"] = "ไฟหน้า",
            ["DOOR"] = "ขึ้น/ลงรถ", ["HAZARDS"] = "ไฟฉุกเฉิน", ["MUSIC / GPS"] = "เพลง / GPS", ["GPS / MUSIC"] = "GPS / เพลง", ["INSTRUMENTS"] = "ดูหน้าปัด",
            ["NAVIGATION"] = "นำทาง", ["READY"] = "พร้อม", ["TURN LEFT"] = "เลี้ยวซ้าย", ["TURN RIGHT"] = "เลี้ยวขวา", ["CONTINUE"] = "ตรงไป", ["STOP IN BAY"] = "จอดในช่อง",
            ["STOP NOT MAPPED"] = "จุดนี้ไม่อยู่ในแผนที่", ["RETURN TO ROAD"] = "กลับขึ้นถนน", ["PICKUP"] = "จุดรับ", ["DROP-OFF"] = "จุดส่ง", ["EXAM FINISH"] = "เส้นชัยสอบ",
            ["REAR CAMERA"] = "กล้องหลัง", ["TAXI RADIO"] = "วิทยุแท็กซี่", ["PREV"] = "ก่อนหน้า", ["PLAY "] = "เล่น", ["STOP"] = "หยุด", ["NEXT"] = "ถัดไป", ["MUTE"] = "ปิดเสียง",
            ["REFUEL"] = "เติมน้ำมัน", ["INSPECT TAXI"] = "ตรวจสภาพรถ", ["BY LITERS"] = "ตามลิตร", ["BY BUDGET"] = "ตามงบ", ["LITERS"] = "ลิตร", ["BUDGET (THB)"] = "งบ (บาท)", ["CONFIRM"] = "ยืนยัน",
            ["REPAIR ALL"] = "ซ่อมทั้งหมด", ["Gasoline"] = "แก๊สโซฮอล์ 95", ["Tank is full."] = "น้ำมันเต็มถังแล้ว", ["Insufficient funds."] = "เงินไม่พอ", ["Enter a positive amount."] = "ใส่จำนวนที่มากกว่า 0",
            ["Amount is below 0.01 L."] = "จำนวนน้อยกว่า 0.01 ลิตร", ["Fuel type does not match the taxi."] = "ชนิดน้ำมันไม่ตรงกับรถ", ["No repairs needed."] = "รถไม่ต้องซ่อม",
            ["Repair All restores full condition and engine output."] = "ซ่อมทั้งหมดจะคืนสภาพรถและกำลังเครื่องยนต์เต็ม",
            // ---- Missions ----
            ["PICK UP PASSENGER"] = "ไปรับผู้โดยสาร", ["DROP OFF PASSENGER"] = "ไปส่งผู้โดยสาร", ["TRIP COMPLETE"] = "ส่งผู้โดยสารสำเร็จ", ["NO TAXI PICKUP"] = "ยังไม่มีงานรับผู้โดยสาร", ["PRACTICE"] = "ฝึกซ้อม",
            ["Follow the dashboard GPS to pickup."] = "ขับตาม GPS ไปจุดรับ", ["Follow the dashboard GPS to drop-off."] = "ขับตาม GPS ไปจุดส่ง", ["Follow the dashboard GPS to the bay."] = "ขับตาม GPS ไปที่ช่องจอด",
            ["Hold the taxi stopped in the bay."] = "จอดนิ่งไว้ในช่อง", ["Passenger boarding. Keep the taxi stopped."] = "ผู้โดยสารกำลังขึ้นรถ จอดนิ่งไว้", ["Move the whole taxi inside the marked bay."] = "เข้าไปให้ทั้งคันอยู่ในกรอบจอด",
            ["Stop the taxi completely."] = "หยุดรถให้สนิท", ["Return to the driver seat."] = "กลับไปนั่งที่คนขับ", ["This bay is for a different stop."] = "ช่องนี้เป็นของจุดอื่น",
            ["Passenger service is prohibited in this bay."] = "ห้ามรับ-ส่งผู้โดยสารในช่องนี้", ["Pickup and drop-off are restricted here at this time."] = "ช่วงเวลานี้ห้ามรับ-ส่งตรงนี้",
            ["Move closer to the curb so the passenger can reach the door."] = "ชิดขอบทางอีกนิด ให้ผู้โดยสารเดินถึงประตู", ["Taxi damage is too severe for passenger service."] = "รถเสียหายหนักเกินกว่าจะรับผู้โดยสาร",
            ["Request a pickup from Driver Jobs."] = "ขอรับผู้โดยสารได้จากแอปงานคนขับ", ["Follow the tutorial instructions."] = "ทำตามคำแนะนำของบทเรียน",
            ["Park at the customer bay and use the interaction key."] = "จอดที่ช่องของลูกค้า แล้วกดปุ่มโต้ตอบ", ["Park at the restaurant bay and use the interaction key."] = "จอดที่ช่องของร้าน แล้วกดปุ่มโต้ตอบ",
            ["Park the whole taxi inside the bay."] = "จอดให้ทั้งคันอยู่ในช่อง", ["Park the whole taxi inside the delivery bay."] = "จอดให้ทั้งคันอยู่ในช่องส่งของ", ["Straighten the taxi within the bay."] = "จอดรถให้ตรงในช่อง",
            ["Stop safely."] = "หยุดรถอย่างปลอดภัย", ["Stop the taxi."] = "หยุดรถ", ["Stop safely before accepting an order."] = "หยุดรถก่อนรับออเดอร์", ["Stop safely before cancelling."] = "หยุดรถก่อนยกเลิก",
            ["Accept an order from the phone."] = "รับออเดอร์จากโทรศัพท์", ["Open Orders to choose a delivery."] = "เปิดแอปออเดอร์เพื่อเลือกงานส่ง", ["Waiting for an available order."] = "รอออเดอร์ใหม่",
            ["Collecting the bag."] = "กำลังรับอาหาร", ["Handing the bag to the customer."] = "กำลังส่งอาหารให้ลูกค้า", ["Order cancelled. No reward paid."] = "ยกเลิกออเดอร์แล้ว ไม่ได้ค่าส่ง", ["Order expired. Select another delivery."] = "ออเดอร์หมดเวลา เลือกงานใหม่",
            ["Press Confirm cancellation to end the order without payment."] = "กดยืนยันการยกเลิกเพื่อจบงานโดยไม่ได้เงิน", ["Confirm cancellation"] = "ยืนยันการยกเลิก",
            ["Finish the passenger trip before switching."] = "ส่งผู้โดยสารให้เสร็จก่อนเปลี่ยนงาน", ["Finish or explicitly cancel the active delivery before switching."] = "ส่งอาหารให้เสร็จหรือยกเลิกก่อนเปลี่ยนงาน",
            ["Decline the pending taxi pickup before switching."] = "ปฏิเสธงานรับผู้โดยสารที่รออยู่ก่อนเปลี่ยนงาน", ["Choose a job to continue."] = "เลือกงานเพื่อเล่นต่อ", ["Finish the current interaction first."] = "ทำสิ่งที่ทำอยู่ให้เสร็จก่อน",
            ["Taxi Driver is active."] = "กำลังทำงานแท็กซี่", ["Food Delivery is active."] = "กำลังทำงานส่งอาหาร", ["Taxi pickup is ready."] = "มีงานรับผู้โดยสารแล้ว", ["Taxi pickup declined."] = "ปฏิเสธงานรับผู้โดยสารแล้ว",
            ["A new taxi pickup is unavailable."] = "ยังไม่มีงานรับผู้โดยสารใหม่", ["Only a pickup that has not started boarding can be declined."] = "ปฏิเสธได้เฉพาะงานที่ผู้โดยสารยังไม่ขึ้นรถ",
            ["Stopping is restricted at this time."] = "ช่วงเวลานี้ห้ามจอด", ["Engine start refused. Select P or N and check fuel."] = "สตาร์ทไม่ติด เลือกเกียร์ P หรือ N และเช็กน้ำมัน",
            // ---- Driver phone ----
            ["Driver phone"] = "โทรศัพท์คนขับ", ["Mission"] = "ภารกิจ", ["Wallet"] = "กระเป๋าเงิน", ["Vehicle"] = "รถของฉัน", ["Clock"] = "นาฬิกา", ["Driver Jobs"] = "งานคนขับ", ["Orders"] = "ออเดอร์",
            ["N/A"] = "—", ["Passenger"] = "ผู้โดยสาร", ["Pickup"] = "จุดรับ", ["Drop-off"] = "จุดส่ง", ["Destination"] = "ปลายทาง", ["Remaining distance"] = "ระยะทางที่เหลือ",
            ["Wallet balance"] = "ยอดเงินในกระเป๋า", ["Trip fare"] = "ค่าโดยสาร", ["Shift earnings"] = "รายได้กะนี้", ["Shift expenses"] = "ค่าใช้จ่ายกะนี้", ["Taxi earnings"] = "รายได้จากแท็กซี่", ["Delivery earnings"] = "รายได้จากส่งอาหาร",
            ["Engine"] = "เครื่องยนต์", ["Current gear"] = "เกียร์ปัจจุบัน", ["Fuel level"] = "ระดับน้ำมัน", ["Vehicle condition"] = "สภาพรถ", ["World time"] = "เวลาในเกม",
            ["Taxi Driver"] = "แท็กซี่", ["Available"] = "ว่าง", ["Select"] = "เลือกงานนี้", ["Food Delivery"] = "ส่งอาหาร", ["FOOD DELIVERY"] = "ส่งอาหาร", ["Active job"] = "งานปัจจุบัน",
            ["Decline pending taxi pickup"] = "ปฏิเสธงานที่รออยู่", ["Request taxi pickup"] = "ขอรับผู้โดยสาร", ["Open Orders"] = "เปิดออเดอร์", ["AVAILABLE ORDER"] = "ออเดอร์ใหม่", ["ACTIVE ORDER"] = "ออเดอร์ที่ทำอยู่",
            ["Accept"] = "รับงาน", ["Decline"] = "ปฏิเสธ", ["Cancel active order"] = "ยกเลิกออเดอร์", ["DELIVERY HISTORY"] = "ประวัติการส่ง", ["DELIVERY STATUS"] = "สถานะการส่ง", ["No deliveries yet."] = "ยังไม่มีประวัติการส่ง",
            ["No passenger"] = "ไม่มีผู้โดยสาร", ["Waiting for pickup"] = "รอรับ", ["Boarding"] = "กำลังขึ้นรถ", ["On board"] = "อยู่บนรถ", ["Dropped off"] = "ส่งแล้ว", ["Picked up"] = "รับแล้ว",
            ["Running"] = "ติดอยู่", ["Stopped"] = "ดับอยู่", ["Open"] = "เปิด", ["Closed"] = "ปิด", ["To restaurant"] = "ไปที่ร้าน", ["Collecting"] = "กำลังรับอาหาร", ["Handing off"] = "กำลังส่งของ",
            ["Generate a new code"] = "สร้างรหัสใหม่",
            // ---- Incidents ----
            ["WANTED | STOP AND APPLY THE PARKING BRAKE"] = "ตำรวจเรียก | หยุดรถแล้วดึงเบรกมือ", ["WANTED | STAY STOPPED TO RESOLVE"] = "ตำรวจเรียก | จอดนิ่งไว้จนกว่าจะเคลียร์",
            ["Contact with a pedestrian."] = "ชนคนเดินถนน", ["Vehicle collision."] = "ชนรถคันอื่น", ["Crossed the stop line on red."] = "ฝ่าไฟแดง", ["Entered the occupied crosswalk."] = "ขับเข้าทางม้าลายขณะมีคนข้าม",
            // ---- Tutorial ----
            ["Driving tutorial"] = "ฝึกขับรถ", ["Restart lesson"] = "เริ่มบทนี้ใหม่", ["Skip tutorial"] = "ข้ามบทเรียน", ["Return to Main Menu"] = "กลับเมนูหลัก", ["Begin guided practice"] = "เริ่มฝึกแบบมีผู้สอน",
            ["Start practical exam"] = "เริ่มสอบขับ", ["Retry practical exam"] = "สอบขับใหม่", ["Taxi and food delivery practice"] = "ฝึกงานแท็กซี่และส่งอาหาร", ["GUIDED PRACTICE"] = "ฝึกแบบมีผู้สอน",
            ["SUPPLEMENTAL PRACTICE"] = "ฝึกเพิ่มเติม", ["PRACTICE REVIEW"] = "ทบทวนการฝึก", ["DRIVING TEST RESULT"] = "ผลสอบขับรถ", ["CITY DRIVING TEST CENTER"] = "ศูนย์สอบขับรถในเมือง",
            ["Register for guided practice, then take the practical examination."] = "ลงทะเบียนฝึกกับผู้สอน แล้วค่อยสอบขับ", ["Start the practical examination when ready."] = "เริ่มสอบขับได้เมื่อพร้อม",
            ["No mistakes recorded."] = "ไม่มีข้อผิดพลาด", ["Select gear P."] = "เข้าเกียร์ P", ["Set the parking brake."] = "ดึงเบรกมือ", ["Switch off the engine."] = "ดับเครื่องยนต์",
            ["Stop safely and select P or apply the parking brake."] = "หยุดรถแล้วเข้าเกียร์ P หรือดึงเบรกมือ",
            ["Check the left mirror and signal before turning. Restart the station."] = "ดูกระจกซ้ายและเปิดไฟเลี้ยวก่อนเลี้ยว เริ่มจุดนี้ใหม่", ["Contact with a course marker. Restart the station."] = "ชนกรวยหรือหลักในสนาม เริ่มจุดนี้ใหม่",
            ["TRAINING AVENUE"] = "ถนนฝึกขับ", ["LEGAL PARKING"] = "ที่จอดถูกกฎหมาย", ["TAXI PICKUP"] = "จุดรับผู้โดยสาร", ["TAXI DROP-OFF"] = "จุดส่งผู้โดยสาร", ["NO STOPPING"] = "ห้ามหยุดรถ",
        };

        private static string Units(string s) => Regex.Replace(Regex.Replace(Regex.Replace(s, @"\bmin\b", "นาที"), @"\bkm\b", "กม."), @"(?<=\d) m\b", " ม.").Replace("THB", "บาท");

        public static List<(Regex, Func<Match, string>)> ThaiPatterns() => new List<(Regex, Func<Match, string>)>
        {
            (new Regex(@"^PAUSE \[(.+)\]$"), m => "หยุดเกม [" + m.Groups[1].Value + "]"),
            (new Regex(@"^FARE\s+(\d+) THB(.*)$"), m => "ค่าโดยสาร " + m.Groups[1].Value + " บาท" + m.Groups[2].Value.Replace("LATE", "ช้า").Replace("UNSAFE", "ขับอันตราย").Replace("THB", "บาท")),
            (new Regex(@"^([\d.,]+ (?:m|km)) LEFT(.*)$"), m => "เหลือ " + Units(m.Groups[1].Value) + Units(m.Groups[2].Value)),
            (new Regex(@"^([\d.,]+) (m|km)$"), m => Units(m.Value)),
            (new Regex(@"^(\d[\d,]*) THB$"), m => m.Groups[1].Value + " บาท"),
            (new Regex(@"^Est\. (.+)$"), m => "ประมาณ " + m.Groups[1].Value.Replace("THB", "บาท")),
            (new Regex(@"^Expires in (.+)$"), m => "หมดเวลาใน " + m.Groups[1].Value),
            (new Regex(@"^#(\d+) · (Delivered|Expired|Cancelled) · (.+)$"), m => "#" + m.Groups[1].Value + " · " + (m.Groups[2].Value == "Delivered" ? "ส่งแล้ว" : m.Groups[2].Value == "Expired" ? "หมดเวลา" : "ยกเลิก") + " · " + m.Groups[3].Value.Replace("THB", "บาท")),
            (new Regex(@"^INCIDENT RESOLVED \| FINE (\d+) BAHT \| RESOLVED (\d+)$"), m => "เคลียร์เหตุแล้ว | ค่าปรับ " + m.Groups[1].Value + " บาท | ครั้งที่ " + m.Groups[2].Value),
            (new Regex(@"^Taxi restored\s+\|\s+Paid (\d+) THB$"), m => "ซ่อมรถเรียบร้อย | จ่าย " + m.Groups[1].Value + " บาท"),
            (new Regex(@"^Added ([\d.]+) L\s+\|\s+Paid (\d+) THB$"), m => "เติม " + m.Groups[1].Value + " ลิตร | จ่าย " + m.Groups[2].Value + " บาท"),
            (new Regex(@"^Code\s+(.+)$"), m => "รหัส  " + m.Groups[1].Value),
        };
    }
}
