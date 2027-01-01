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
