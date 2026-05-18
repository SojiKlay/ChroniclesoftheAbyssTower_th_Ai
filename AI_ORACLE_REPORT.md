# รายงานฟังก์ชัน AI Oracle

## ชื่อฟังก์ชัน

AI Oracle วิเคราะห์การผจญภัย

## วัตถุประสงค์

ฟังก์ชัน AI Oracle ถูกเพิ่มเข้ามาเพื่อทดแทนส่วนการนำแอปขึ้น Google Play Store โดยแสดงให้เห็นว่าแอปสามารถเชื่อมต่อกับ AI Platform ผ่าน API ได้จริง

ระบบนี้ไม่ได้เป็นหน้าแชททั่วไป แต่เป็นฟังก์ชันช่วยวิเคราะห์สถานะผู้เล่นในเกม โดยนำข้อมูลจริงจากระบบเกม เช่น ชั้นปัจจุบัน พลังชีวิต เงิน ไอเทม และบันทึกเนื้อเรื่อง ส่งไปให้ AI วิเคราะห์ แล้วแสดงคำแนะนำในการเล่นกลับมา

## AI Platform ที่ใช้

ฟังก์ชันนี้ใช้ Gemini API ของ Google AI Studio

ผู้ใช้ต้องนำ Gemini API Key มาใส่ในหน้า AI Oracle ก่อนเรียกใช้งาน โดย API Key สามารถสร้างได้จาก Google AI Studio

## หลักการทำงานโดยรวม

1. ผู้เล่น Login และเริ่มเกมหรือเล่นต่อ
2. ผู้เล่นเปิดเมนูหลัก
3. กดปุ่ม AI Oracle วิเคราะห์การผจญภัย
4. แอปเปิดหน้า AI Oracle
5. ผู้เล่นใส่ Gemini API Key
6. ผู้เล่นกดปุ่ม Ask AI Oracle
7. ระบบอ่านข้อมูลจริงของผู้เล่นจาก SQLite และ Service ต่าง ๆ
8. ระบบส่งข้อมูลไปยัง Gemini API
9. Gemini วิเคราะห์และส่งคำแนะนำกลับมา
10. แอปแสดงผลคำแนะนำบนหน้าจอ
11. ระบบบันทึกคำแนะนำล่าสุดลง SQLite

## ข้อมูลที่ส่งให้ AI วิเคราะห์

ระบบจะรวบรวมข้อมูลจากตัวละครและระบบเกม ได้แก่

- ชื่อผู้เล่น
- ชั้นปัจจุบันของหอคอย
- ชั้นสูงสุดที่เคยไปถึง
- HP ปัจจุบันและ HP สูงสุด
- Level
- EXP
- Attack
- Defense
- Gold
- จำนวนครั้งที่เลือกตัวเลือกในเนื้อเรื่อง
- Inventory หรือรายการไอเทมที่ผู้เล่นมี
- Story Journal ที่ปลดล็อกจากเนื้อเรื่อง

ข้อมูลเหล่านี้ทำให้ AI สามารถวิเคราะห์ตามสถานการณ์จริงของผู้เล่น ไม่ใช่ตอบข้อความแบบสุ่ม

## ไฟล์ที่เกี่ยวข้อง

### Model

`ChroniclesoftheAbyssTower/Models/AIOracleAdvice.cs`

ใช้เป็น Model สำหรับเก็บผลคำแนะนำจาก AI ลงฐานข้อมูล SQLite โดยมีข้อมูลสำคัญ เช่น

- PlayerId
- RequestSummary
- AdviceText
- ModelName
- CreatedAt

### Service

`ChroniclesoftheAbyssTower/Services/AIOracleService.cs`

เป็น Service หลักของระบบ AI Oracle ทำหน้าที่:

- อ่าน Gemini API Key จาก Preferences
- ดึงข้อมูลผู้เล่นจาก `PlayerService`
- ดึง Inventory จาก `InventoryService`
- ดึง Journal จาก `JournalService`
- สร้างข้อความสรุปสถานะผู้เล่น
- ส่ง request ไปยัง Gemini API
- อ่านคำตอบจาก Gemini response
- บันทึกคำแนะนำลง SQLite

### ViewModel

`ChroniclesoftheAbyssTower/ViewModels/AIOracleViewModel.cs`

ใช้ควบคุม logic ของหน้า AI Oracle ตามแนว MVVM เช่น

- แสดงข้อมูลผู้เล่นปัจจุบัน
- รับค่า API Key จากผู้ใช้
- เรียก `AIOracleService.GenerateAdviceAsync()`
- แสดงคำแนะนำที่ AI ส่งกลับมา
- แสดง error ถ้า API key ผิดหรือเรียก API ไม่สำเร็จ

### View

`ChroniclesoftheAbyssTower/Views/AIOraclePage.xaml`

เป็นหน้าจอสำหรับใช้งาน AI Oracle ประกอบด้วย:

- ช่องใส่ Gemini API Key
- ข้อมูลสถานะผู้เล่นปัจจุบัน
- ปุ่ม Ask AI Oracle
- พื้นที่แสดงผลคำแนะนำล่าสุดจาก AI

### Registration และ Navigation

มีการเพิ่มการลงทะเบียนในไฟล์:

- `ChroniclesoftheAbyssTower/MauiProgram.Registrations.cs`
- `ChroniclesoftheAbyssTower/AppShell.xaml.cs`
- `ChroniclesoftheAbyssTower/Helpers/AppConstants.cs`
- `ChroniclesoftheAbyssTower/ViewModels/MainMenuViewModel.cs`
- `ChroniclesoftheAbyssTower/Views/MainMenuPage.xaml`

เพื่อให้หน้า AI Oracle สามารถเรียกใช้งานผ่านเมนูหลักได้ตาม pattern ของโปรเจกต์เดิม

## การบันทึกข้อมูลลง SQLite

ระบบสร้างตารางใหม่ชื่อ `AIOracleAdvices`

ตารางนี้ใช้เก็บคำแนะนำล่าสุดที่ AI วิเคราะห์ให้ผู้เล่น โดยบันทึกทั้งข้อมูลสรุปที่ส่งไปให้ AI และข้อความคำแนะนำที่ AI ส่งกลับมา

การบันทึกนี้ช่วยแสดงว่า AI Oracle ไม่ได้เป็นเพียงการเรียก API แล้วโชว์ข้อความทันทีเท่านั้น แต่มีการเชื่อมต่อกับระบบฐานข้อมูลของแอปจริง

## เหตุผลที่ไม่ใช่ Chatbot ทั่วไป

AI Oracle ไม่ใช่การทำ Chat แล้วนำข้อความมาโชว์ทั้งหมด เพราะ:

- ผู้เล่นไม่ได้พิมพ์คุยกับ AI แบบอิสระ
- AI ทำงานจากข้อมูลจริงในเกม
- ระบบส่งข้อมูลจาก SQLite และ Service ของแอปไปให้ AI วิเคราะห์
- คำตอบของ AI เป็นคำแนะนำเชิง gameplay
- ผลลัพธ์ถูกบันทึกกลับลง SQLite
- ฟังก์ชันถูกออกแบบให้เป็นส่วนหนึ่งของระบบเกม ไม่ใช่หน้าสนทนาแยกต่างหาก

ดังนั้นฟังก์ชันนี้จึงเป็นการใช้งาน AI Platform เพื่อช่วยวิเคราะห์สถานะผู้เล่น และช่วยตัดสินใจในการเล่นเกม

## ตัวอย่างการสาธิต

ขั้นตอนที่ใช้ demo กับอาจารย์:

1. Login เข้าแอป
2. เริ่มเกมใหม่หรือ Continue Game
3. แสดงหน้า Character หรือ Inventory เพื่อให้เห็นข้อมูลผู้เล่น
4. กลับไปหน้า Main Menu
5. เข้าเมนู AI Oracle วิเคราะห์การผจญภัย
6. ใส่ Gemini API Key
7. กด Ask AI Oracle
8. แสดงคำแนะนำที่ AI วิเคราะห์จากข้อมูลผู้เล่นจริง
9. อธิบายว่าผลลัพธ์ถูกบันทึกลง SQLite ในตาราง `AIOracleAdvices`

## ประโยชน์ของฟังก์ชัน

- แสดงการเชื่อมต่อกับ AI Platform ได้จริง
- ใช้ข้อมูลจากระบบเกมจริง ไม่ใช่ข้อความตัวอย่าง
- ช่วยผู้เล่นตัดสินใจในการเล่น
- ทำงานร่วมกับ MVVM Architecture
- ทำงานร่วมกับ SQLite
- เป็นฟังก์ชันเสริมที่ไม่กระทบระบบหลักของเกม

## สรุป

AI Oracle เป็นฟังก์ชันเสริมของเกม Chronicles of the Abyss Tower ที่เชื่อมต่อ Gemini API เพื่อวิเคราะห์สถานะผู้เล่นจริงจากระบบเกม และแสดงคำแนะนำกลับมาให้ผู้เล่น โดยมีการบันทึกผลลง SQLite

ฟังก์ชันนี้แสดงให้เห็นการใช้งาน API และ AI Platform อย่างชัดเจน เหมาะสำหรับใช้ทดแทนคะแนนส่วนการนำแอปขึ้น Google Play Store ตามเงื่อนไขที่อาจารย์กำหนด
