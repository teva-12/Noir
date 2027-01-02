# نشر RΛZZMN على MonsterASP

## 1. جهّز الواجهة
```
SITE_URL=https://YOUR-DOMAIN node build92.cjs
```
(على ويندوز PowerShell: `$env:SITE_URL="https://YOUR-DOMAIN"; node build92.cjs`)

## 2. قاعدة البيانات على الهوست
(قبلها محلياً مرة واحدة: `Add-Migration AddSettingsAndPayment` ثم `Update-Database` من Package Manager Console)

1. من لوحة MonsterASP أنشئ قاعدة SQL Server جديدة وسجّل الـ Connection String.
2. من Package Manager Console (Default project = Noir.Infrastructure، Startup = Noir.Api):
   `Update-Database -Connection "CONNECTION-STRING-HERE"`

## 3. ملف الإعدادات على الهوست (لا يدخل Git أبداً)
أنشئ `appsettings.Production.json` بجانب الموقع:
```
{
  "ConnectionStrings": { "Default": "CONNECTION-STRING-HERE" },
  "Admin": { "Email": "you@example.com", "Password": "CHOOSE-12+ CHARS" },
  "Database": { "UseMigrations": true }
}
```
بعد أول تشغيل ناجح (يتم إنشاء حساب الأدمن) احذف سطر `Password` وأعد التشغيل.

## 4. النشر
Visual Studio → Publish على Noir.Api بنمط Release (WebDeploy من بروفايل MonsterASP) ثم Restart للموقع.

## 5. فحص بعد النشر
- `/health` يرجع OK
- الصفحة الرئيسية تعرض الأسعار من الـ API
- اطلب تجريبياً، وتأكد من ظهوره في `/admin/` ثم ألغه
- `/privacy.html` و `/robots.txt` يفتحوا

## حسابات العملاء، جوجل، ونسيت الباسورد

1. Migration جديد (جداول Customers و ProductImages + أعمدة جديدة): من Package Manager Console (Default project = Noir.Infrastructure):
   `Add-Migration CustomersAndCatalog` ثم `Update-Database`
2. الإيميل (Gmail SMTP): فعّل التحقق بخطوتين على razzmn26@gmail.com وأنشئ App Password، وحطهم في إعدادات الاستضافة أو user secrets:
   `Email:User` = razzmn26@gmail.com ، `Email:Password` = App Password ، (اختياري) `Email:From`
3. تسجيل جوجل: Google Cloud Console ← OAuth Client (Web) ← Authorized JavaScript origins = دومين الموقع، وحط الـ Client ID في `Google:ClientId`. من غيره الزر بيختفي.
4. صور المنتجات بتتخزن في قاعدة البيانات (حد أقصى 3MB للصورة، 6 لكل منتج).

## شخصية العميل (Persona)

التسجيل فيه خطوة "Who are you?": اختبار الموقع بيحدد شخصية العميل وبتتحفظ مع حسابه، ويقدر يغيرها من حسابه في أي وقت.
الـ Migration الجديد هيضيف عمود `Persona` لجدول Customers. لو عملت Migration قبل كده اعمل واحد جديد:
`Add-Migration CustomerPersona` ثم `Update-Database`.
